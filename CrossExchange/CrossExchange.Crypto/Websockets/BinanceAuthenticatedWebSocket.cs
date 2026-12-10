using CrossExchange.Crypto.Json;
using CrossExchange.Models;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Serilog;
using System.Net.Http.Json;
using System.Text.Json;

namespace CrossExchange.Crypto.Websockets
{
  public class BinanceAuthenticatedWebSocket : CEWebSocket, ICEAuthenticatedWebSocket
  {
    private string _listenKey = string.Empty;

    public Action<CEOrder>? OrderUpdate { get; set; }
    public Action<CETrade>? TradeUpdate { get; set; }
    public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

    public BinanceAuthenticatedWebSocket(CEExchange binanceConfig)
    {
      CEConfiguration.Merge(binanceConfig);
    }

    public async Task RunAsync()
    {
      _listenKey = await GetAuthenticationKeyAsync();
      WsUrl = $"wss://stream.binance.us:9443/ws/{_listenKey}";
      OnMessageReceived += BinanceWebSocket_OnMessageReceived;
      await ConnectAsync();
      await StartAsync();
      _ = StartKeepAliveAsync();
    }

    private void BinanceWebSocket_OnMessageReceived(ICEWebSocket arg1, string text)
    {
      if (_cancellationTokenSource.IsCancellationRequested)
      {
        OnMessageReceived -= BinanceWebSocket_OnMessageReceived;
        return;
      }
      try
      {
        var message = JsonSerializer.Deserialize<BinanceWebSocketMessage>(text);
        if (message == null) return;
        switch (message.EventType)
        {
          case "executionReport":
            var orderMessage = JsonSerializer.Deserialize<BinanceOrderMessage>(text);
            if (orderMessage != null)
            {
              ProcessOrderMessage(orderMessage);
            }
            break;
          case "outboundAccountPosition":
            var balanceMessage = JsonSerializer.Deserialize<BinanceAccountBalanceMessage>(text);
            if (balanceMessage != null)
            {
              ProcessAccountBalanceMessage(balanceMessage);
            }
            break;
        }
      }
      catch (Exception ex)
      {
        Log.Logger.Error("Error processing message: {message} Error: {ex}", text, ex);
      }
    }

    private void ProcessOrderMessage(BinanceOrderMessage orderMessage)
    {
      CEOrder ceOrder = new()
      {
        Exchange = Exchange,
        OrderId = orderMessage.OrderId.ToString(),
        ClientOrderId = orderMessage.OrderId.ToString(),
        TimeStamp = DateTime.UtcNow,
        Symbol = orderMessage.Symbol,
        Side = orderMessage.Side == "BUY" ? Models.Enums.CEOrderSide.BuyOpen : Models.Enums.CEOrderSide.SellClose,
        Price = orderMessage.Price,
        Size = orderMessage.Size,
        SizeFilled = orderMessage.SizeFilled
      };
      ceOrder.Status = ceOrder.GetStatusFromString(CEConfiguration.Name, orderMessage.ExecutionType);
      if (orderMessage.ExecutionType == "TRADE")
      {
        CETrade ceTrade = new CETrade()
        {
          OrderId = orderMessage.OrderId.ToString(),
          ReceivedTimestamp = DateTime.UtcNow,
          Exchange = Exchange,
          Price = orderMessage.LastTradePrice,
          Size = orderMessage.SizeFilled,
          Side = ceOrder.Side == Models.Enums.CEOrderSide.BuyOpen ? Models.Enums.CETradeSide.Buy : Models.Enums.CETradeSide.Sell,
          Symbol = ceOrder.Symbol,
          Timestamp = DateTime.UtcNow
        };
        TradeUpdate?.Invoke(ceTrade);
      }
      OrderUpdate?.Invoke(ceOrder);
    }

    private void ProcessAccountBalanceMessage(BinanceAccountBalanceMessage balanceMessage)
    {
      CEAccountBalance ceBalance = new()
      {
        Timestamp = DateTime.UtcNow,
        Exchange = CEConfiguration.Name,
        Balances = balanceMessage.Balances.ToDictionary(
              b => b.Asset,
              b => new CEAssetBalance
              {
                Available = b.Free,
                Locked = b.Locked
              })
      };
      AccountBalanceUpdate?.Invoke(ceBalance);
    }

    public async Task<string> GetAuthenticationKeyAsync()
    {
      const string apiUrl = "https://api.binance.us/api/v3/userDataStream";
      using (HttpClient client = new())
      {
        client.DefaultRequestHeaders.Add("X-MBX-APIKEY", CEConfiguration.PublicAPIKey);
        HttpResponseMessage response = await client.PostAsync(apiUrl, null);

        string responseString = await response.Content.ReadAsStringAsync();
        using JsonDocument doc = JsonDocument.Parse(responseString);
        if (doc.RootElement.TryGetProperty("listenKey", out JsonElement listenKeyElement))
        {
          return listenKeyElement.GetString() ?? string.Empty;
        }
      }
      return string.Empty;
    }

    public async Task StartKeepAliveAsync()
    {
      var timer = new PeriodicTimer(TimeSpan.FromMinutes(30));
      try
      {
        while (await timer.WaitForNextTickAsync(_cancellationTokenSource.Token))
        {
          await KeepAliveAsync();
        }
      }
      catch (OperationCanceledException)
      {
        // Handle cancellation
      }
    }

    public async Task KeepAliveAsync()
    {
      const string apiUrl = "https://api.binance.us/api/v3/userDataStream";
      using HttpClient client = new();
      client.DefaultRequestHeaders.Add("X-MBX-APIKEY", CEConfiguration.PublicAPIKey);
      var extendStreamRequest = new
      {
        listenKey = _listenKey
      };
      _ = await client.PutAsJsonAsync(apiUrl, extendStreamRequest);
    }
  }
}
