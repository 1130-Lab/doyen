using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CrossExchange.Crypto.Json.Kraken;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Serilog;

namespace CrossExchange.Crypto.Websockets
{
  public class KrakenAuthenticatedWebSocket : CEWebSocket, ICEAuthenticatedWebSocket
  {
    private string? _token;

    public Action<CEOrder>? OrderUpdate { get; set; }
    public Action<CETrade>? TradeUpdate { get; set; }
    public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

    public KrakenAuthenticatedWebSocket(CEExchange krakenConfig)
    {
      CEConfiguration.Merge(krakenConfig);
      WsUrl = "wss://ws-auth.kraken.com/v2";
      OnMessageReceived += CEKrakenWebSocket_OnMessageReceived;
    }

    public async Task SubscribeToUserExecutionsActivityAsync()
    {
      _token ??= await GetAuthenticationKeyAsync();
      await SubscribeToUserFeedAsync("executions", _token);
    }

    public async Task SubscribeToUserBalanceActivityAsync()
    {
      _token ??= await GetAuthenticationKeyAsync();
      await SubscribeToUserFeedAsync("balances", _token);
    }

    public async Task SubscribeToUserOrderActivityAsync()
    {
      _token ??= await GetAuthenticationKeyAsync();
      await SubscribeToUserFeedAsync("openOrders", _token);
    }

    public async Task SubscribeToUserTradeActivityAsync()
    {
      _token ??= await GetAuthenticationKeyAsync();
      await SubscribeToUserFeedAsync("ownTrades", _token);
    }

    private async Task SubscribeToUserFeedAsync(string feedName, string token)
    {
      var subscriptionMessage = new
      {
        method = "subscribe",
        @params = new { channel = feedName, token },
      };

      string json = JsonSerializer.Serialize(subscriptionMessage);
      await SendRequestAsync(json);
    }

    private void CEKrakenWebSocket_OnMessageReceived(ICEWebSocket arg1, string message)
    {
      try
      {
        using JsonDocument doc = JsonDocument.Parse(message);
        JsonElement root = doc.RootElement;
        if (root.TryGetProperty("channel", out var type))
        {
          string channelName = type.ToString();
          if (root.TryGetProperty("data", out var data))
          {
            switch (channelName)
            {
              case "executions":
                ProcessExecutionsActivity(data.GetRawText());
                break;
              case "openOrders":
                ProcessUserOrderActivity(data.GetRawText());
                break;
              case "ownTrades":
                ProcessUserTradeActivity(data.GetRawText());
                break;
              case "balances":
                ProcessUserBalanceActivity(data.GetRawText());
                break;
            }
          }
        }
      }
      catch (Exception ex)
      {
        Log.Logger.Error("{exchange}: Error parsing message: {ex}", Name, ex);
      }
    }

    private void ProcessExecutionsActivity(string data)
    {
      List<KrakenExecutionMessage>? executions = JsonSerializer.Deserialize<
          List<KrakenExecutionMessage>
      >(data);
      if (executions == null)
        return;

      foreach (KrakenExecutionMessage execution in executions)
      {
        if (execution.ExecutionType == "trade")
        {
          CETrade trade = new()
          {
            OrderId = execution.OrderId!,
            ReceivedTimestamp = DateTimeOffset.UtcNow,
            Price = execution.LastPrice,
            Size = execution.LastQuantity,
            Side = execution.Side == "buy" ? CETradeSide.Buy : CETradeSide.Sell,
            Symbol = execution.Symbol!,
            Exchange = CEConfiguration!.Name,
            Timestamp = DateTimeOffset.UtcNow,
          };
          TradeUpdate?.Invoke(trade);
        }
        else
        {
          CEOrder ceOrder = new()
          {
            Exchange = Exchange,
            OrderId = execution.OrderId!,
            ClientOrderId = execution.OrderId,
            TimeStamp = DateTime.UtcNow,
            Symbol = execution.Symbol,
            Side =
                  execution.Side == "buy" ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
          };
          ceOrder.Status = ceOrder.GetStatusFromString(
              CEConfiguration.Name,
              execution.ExecutionType ?? string.Empty
          );

          switch (ceOrder.Status)
          {
            case CEOrderStatus.Amended:
            case CEOrderStatus.Opening:
              ceOrder.Price = execution.LimitPrice;
              ceOrder.Size = execution.OrderQuantity;
              break;
            case CEOrderStatus.PartiallyFilled:
              ceOrder.FillPrice = execution.CumulativeCost;
              ceOrder.SizeFilled = execution.CumulativeQuantity;
              break;
          }
          OrderUpdate?.Invoke(ceOrder);
        }
      }
    }

    private void ProcessUserBalanceActivity(string data)
    {
      List<KrakenBalanceMessage>? balances = JsonSerializer.Deserialize<
          List<KrakenBalanceMessage>
      >(data);
      if (balances == null)
        return;

      CEAccountBalance ceBalance = new()
      {
        Exchange = CEConfiguration.Name,
        Timestamp = DateTime.UtcNow,
        Balances = []
      };
      foreach (var balance in balances)
      {
        ceBalance.Balances.Add(
            balance.Asset ?? string.Empty,
            new CEAssetBalance() { Available = balance.Balance, Locked = 0 }
        );
      }
      AccountBalanceUpdate?.Invoke(ceBalance);
    }

    private void ProcessUserTradeActivity(string dataText)
    {
      var tradesDict = JsonSerializer.Deserialize<
          List<Dictionary<string, KrakenOwnTradeMessage>>
      >(dataText);
      if (tradesDict == null || tradesDict.Count == 0)
      {
        return;
      }
      foreach (var tradeItem in tradesDict)
      {
        foreach (var trade in tradeItem)
        {
          CETrade ceTrade = new()
          {
            Price = decimal.Parse(trade.Value.Price),
            Size = decimal.Parse(trade.Value.Volume),
            Side = trade.Value.Type == "buy" ? CETradeSide.Buy : CETradeSide.Sell,
            Symbol = trade.Value.Pair,
            Exchange = CEConfiguration.Name,
            Timestamp = DateTimeOffset.UtcNow,
          };
          TradeUpdate?.Invoke(ceTrade);
        }
      }
    }

    private void ProcessUserOrderActivity(string dataText)
    {
      if (string.IsNullOrEmpty(dataText) || dataText.Equals("[]"))
        return;
      Log.Logger.Information("Parsing openOrders message: {dataText}", dataText);
      var ordersDict = JsonSerializer.Deserialize<
          List<Dictionary<string, KrakenOpenOrderMessage>>
      >(dataText);
      if (ordersDict == null || ordersDict.Count == 0)
      {
        return;
      }
      foreach (var orderItems in ordersDict)
      {
        foreach (var order in orderItems)
        {
          CEOrder ceOrder = new()
          {
            Exchange = Exchange,
            ClientOrderId = order.Key,
            TimeStamp = DateTime.UtcNow,
          };
          if (order.Value.Description != null)
          {
            ceOrder.Side =
                order.Value.Description.Side == "buy"
                    ? CEOrderSide.BuyOpen
                    : CEOrderSide.SellClose;
            ceOrder.Symbol = order.Value.Description.Pair;
            if (decimal.TryParse(order.Value.Description.Price, out decimal price))
            {
              ceOrder.Price = price;
            }
          }
          if (decimal.TryParse(order.Value.Volume, out decimal volume))
          {
            ceOrder.Size = volume;
          }
          if (decimal.TryParse(order.Value.VolumeExecuted, out decimal volumeExecuted))
          {
            ceOrder.SizeFilled = volumeExecuted;
          }
          ceOrder.Status = ceOrder.GetStatusFromString(
              CEConfiguration.Name,
              order.Value.StatusRaw
          );
          OrderUpdate?.Invoke(ceOrder);
        }
      }
    }

    public async Task<string> GetAuthenticationKeyAsync()
    {
      const string apiUrl = "https://api.kraken.com/0/private/GetWebSocketsToken";
      string apiKey = CEConfiguration.PublicAPIKey ?? string.Empty;
      string apiSecret = CEConfiguration.PrivateAPIKey ?? string.Empty;
      string nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
      string postData = "nonce=" + nonce;

      string apiSign = GenerateSignature(
          apiSecret,
          "/0/private/GetWebSocketsToken",
          nonce,
          postData
      );

      using HttpClient client = new();
      client.DefaultRequestHeaders.Add("API-Key", apiKey);
      client.DefaultRequestHeaders.Add("API-Sign", apiSign);

      var content = new StringContent(
          postData,
          Encoding.UTF8,
          "application/x-www-form-urlencoded"
      );
      HttpResponseMessage response = await client.PostAsync(apiUrl, content);

      string responseString = await response.Content.ReadAsStringAsync();
      Console.WriteLine("Token Response: " + responseString);

      using JsonDocument doc = JsonDocument.Parse(responseString);
      if (
          doc.RootElement.TryGetProperty("result", out JsonElement result)
          && result.TryGetProperty("token", out JsonElement tokenElement)
      )
      {
        return tokenElement.GetString() ?? string.Empty;
      }
      return string.Empty;
    }

    private static string GenerateSignature(string secret, string path, string nonce, string postData)
    {
      using SHA256 sha256 = SHA256.Create();
      // Step 1: Compute SHA256 hash of nonce + postData
      byte[] noncePostDataBytes = Encoding.UTF8.GetBytes(nonce + postData);
      byte[] sha256Hash = sha256.ComputeHash(noncePostDataBytes);

      // Step 2: Base64 decode API secret
      byte[] secretBytes = Convert.FromBase64String(secret);

      // Step 3: Concatenate API path with hash from step 1
      byte[] pathBytes = Encoding.UTF8.GetBytes(path);
      byte[] hmacData = new byte[pathBytes.Length + sha256Hash.Length];
      Buffer.BlockCopy(pathBytes, 0, hmacData, 0, pathBytes.Length);
      Buffer.BlockCopy(sha256Hash, 0, hmacData, pathBytes.Length, sha256Hash.Length);

      // Step 4: Compute HMAC-SHA512 with the API secret
      using HMACSHA512 hmac = new(secretBytes);
      byte[] hmacSignature = hmac.ComputeHash(hmacData);
      return Convert.ToBase64String(hmacSignature);
    }

    public async Task RunAsync()
    {
      await ConnectAsync();
      await StartAsync();
      await SubscribeToUserExecutionsActivityAsync();
      await SubscribeToUserBalanceActivityAsync();
    }
  }
}
