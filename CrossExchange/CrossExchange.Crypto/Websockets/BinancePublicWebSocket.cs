using System.Text.Json;
using CrossExchange.Crypto.Json;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Serilog;

namespace CrossExchange.Crypto.Websockets
{
  public class BinancePublicWebSocket : ICEPublicWebSocket
  {
    public bool ProcessDataEvents { get; set; } = true;
    public event Action<ICEWebSocket>? OnConnected;
    public event Action<ICEWebSocket>? OnDisconnected;
    public event Action<ICEWebSocket>? OnErrorOccurred;
    public event Action<ICEWebSocket, string> OnMessageReceived;

    public const char TradesChannelChar = 't';
    public const char OrderBookChannelChar = 'b';
    public const char CandlesticksChannelChar = 'c';

    private class BinanceWebSocketDetails
    {
      public string? Name { get; set; }
      public required CEWebSocketPublic WebSocket { get; set; }
      public CEWebSocketMessageType MessageType { get; set; }
      public string? Symbol { get; set; }
      public CECandlestickTimeFrame CandlestickTimeFrame { get; set; }
      public string? CandlestickTimeFrameString { get; set; }
      public bool IsBuffering { get; set; } = true;
      public long SnapshotLastUpdateId { get; set; }
      public long LastUpdateId { get; set; }
      public bool FoundFirstUpdate { get; set; }
      public List<string> BufferedJson { get; set; } = [];
    }

    public CEWebSocketState State =>
        _websockets
            .FirstOrDefault(t => t.Value.WebSocket.State == CEWebSocketState.Connected)
            .Value != null
            ? CEWebSocketState.Connected
            : CEWebSocketState.Disconnected;
    public CEExchangeType Exchange => CEExchangeType.BinanceUS;
    public string? Name => nameof(CEExchangeType.BinanceUS);
    public int RequestTimeoutMs { get; set; } = 500; // Default timeout for requests

    public Action<CECandlestick>? CandlestickUpdate { get; set; }
    public Action<CEBook>? OrderBookUpdate { get; set; }
    public Action<CETrade>? TradeUpdate { get; set; }
    public Dictionary<string, CEBook> Books
    {
      get =>
          throw new NotImplementedException(
              "BinanceUS Public Websocket does not use its CEBook value."
          );
      set
      {
        throw new NotImplementedException(
            "BinanceUS Public Websocket does not use its CEBook value."
        );
      }
    }

    public int Depth { get; set; } = 20;
    public bool IsSnapshotOnly { get; set; }
    public Dictionary<string, string> ExchangeSymbolMapping { get; } = [];

    private readonly Dictionary<string, BinanceWebSocketDetails> _websockets = [];
    private const string WsUrl = $"wss://stream.binance.us:9443/ws/";
    private readonly CEExchange CEConfiguration = new();

    public BinancePublicWebSocket(CEExchange binanceConfig)
    {
      CEConfiguration.Merge(binanceConfig);
    }

    public string GetSymbolFromGlobal(string symbol)
    {
      if (!ExchangeSymbolMapping.TryGetValue(symbol, out string? mappedSymbol))
      {
        mappedSymbol = symbol.Replace("-", "");
        ExchangeSymbolMapping.Add(symbol, mappedSymbol);
      }
      return mappedSymbol;
    }

    public async Task<WebsocketRequestResult> SubscribeCandlesticksAsync(
        string pair,
        int periodSeconds
    )
    {
      CECandlestickTimeFrame timeFrame = CEWebSocketPublic.GetTimeframe(periodSeconds);
      string timeframeString = timeFrame switch
      {
        CECandlestickTimeFrame.OneMinute => "1m",
        CECandlestickTimeFrame.FiveMinutes => "5m",
        CECandlestickTimeFrame.FifteenMinutes => "15m",
        CECandlestickTimeFrame.OneHour => "1h",
        CECandlestickTimeFrame.FourHours => "4h",
        CECandlestickTimeFrame.OneDay => "1d",
        _ => throw new ArgumentOutOfRangeException(
            nameof(periodSeconds),
            periodSeconds,
            null
        ),
      };
      string url = $"{WsUrl}{pair.ToLower()}@kline_{timeframeString}";
      BinanceWebSocketDetails details = await TryCreateWebSocket(
          pair,
          url,
          CEWebSocketMessageType.Candlesticks,
          ProcessDataEvents
      );
      details.CandlestickTimeFrame = timeFrame;
      details.CandlestickTimeFrameString = timeframeString;
      WebsocketRequestResult result = await GetCandlestickSnapshot(details);
      if (result.Success)
      {
        Log.Logger.Information("Subscribed to Candlesticks for {pair}", pair);
      }
      return result;
    }

    public async Task<WebsocketRequestResult> UnsubscribeCandlesticksAsync(
        string pair,
        int periodSeconds
    )
    {
      CECandlestickTimeFrame timeFrame = CEWebSocketPublic.GetTimeframe(periodSeconds);
      string timeframeString = timeFrame switch
      {
        CECandlestickTimeFrame.OneMinute => "1m",
        CECandlestickTimeFrame.FiveMinutes => "5m",
        CECandlestickTimeFrame.FifteenMinutes => "15m",
        CECandlestickTimeFrame.OneHour => "1h",
        CECandlestickTimeFrame.FourHours => "4h",
        CECandlestickTimeFrame.OneDay => "1d",
        _ => throw new ArgumentOutOfRangeException(
            nameof(periodSeconds),
            periodSeconds,
            null
        ),
      };
      string url = $"{WsUrl}{pair.ToLower()}@kline_{timeframeString}";
      return await TryDisconnectWebSocket(url);
    }

    public async Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair)
    {
      string url = $"{WsUrl}{pair.ToLower()}@depth@100ms";
      BinanceWebSocketDetails details = await TryCreateWebSocket(
          pair,
          url,
          CEWebSocketMessageType.OrderBook,
          ProcessDataEvents
      );
      details.WebSocket.BookLocks.AddOrUpdate(
          pair,
          new SemaphoreSlim(1, 1),
          (key, existingLock) =>
          {
            existingLock.Dispose();
            return new SemaphoreSlim(1, 1);
          }
      );
      WebsocketRequestResult result = await GetOrderBookSnapshot(details);
      if (result.Success)
      {
        Log.Logger.Information("Subscribed to Order Book for {pair}", pair);
      }
      return result;
    }

    public async Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair)
    {
      string url = $"{WsUrl}{pair.ToLower()}@depth@100ms";
      return await TryDisconnectWebSocket(url);
    }

    public async Task<WebsocketRequestResult> SubscribeTradesAsync(string pair)
    {
      string url = $"{WsUrl}{pair.ToLower()}@trade";
      try
      {
        BinanceWebSocketDetails details = await TryCreateWebSocket(
            pair,
            url,
            CEWebSocketMessageType.Trades,
            ProcessDataEvents
        );
        Log.Logger.Information("Subscribed to Trades for {pair}", pair);
        return new WebsocketRequestResult() { Success = true };
      }
      catch (Exception ex)
      {
        return new WebsocketRequestResult() { Success = false, Exception = ex };
      }
    }

    public async Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair)
    {
      string url = $"{WsUrl}{pair.ToLower()}@trade";
      return await TryDisconnectWebSocket(url);
    }

    private async Task<WebsocketRequestResult> TryDisconnectWebSocket(string url)
    {
      if (_websockets.TryGetValue(url, out BinanceWebSocketDetails? details))
      {
        _websockets.Remove(url);
        try
        {
          await details.WebSocket.DisconnectAsync();
        }
        catch (TaskCanceledException ex)
        {
          return new WebsocketRequestResult() { Success = true };
        }
        catch (Exception ex)
        {
          return new WebsocketRequestResult() { Success = false, Exception = ex };
        }
        details.WebSocket.OnConnected -= WebSocket_OnConnected;
        details.WebSocket.OnDisconnected -= WebSocket_OnDisconnected;
      }
      return new WebsocketRequestResult() { Success = true };
    }

    private async Task<BinanceWebSocketDetails> TryCreateWebSocket(
        string symbol,
        string url,
        CEWebSocketMessageType type,
        bool setupDataProcessing
    )
    {
      if (_websockets.TryGetValue(url, out var websocketDetails))
      {
        return websocketDetails;
      }
      else
      {
        CEWebSocketPublic websocket = new(CEConfiguration, url)
        {
          Alias = symbol
        };
        switch (type)
        {
          case CEWebSocketMessageType.Trades:
            websocket.Alias += TradesChannelChar;
            break;
          case CEWebSocketMessageType.OrderBook:
            websocket.Alias += OrderBookChannelChar;
            break;
          case CEWebSocketMessageType.Candlesticks:
            websocket.Alias += CandlesticksChannelChar;
            break;
        }
        websocket.Depth = Depth;
        websocket.IsSnapshotOnly = IsSnapshotOnly;
        websocketDetails = new BinanceWebSocketDetails()
        {
          MessageType = type,
          Name = url,
          WebSocket = websocket,
          Symbol = symbol,
        };
        _websockets.Add(url, websocketDetails);
        if (setupDataProcessing)
        {
          websocket.OnMessageReceived += (details, text) =>
          {
            BinanceWebSocket_OnMessageReceived(websocketDetails, text);
          };
        }
        else
        {
          websocket.OnMessageReceived += (details, text) =>
          {
            OnMessageReceived?.Invoke(details, text);
          };
        }
        websocket.OnConnected += WebSocket_OnConnected;
        websocket.OnDisconnected += WebSocket_OnDisconnected;
        await websocket.ConnectAsync();
        await websocket.StartAsync();
        return websocketDetails;
      }
    }

    private void BinanceWebSocket_OnMessageReceived(
        BinanceWebSocketDetails details,
        string text
    )
    {
      try
      {
        switch (details.MessageType)
        {
          case CEWebSocketMessageType.OrderBook:
            ProcessOrderBookMessage(details, text);
            break;
          case CEWebSocketMessageType.Trades:
            ProcessTradeMessage(details, text);
            break;
          case CEWebSocketMessageType.Candlesticks:
            ProcessCandlesticksMessage(details, text);
            break;
        }
      }
      catch (Exception ex)
      {
        Log.Logger.Error(
            "{exchange}: Error parsing message: {ex}",
            CEConfiguration.Name,
            ex
        );
      }
    }

    private void ProcessCandlesticksMessage(BinanceWebSocketDetails details, string json)
    {
      BinanceKlineMessage? klineMessage = JsonSerializer.Deserialize<BinanceKlineMessage>(
          json
      );
      if (klineMessage == null || details == null || klineMessage.Kline.HighPrice == 0)
        return;
      CandlestickUpdate?.Invoke(
          new CECandlestick()
          {
            Symbol = details.Symbol,
            Exchange = CEExchangeType.BinanceUS,
            ReceivedTimestamp = DateTimeOffset.UtcNow,
            StartTime = DateTimeOffset.FromUnixTimeMilliseconds(
                  klineMessage.Kline.StartTime
              ),
            EndTime = klineMessage.Kline.IsFinal
                  ? DateTimeOffset.FromUnixTimeMilliseconds(klineMessage.Kline.EndTime)
                  : DateTimeOffset.UtcNow,
            Timeframe = details.CandlestickTimeFrame,
            Open = klineMessage.Kline.OpenPrice,
            Close = klineMessage.Kline.ClosePrice,
            High = klineMessage.Kline.HighPrice,
            Low = klineMessage.Kline.LowPrice,
            BaseVolume = klineMessage.Kline.BaseAssetVolume,
            QuoteVolume = klineMessage.Kline.QuoteAssetVolume,
          }
      );
    }

    private void ProcessTradeMessage(BinanceWebSocketDetails details, string json)
    {
      BinanceTradeMessage? tradeMessage = JsonSerializer.Deserialize<BinanceTradeMessage>(
          json
      );

      if (tradeMessage == null || details == null)
        return;

      TradeUpdate?.Invoke(
          new CETrade()
          {
            Exchange = CEConfiguration.Name,
            Symbol = details.Symbol,
            Price = tradeMessage.Price,
            Size = tradeMessage.Quantity,
            Side = tradeMessage.IsBuyerMaker ? CETradeSide.Buy : CETradeSide.Sell,
            ReceivedTimestamp = DateTimeOffset.UtcNow,
            Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(tradeMessage.EventTime),
          }
      );
    }

    private void ProcessOrderBookMessage(BinanceWebSocketDetails details, string json)
    {
      if (details.IsBuffering)
      {
        details.BufferedJson.Add(json);
        return;
      }
      details.WebSocket.AcquireOrderBookLock(details.Symbol);
      try
      {
        BinanceOrderBookUpdate? update = JsonSerializer.Deserialize<BinanceOrderBookUpdate>(
            json
        );
        if (update == null || details.WebSocket == null)
          return;
        if (!details.FoundFirstUpdate)
        {
          if (
              update.FirstUpdateId <= details.SnapshotLastUpdateId + 1
              && update.LastUpdateId >= details.SnapshotLastUpdateId + 1
          )
          {
            details.FoundFirstUpdate = true;
            details.LastUpdateId = update.LastUpdateId;
          }
          else
            return;
        }
        else
        {
          if (update.LastUpdateId <= details.LastUpdateId)
            throw new Exception("UpdateIds out of order");
        }

        if (details.Symbol == null)
        {
          Log.Error("BinanceWebSocket_OnMessageReceived: Symbol is null");
          return;
        }

        if (!details.WebSocket.Bids.TryGetValue(details.Symbol, out var bids))
        {
          bids = new Dictionary<decimal, decimal>();
          details.WebSocket.Bids.Add(details.Symbol, bids);
        }
        else
        {
          bids.Clear();
        }
        if (!details.WebSocket.Asks.TryGetValue(details.Symbol, out var asks))
        {
          asks = new Dictionary<decimal, decimal>();
          details.WebSocket.Asks.Add(details.Symbol, asks);
        }
        else
        {
          asks.Clear();
        }
        if (update.Bids != null)
        {
          foreach (var bid in update.Bids)
          {
            bids.Add(bid.Price, bid.Quantity);
          }
        }

        if (update.Asks != null)
        {
          foreach (var ask in update.Asks)
          {
            asks.Add(ask.Price, ask.Quantity);
          }
        }
        bool hasUpdate = false;
        CEBook updatedBook = details.WebSocket.GetCombinedBook(
            details.Symbol,
            bids,
            asks,
            ref hasUpdate
        );
        if (hasUpdate)
        {
          OrderBookUpdate?.Invoke(updatedBook);
        }
      }
      finally
      {
        details.WebSocket.ReleaseOrderBookLock(details.Symbol);
      }
    }

    public Task ConnectAsync()
    {
      Log.Logger.Information("Binance::Connect is not necessary");
      return Task.FromResult(Task.CompletedTask);
    }

    public Task StartAsync()
    {
      Log.Logger.Information("Binance::Start is not necessary");
      return Task.FromResult(Task.CompletedTask);
    }

    private async Task<WebsocketRequestResult> GetCandlestickSnapshot(
        BinanceWebSocketDetails details
    )
    {
      //https://api.binance.us/api/v3/klines?symbol=BNBBTC&interval=1m&limit=1
      CEWebSocketPublic? publicSocket =
          _websockets.First().Value.WebSocket as CEWebSocketPublic;
      if (publicSocket == null)
        return new WebsocketRequestResult()
        {
          Success = false,
          Exception = new InvalidOperationException(
                $"{nameof(publicSocket)} cannot be null."
            ),
        };
      string url =
          $"https://api.binance.us/api/v3/klines?symbol={details.Symbol}&interval={details.CandlestickTimeFrameString}";
      // Send GET request
      try
      {
        using (var http = new HttpClient())
        {
          string response = await http.GetStringAsync(url);
          var jsonDocument = JsonDocument.Parse(response);
          var rootElement = jsonDocument.RootElement;
          foreach (var change in rootElement.EnumerateArray())
          {
            long startTime = change[0].GetInt64();
            decimal open = decimal.Parse(
                change[1].GetString()
                    ?? throw new Exception("Invalid data from binance kline request")
            );
            decimal high = decimal.Parse(
                change[2].GetString()
                    ?? throw new Exception("Invalid data from binance kline request")
            );
            decimal low = decimal.Parse(
                change[3].GetString()
                    ?? throw new Exception("Invalid data from binance kline request")
            );
            decimal close = decimal.Parse(
                change[4].GetString()
                    ?? throw new Exception("Invalid data from binance kline request")
            );
            decimal volume = decimal.Parse(
                change[5].GetString()
                    ?? throw new Exception("Invalid data from binance kline request")
            );
            long closeTime = change[6].GetInt64();
            decimal quoteAssetVolume = decimal.Parse(
                change[7].GetString()
                    ?? throw new Exception("Invalid data from binance kline request")
            );
            long numberOfTrades = change[8].GetInt64();
            CandlestickUpdate?.Invoke(
                new CECandlestick()
                {
                  Symbol = details.Symbol,
                  Exchange = CEExchangeType.BinanceUS,
                  ReceivedTimestamp = DateTimeOffset.UtcNow,
                  StartTime = DateTimeOffset.FromUnixTimeMilliseconds(startTime),
                  EndTime = DateTimeOffset.FromUnixTimeMilliseconds(closeTime),
                  Timeframe = details.CandlestickTimeFrame,
                  Open = open,
                  High = high,
                  Low = low,
                  Close = close,
                  BaseVolume = volume,
                  QuoteVolume = close * volume,
                }
            );
          }
        }
        return new WebsocketRequestResult() { Success = true, Exception = null };
      }
      catch (Exception ex)
      {
        return new WebsocketRequestResult() { Success = false, Exception = ex };
      }
    }

    private async Task<WebsocketRequestResult> GetOrderBookSnapshot(
        BinanceWebSocketDetails details
    )
    {
      //https://www.binance.us/api/v1/depth?symbol=BNBBTC&limit=1000
      CEWebSocketPublic? publicSocket = details.WebSocket as CEWebSocketPublic;
      if (details.Symbol == null)
      {
        Log.Error("BinanceWebSocket_GetSnapshot: Symbol is null");
        return new WebsocketRequestResult()
        {
          Success = false,
          Exception = new InvalidOperationException(
                $"{nameof(details)} Symbol cannot be null."
            ),
        };
      }
      publicSocket.AcquireOrderBookLock(details.Symbol);
      try
      {
        string url =
            $"https://www.binance.us/api/v1/depth?symbol={details.Symbol}&limit=1000";
        // Send GET request
        using (var http = new HttpClient())
        {
          string response = await http.GetStringAsync(url);
          BinanceOrderBookSnapshot? snapshot =
              JsonSerializer.Deserialize<BinanceOrderBookSnapshot>(response);
          if (snapshot == null)
          {
            Log.Error("BinanceWebSocket_GetSnapshot: Snapshot is null");
            return new WebsocketRequestResult()
            {
              Success = false,
              Exception = new InvalidOperationException(
                    $"{nameof(snapshot)} cannot be null."
                ),
            };
          }
          if (!publicSocket.Bids.TryGetValue(details.Symbol, out var bids))
          {
            bids = new Dictionary<decimal, decimal>();
            publicSocket.Bids.Add(details.Symbol, bids);
          }
          else
          {
            bids.Clear();
          }
          if (!publicSocket.Asks.TryGetValue(details.Symbol, out var asks))
          {
            asks = new Dictionary<decimal, decimal>();
            publicSocket.Asks.Add(details.Symbol, asks);
          }
          else
          {
            asks.Clear();
          }

          if (snapshot.Bids != null)
          {
            foreach (var bid in snapshot.Bids)
            {
              bids.Add(bid.Price, bid.Quantity);
            }
          }

          if (snapshot.Asks != null)
          {
            foreach (var ask in snapshot.Asks)
            {
              asks.Add(ask.Price, ask.Quantity);
            }
          }
          bool hasUpdate = false;
          CEBook updatedBook = publicSocket.GetCombinedBook(
              details.Symbol,
              bids,
              asks,
              ref hasUpdate
          );
          details.SnapshotLastUpdateId = snapshot.LastUpdateId;
        }
        return new WebsocketRequestResult() { Success = true };
      }
      catch (Exception ex)
      {
        Log.Logger.Error(
            "{exchange}: Error getting snapshot: {ex}",
            CEConfiguration.Name,
            ex
        );
        return new WebsocketRequestResult() { Success = false, Exception = ex };
      }
      finally
      {
        details.IsBuffering = false;
        publicSocket.ReleaseOrderBookLock(details.Symbol);
        foreach (var json in details.BufferedJson)
        {
          BinanceWebSocket_OnMessageReceived(details, json);
        }
      }
    }

    public async Task DisconnectAsync()
    {
      foreach (var client in _websockets)
      {
        await client.Value.WebSocket.DisconnectAsync();
      }
    }

    private void WebSocket_OnDisconnected(ICEWebSocket obj)
    {
      OnDisconnected?.Invoke(obj);
    }

    private void WebSocket_OnConnected(ICEWebSocket obj)
    {
      OnConnected?.Invoke(obj);
    }

    public Task<WebsocketRequestResult> SendRequestAsync(
        string json,
        CancellationTokenSource? source = null
    )
    {
      throw new NotImplementedException();
    }

    public Task<WebsocketRequestResult> SubscribeLevel2Async(string pair)
    {
      throw new NotImplementedException();
    }

    public Task<WebsocketRequestResult> UnsubscribeLevel2Async(string pair)
    {
      throw new NotImplementedException();
    }

    public Task<WebsocketRequestResult> SubscribeHeartbeatsAsync()
    {
      throw new NotImplementedException();
    }
  }
}
