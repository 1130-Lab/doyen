using Coinbase.Net.Clients;
using Coinbase.Net.Enums;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using ExchangeSharp;

namespace CrossExchange.Crypto.Exchange
{
  public class CoinbaseClient : ICrossExchangeClient
  {
    public CEExchangeType Exchange => CEExchangeType.Coinbase;

    private CoinbaseRestClient? _client;

    public CEExchange Configuration { get; set; }

    public bool OrderIdIsClientOrderId => false;

    private int _clientOrderIncrementor;
    private string _clientGuid => Guid.NewGuid().ToString("N").ToUpperInvariant();
    private string _clientOrderId =>
        _clientGuid + Interlocked.Increment(ref _clientOrderIncrementor);

    public CoinbaseClient()
    {
      Configuration = GetDefaultConfiguration();
    }

    public CoinbaseClient(CEExchange configuration)
    {
      Configuration = GetDefaultConfiguration();
      Configuration.Merge(configuration);
    }

    private static CEExchange GetDefaultConfiguration()
    {
      return new CEExchange()
      {
        Name = CEExchangeType.Coinbase,
        PairFormat = "{base}-{quote}",
      };
    }

    public Task<bool> Initialize()
    {
      try
      {
        _client = new CoinbaseRestClient(opts =>
        {
          opts.AutoTimestamp = false;
          if (
                      !string.IsNullOrEmpty(Configuration.PublicAPIKey)
                      && !string.IsNullOrEmpty(Configuration.PrivateAPIKey)
                  )
          {
            opts.ApiCredentials = new CryptoExchange.Net.Authentication.ApiCredentials(
                        Configuration.PublicAPIKey,
                        Configuration.PrivateAPIKey
                    );
          }
        });
        return Task.FromResult(true);
      }
      catch (Exception)
      {
        return Task.FromResult(true);
      }
    }

    public async Task<IEnumerable<CECandlestick>> GetCandlestickDataAsync(
        string symbol,
        int periodSeconds,
        DateTime? startTime = null,
        DateTime? endTime = null,
        int? limit = null
    )
    {
      CECandlestickTimeFrame timeframe = CEWebSocketPublic.GetTimeframe(periodSeconds);
      (KlineInterval exchangeInterval, bool requiresConstruction) = GetKlineInterval(
          periodSeconds
      );
      var candles = (
          await _client.AdvancedTradeApi.ExchangeData.GetKlinesAsync(
              symbol,
              exchangeInterval,
              startTime,
              endTime,
              limit
          )
      ).Data.Select(t => new CECandlestick()
      {
        Exchange = Exchange,
        Symbol = symbol,
        Open = t.OpenPrice,
        High = t.HighPrice,
        Low = t.LowPrice,
        Close = t.ClosePrice,
        StartTime = t.OpenTime,
        EndTime = t.OpenTime.AddSeconds(periodSeconds),
        BaseVolume = t.Volume,
        Timeframe = timeframe,
        QuoteVolume = 0m,
        ReceivedTimestamp = DateTime.UtcNow,
      });
      if (!requiresConstruction)
      {
        return candles;
      }
      else
      {
        var data = (
            await _client.AdvancedTradeApi.ExchangeData.GetKlinesAsync(
                symbol,
                exchangeInterval,
                startTime,
                endTime,
                limit
            )
        ).Data;
        int baseTimeFrame = GetTimeframeFromKlineInterval(exchangeInterval);
        ArtificialCandlestickManager manager = new(
            baseTimeFrame,
            timeframe,
            Exchange,
            symbol
        );
        return manager.CreateCandlesFromTimeSeries(candles.ToList());
      }
    }

    private static (KlineInterval exchangeInterval, bool requiresConstruction) GetKlineInterval(
        int periodSeconds
    )
    {
      return periodSeconds switch
      {
        60 => (KlineInterval.OneMinute, false),
        300 => (KlineInterval.FiveMinutes, false),
        900 => (KlineInterval.FifteenMinutes, false),
        3600 => (KlineInterval.OneHour, false),
        14400 => (KlineInterval.OneHour, true),
        86400 => (KlineInterval.OneDay, false),
        _ => throw new ArgumentException($"Unsupported period: {periodSeconds} seconds"),
      };
    }

    private static int GetTimeframeFromKlineInterval(KlineInterval interval)
    {
      return interval switch
      {
        KlineInterval.OneMinute => 60,
        KlineInterval.FiveMinutes => 300,
        KlineInterval.FifteenMinutes => 900,
        KlineInterval.OneHour => 3600,
        KlineInterval.OneDay => 86400,
        _ => throw new ArgumentException($"Unsupported interval: {interval}"),
      };
    }

    public async Task<Dictionary<string, CEQuote>> GetSymbolsAsync()
    {
      var content = await _client.AdvancedTradeApi.ExchangeData.GetSymbolsAsync();
      var quotes = content
          .Data.GroupBy(t => t.Symbol)
          .Select(t => new CEQuote()
          {
            Exchange = Exchange,
            Symbol = t.Key,
            Ask = t.Average(x => x.MidMarketPrice) ?? 0m,
            Bid = t.Average(x => x.MidMarketPrice) ?? 0m,
            Last = t.Average(x => x.LastPrice) ?? 0m,
          });
      return quotes.ToDictionary(k => k.Symbol);
    }

    public async Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50)
    {
      var data = await _client.AdvancedTradeApi.ExchangeData.GetTradeHistoryAsync(
          symbol,
          limit: limit
      );
      return data
          .Data.Trades.Select(t => new CETrade()
          {
            Exchange = Exchange,
            Price = t.Price,
            Size = t.Quantity,
            OrderId = t.TradeId,
            Timestamp = t.Timestamp,
            ReceivedTimestamp = DateTime.UtcNow,
            Side =
                  t.OrderSide == Coinbase.Net.Enums.OrderSide.Buy
                      ? CETradeSide.Buy
                      : CETradeSide.Sell,
            Symbol = t.Symbol,
          })
          .ToList();
    }

    public async Task<Dictionary<string, decimal>> GetAvailableBalances()
    {
      var balances = new Dictionary<string, decimal>();
      var result = await _client.AdvancedTradeApi.Account.GetAccountsAsync();
      if (result.Success && result.Data != null)
      {
        foreach (var account in result.Data.Accounts)
        {
          // Use AvailableBalance.Value to get the decimal value
          if (account.AvailableBalance != null && account.AvailableBalance.Value > 0)
          {
            balances[account.Asset] = account.AvailableBalance.Value;
          }
        }
      }
      return balances;
    }

    public Task<string> GetExchangeSymbolFromGlobalSymbol(string symbol)
    {
      return Task.FromResult(symbol.Replace("_", "-").ToUpperInvariant());
    }

    public Task<string> GetGlobalSymbolFromExchangeSymbol(string symbol)
    {
      return Task.FromResult(symbol.Replace("-", "_").ToUpperInvariant());
    }

    public string GetNormalizedSymbol(string symbol)
    {
      return symbol.ToUpperInvariant();
    }

    public async Task<List<CEOrder>> GetOpenOrdersAsync()
    {
      var openOrders = await _client.AdvancedTradeApi.Trading.GetOrdersAsync();
      return openOrders
          .Data.Select(t => new CEOrder()
          {
            Exchange = Exchange,
            ClientOrderId = t.ClientOrderId,
            Symbol = t.Symbol,
            OrderId = t.OrderId,
            Side =
                  t.OrderSide == Coinbase.Net.Enums.OrderSide.Buy
                      ? CEOrderSide.BuyOpen
                      : CEOrderSide.SellClose,
            Price = t.OrderConfiguration.Price ?? 0m,
            Size = t.OrderConfiguration.Quantity ?? 0m,
            Status = GetOrderStatus(t.OrderStatus),
            TimeStamp = t.CreateTime,
            FillPrice = t.AverageFillPrice,
            SizeFilled = t.QuantityFilled,
          })
          .ToList();
    }

    public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol)
    {
      var openOrders = await _client.AdvancedTradeApi.Trading.GetOrdersAsync(
          symbols: new List<string> { symbol }
      );
      return openOrders
          .Data.Select(t => new CEOrder()
          {
            Exchange = Exchange,
            ClientOrderId = t.ClientOrderId,
            Symbol = t.Symbol,
            OrderId = t.OrderId,
            Side =
                  t.OrderSide == Coinbase.Net.Enums.OrderSide.Buy
                      ? CEOrderSide.BuyOpen
                      : CEOrderSide.SellClose,
            Price = t.OrderConfiguration.Price ?? 0m,
            Size = t.OrderConfiguration.Quantity ?? 0m,
            Status = GetOrderStatus(t.OrderStatus),
            TimeStamp = t.CreateTime,
            FillPrice = t.AverageFillPrice,
            SizeFilled = t.QuantityFilled,
          })
          .ToList();
    }

    private static CEOrderStatus GetOrderStatus(OrderStatus status)
    {
      return status switch
      {
        OrderStatus.Queued => CEOrderStatus.Opening,
        OrderStatus.Pending => CEOrderStatus.Opening,
        OrderStatus.Open => CEOrderStatus.Open,
        OrderStatus.Failed => CEOrderStatus.Rejected,
        OrderStatus.Expired => CEOrderStatus.Expired,
        OrderStatus.Filled => CEOrderStatus.Filled,
        OrderStatus.CancelQueued => CEOrderStatus.Cancelling,
        OrderStatus.Canceled => CEOrderStatus.Cancelled,
        _ => CEOrderStatus.Unknown,
      };
    }

    public async Task<CEOrder> SendOrder(
        string symbol,
        CEOrderSide side,
        decimal price,
        decimal amount,
        CEOrderType orderType = CEOrderType.Limit,
        decimal? stopPrice = null,
        bool postOnly = false
    )
    {
      var response = await _client.AdvancedTradeApi.Trading.PlaceOrderAsync(
          symbol,
          side == CEOrderSide.BuyOpen
              ? OrderSide.Buy
              : OrderSide.Sell,
          NewOrderType.Limit,
          amount,
          null,
          price,
          _clientOrderId,
          postOnly: postOnly
      );
      var result = response.Data;
      if (OrderIdIsClientOrderId)
      {
        result.SuccessResponse.ClientOrderId = result.SuccessResponse.OrderId;
      }
      return new CEOrder()
      {
        Exchange = Exchange,
        OrderId = result.SuccessResponse.OrderId,
        ClientOrderId = result.SuccessResponse.ClientOrderId,
        Symbol = symbol,
        TimeStamp = DateTime.UtcNow,
        Status = CEOrderStatus.Opening,
        Price = price,
        Side = side,
        Size = amount,
      };
    }

    public async Task CancelOrder(string orderId, string marketSymbol)
    {
      await _client.AdvancedTradeApi.Trading.CancelOrderAsync(orderId);
    }

    public async Task<bool> CancelOrder(string orderId)
    {
      var result = await _client.AdvancedTradeApi.Trading.CancelOrderAsync(orderId);
      return result.Success;
    }

    public async Task CancelAllOrders()
    {
      var data = await GetOpenOrdersAsync();
      foreach (var order in data)
      {
        await CancelOrder(order.OrderId);
      }
    }

    public async Task<(
        List<CEOrder> orders,
        List<CETrade> trades
    )> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
    {
      List<CEOrder> orders = await GetOpenOrdersAsync();
      List<CETrade> trades = new List<CETrade>();
      var data = await _client.AdvancedTradeApi.Trading.GetUserTradesAsync(
          startTime: afterDate
      );
      foreach (var item in data.Data.Trades)
      {
        if (item.TradeId != null)
        {
          trades.Add(
              new CETrade()
              {
                Exchange = Configuration.Name,
                Price = item.Price,
                Size = item.Quantity,
                Timestamp = item.Timestamp,
                ReceivedTimestamp = DateTime.UtcNow,
                Side =
                      item.OrderSide == OrderSide.Buy
                          ? CETradeSide.Buy
                          : CETradeSide.Sell,
                Symbol = item.Symbol,
                OrderId = item.OrderId,
              }
          );
        }
      }
      return (orders, trades);
    }

    // Missing interface methods that need implementation
    public Task<CEQuote> GetQuote(string symbol)
    {
      throw new NotImplementedException();
    }

    public Task<CEBook> GetOrderBook(string symbol, decimal levelSize, int maxLevels = 100)
    {
      throw new NotImplementedException();
    }

    public Task<CETopOfBook> GetTopOfBook(
        CEBookLevelSide side,
        string symbol,
        decimal levelSize = 0.005m,
        int maxLevels = 100
    )
    {
      throw new NotImplementedException();
    }

    public Task<Dictionary<string, decimal>> GetFeesAsync()
    {
      throw new NotImplementedException();
    }

    public Task<decimal> GetAvailableBalance(string symbol)
    {
      throw new NotImplementedException();
    }

    public Task<Dictionary<string, decimal>> GetAvailableTradingBalances()
    {
      throw new NotImplementedException();
    }

    public Task CancelOrders()
    {
      throw new NotImplementedException();
    }

    public Task<IWebSocket> GetOrdersWebSocketAsync(Action<ExchangeOrderResult> callback)
    {
      throw new NotImplementedException();
    }

    public Task<IWebSocket> GetTradesWebSocketAsync(
        string symbol,
        Func<KeyValuePair<string, ExchangeTrade>, Task> callback
    )
    {
      throw new NotImplementedException();
    }

    public Task<IWebSocket> GetOrderBookWebSocketAsync(
        string symbol,
        Action<ExchangeOrderBook> callback
    )
    {
      throw new NotImplementedException();
    }

    public CEBook ProcessOrderBookByAssetSize(ExchangeOrderBook data, decimal levelSize)
    {
      throw new NotImplementedException();
    }

    public CETopOfBook ProcessTopOfBook(CEBook orderBook, CEBookLevelSide side)
    {
      throw new NotImplementedException();
    }

    public ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
    {
      return new CoinbaseAuthenticatedWebSocket(Configuration);
    }

    public ICEPublicWebSocket GetPublicWebsocket()
    {
      return new CoinbasePublicWebSocket(Configuration);
    }
  }
}
