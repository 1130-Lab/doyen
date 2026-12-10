using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Serilog;

namespace CrossExchange.Crypto.Websockets
{
  public class CryptoComAuthenticatedWebSocket : CEWebSocket, ICEAuthenticatedWebSocket
  {
    private int _id;
    public int Id
    {
      get { return Interlocked.Increment(ref _id); }
    }

    public Action<CEOrder>? OrderUpdate { get; set; }
    public Action<CETrade>? TradeUpdate { get; set; }
    public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

    public CryptoComAuthenticatedWebSocket(CEExchange config)
    {
      CEConfiguration.Merge(config);
      WsUrl = "wss://stream.crypto.com/exchange/v1/user";
      OnMessageReceived += CryptoComWebSocket_OnMessageReceived;
    }

    public async Task RunAsync()
    {
      await ConnectAsync();
      await StartAsync();
      await AuthenticateAsync();
      await SubscribeToUserChannelsAsync();
    }

    public async Task<string> GetAuthenticationKeyAsync()
    {
      // For Crypto.com, the API key is used directly
      return await Task.FromResult(CEConfiguration.PublicAPIKey ?? string.Empty);
    }

    private async Task AuthenticateAsync()
    {
      var nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
      long id = Id;
      // method + id + api_key + parameter string + nonce
      var sigPayload = "public/auth" + id + CEConfiguration.PublicAPIKey + nonce;
      //using var hash = new HMACSHA256(Encoding.UTF8.GetBytes(_apiSecret ?? ""));
      //var computedHash = hash.ComputeHash(Encoding.UTF8.GetBytes(sigPayload));
      //var sig = Convert.ToHexString(computedHash).ToLower();
      string sig = "";
      using (var hash = new HMACSHA256(Encoding.UTF8.GetBytes(CEConfiguration.PrivateAPIKey ?? "")))
      {
        var computedHash = hash.ComputeHash(Encoding.UTF8.GetBytes(sigPayload));
        // .NET Standard 2.0 does not have Convert.ToHexString, so use StringBuilder
        var sb = new StringBuilder(computedHash.Length * 2);
        foreach (var b in computedHash)
        {
          sb.AppendFormat("{0:x2}", b);
        }
        sig = sb.ToString();
      }

      var req = new CryptoComAuthRequest
      {
        Method = "public/auth",
        Id = id,
        ApiKey = CEConfiguration.PublicAPIKey ?? string.Empty,
        Signature = sig,
        Nonce = nonce,
      };
      var json = JsonSerializer.Serialize(req);
      await SendRequestAsync(json);
    }

    private async Task SendHeartbeatAsync()
    {
      var req = new CryptoComRequest { Id = Id, Method = "public/respond-heartbeat" };
      var json = JsonSerializer.Serialize(req);
      await SendRequestAsync(json);
    }

    private async Task SubscribeToUserChannelsAsync()
    {
      var req = new
      {
        method = "subscribe",
        id = Id,
        nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        @params = new { channels = new[] { "user.order", "user.trade", "user.balance" } },
      };
      var json = JsonSerializer.Serialize(req);
      await SendRequestAsync(json);
    }

    private async void CryptoComWebSocket_OnMessageReceived(ICEWebSocket ws, string message)
    {
      try
      {
        using var doc = JsonDocument.Parse(message);
        var root = doc.RootElement;

        if (root.TryGetProperty("method", out var methodElem) && methodElem.GetString() == "public/respond-heartbeat")
        {
          await SendHeartbeatAsync();
        }

        if (root.TryGetProperty("result", out var resultElem) && resultElem.TryGetProperty("channel", out var channelElem))
        {
          var channel = channelElem.GetString();
          if (channel == "user.order")
          {
            var order = ParseOrder(resultElem);
            OrderUpdate?.Invoke(order);
          }
          else if (channel == "user.trade")
          {
            var trade = ParseTrade(resultElem);
            TradeUpdate?.Invoke(trade);
          }
          else if (channel == "user.balance")
          {
            var balance = ParseBalance(resultElem);
            AccountBalanceUpdate?.Invoke(balance);
          }
        }
      }
      catch (Exception ex)
      {
        Log.Logger.Information(ex.Message);
      }
    }

    private static CEOrder ParseOrder(JsonElement resultElem)
    {
      var order = new CEOrder();
      if (
          resultElem.TryGetProperty("data", out var dataElem)
          && dataElem.ValueKind == JsonValueKind.Array
          && dataElem.GetArrayLength() > 0
      )
      {
        foreach (var orderItem in dataElem.EnumerateArray())
        {
          order.Exchange = CEExchangeType.CryptoCom;
          order.OrderId = orderItem.TryGetProperty("order_id", out var orderIdElem)
              ? orderIdElem.GetString()
              : null;
          order.ClientOrderId = orderItem.TryGetProperty("client_oid", out var coid)
              ? coid.GetString()
              : null;
          order.Symbol = orderItem.GetProperty("instrument_name").GetString();
          order.Price = orderItem.TryGetProperty("price", out var price)
              ? decimal.Parse(price.GetString() ?? "0")
              : 0m;
          order.Size = orderItem.TryGetProperty("quantity", out var qty)
              ? decimal.Parse(qty.GetString() ?? "0")
              : 0m;
          order.FillPrice = orderItem.TryGetProperty("avg_price", out var avg)
              ? decimal.Parse(avg.GetString() ?? "0")
              : 0m;
          order.SizeFilled = orderItem.TryGetProperty(
              "cumulative_quantity",
              out var filled
          )
              ? decimal.Parse(filled.GetString() ?? "0")
              : 0m;
          order.Side =
              orderItem.GetProperty("side").GetString()?.ToLower() == "buy"
                  ? CEOrderSide.BuyOpen
                  : CEOrderSide.SellClose;
          order.Status = order.GetStatusFromString(
              CEExchangeType.CryptoCom,
              orderItem.GetProperty("status").GetString() ?? ""
          );
          order.TimeStamp =
              orderItem.TryGetProperty("update_time", out var utime)
              && utime.TryGetInt64(out var unix)
                  ? DateTimeOffset.FromUnixTimeMilliseconds(unix).UtcDateTime
                  : DateTime.UtcNow;
        }
      }
      return order;
    }

    private static CETrade ParseTrade(JsonElement resultElem)
    {
      var trade = new CETrade();
      if (
          resultElem.TryGetProperty("data", out var dataElem)
          && dataElem.ValueKind == JsonValueKind.Array
          && dataElem.GetArrayLength() > 0
      )
      {
        foreach (var tradeItem in dataElem.EnumerateArray())
        {
          trade.Exchange = CEExchangeType.CryptoCom;
          trade.Symbol = tradeItem.GetProperty("instrument_name").GetString() ?? "";
          trade.Size = tradeItem.TryGetProperty("traded_quantity", out var qty)
              ? decimal.Parse(qty.GetString() ?? "0")
              : 0m;
          trade.Price = tradeItem.TryGetProperty("traded_price", out var price)
              ? decimal.Parse(price.GetString() ?? "0")
              : 0m;
          trade.OrderId = tradeItem.TryGetProperty("order_id", out var oid)
              ? oid.GetString() ?? ""
              : "";
          trade.Side =
              tradeItem.GetProperty("side").GetString()?.ToLower() == "buy"
                  ? CETradeSide.Buy
                  : CETradeSide.Sell;
          if (
              tradeItem.TryGetProperty("trade_time", out var ts)
              && ts.TryGetInt64(out var unix)
          )
          {
            trade.Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(unix);
          }
          trade.ReceivedTimestamp = DateTime.UtcNow;
        }
      }
      return trade;
    }

    private CEAccountBalance ParseBalance(JsonElement resultElem)
    {
      var account = new CEAccountBalance
      {
        Exchange = CEExchangeType.CryptoCom,
        Timestamp = DateTime.UtcNow,
        Balances = []
      };

      if (
          resultElem.TryGetProperty("data", out var dataElem)
          && dataElem.ValueKind == JsonValueKind.Array
          && dataElem.GetArrayLength() > 0
      )
      {
        foreach (var item in dataElem.EnumerateArray())
        {
          if (
              item.TryGetProperty("position_balances", out var positionElems)
              && positionElems.ValueKind == JsonValueKind.Array
              && positionElems.GetArrayLength() > 0
          )
          {
            foreach (var balanceElem in positionElems.EnumerateArray())
            {
              var balance = ParseBalanceItem(balanceElem, out string symbol);
              account.Balances.Add(symbol, balance);
            }
          }
        }
      }

      return account;
    }

    private static CEAssetBalance ParseBalanceItem(JsonElement balanceElem, out string symbol)
    {
      symbol = balanceElem.GetProperty("instrument_name").GetString() ?? string.Empty;
      return new CEAssetBalance
      {
        Available = balanceElem.TryGetProperty("quantity", out var availableElem)
              ? decimal.Parse(availableElem.GetString() ?? "0")
              : 0m,
        Locked = balanceElem.TryGetProperty("reserved_qty", out var lockedElem)
              ? decimal.Parse(lockedElem.GetString() ?? "0")
              : 0m,
      };
    }

    public class CryptoComAuthRequest
    {
      [JsonPropertyName("id")]
      public long Id { get; set; }
      [JsonPropertyName("method")]
      public string Method { get; set; } = string.Empty;
      [JsonPropertyName("api_key")]
      public string ApiKey { get; set; } = string.Empty;
      [JsonPropertyName("sig")]
      public string Signature { get; set; } = string.Empty;
      [JsonPropertyName("nonce")]
      public long Nonce { get; set; }
    }

    public class CryptoComRequest
    {
      [JsonPropertyName("method")]
      public string Method { get; set; } = string.Empty;
      [JsonPropertyName("id")]
      public long Id { get; set; }
    }
  }
}
