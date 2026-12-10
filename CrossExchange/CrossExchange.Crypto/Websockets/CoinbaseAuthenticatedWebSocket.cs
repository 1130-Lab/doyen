using System.Text.Json;
using CrossExchange.Crypto.Json;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;

namespace CrossExchange.Crypto.Websockets
{
  public class CoinbaseAuthenticatedWebSocket : CEWebSocket, ICEAuthenticatedWebSocket
  {
    private readonly CoinbaseAuthenticator _coinbaseJwtHandler;

    public Action<CEOrder>? OrderUpdate { get; set; }
    public Action<CETrade>? TradeUpdate { get; set; }
    public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

    public CoinbaseAuthenticatedWebSocket(CEExchange coinbaseConfig)
    {
      CEConfiguration.Merge(coinbaseConfig);
      _coinbaseJwtHandler = new CoinbaseAuthenticator(
          coinbaseConfig.PublicAPIKey ?? string.Empty,
          coinbaseConfig.PrivateAPIKey ?? string.Empty
      );
    }

    public async Task RunAsync()
    {
      WsUrl = "wss://advanced-trade-ws.coinbase.com";
      OnMessageReceived += CoinbaseWebSocket_OnMessageReceived;
      await ConnectAsync();
      await StartAsync();
      await SubscribeAuthenticatedChannelsAsync();
    }

    private async Task SubscribeAuthenticatedChannelsAsync()
    {
      // Subscribe to user channels: "user.orders", "user.fills", "user.portfolio"
      var subscribeMsg = new
      {
        type = "subscribe",
        channel = "user",
        product_ids = Array.Empty<string>(), // empty for all
        jwt = _coinbaseJwtHandler.AuthToken,
      };
      var json = System.Text.Json.JsonSerializer.Serialize(subscribeMsg);
      await SendRequestAsync(json);
    }

    private void CoinbaseWebSocket_OnMessageReceived(ICEWebSocket websocket, string message)
    {
      if (_cancellationTokenSource.IsCancellationRequested)
      {
        OnMessageReceived -= CoinbaseWebSocket_OnMessageReceived;
        return;
      }

      CoinbaseUserMessage? coinbaseMessage = JsonSerializer.Deserialize<CoinbaseUserMessage>(
          message
      );
      if (coinbaseMessage == null)
        return;
      if (coinbaseMessage.Events == null)
        return;
      foreach (CoinbaseOrderEvent cbEvent in coinbaseMessage.Events)
      {
        List<CoinbaseOrder>? orders = cbEvent.Orders;
        if (orders == null)
          continue;
        foreach (CoinbaseOrder order in orders)
        {
          CEOrder ceOrder = new()
          {
            Exchange = Exchange,
            OrderId = order.OrderId,
            ClientOrderId = order.ClientOrderId,
            Side =
                  order.OrderSide == "BUY" ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
            Price = order.LimitPrice,
            Size = order.LeavesQuantity,
            FillPrice = order.AvgPrice,
            SizeFilled = order.CumulativeQuantity,
            Symbol = order.ProductId,
            TimeStamp = DateTime.UtcNow,
          };
          ceOrder.Status = ceOrder.GetStatusFromString(
              CEExchangeType.Coinbase,
              order.Status ?? ""
          );
          OrderUpdate?.Invoke(ceOrder);
        }
      }
    }

    public Task<string> GetAuthenticationKeyAsync()
    {
      return Task.FromResult(_coinbaseJwtHandler.AuthToken);
    }
  }
}
