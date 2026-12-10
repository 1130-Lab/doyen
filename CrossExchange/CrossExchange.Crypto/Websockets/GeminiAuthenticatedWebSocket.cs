using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Serilog;

namespace CrossExchange.Crypto.Websockets
{
  public class GeminiAuthenticatedWebSocket : CEWebSocket, ICEAuthenticatedWebSocket
  {
    public Action<CEOrder>? OrderUpdate { get; set; }
    public Action<CETrade>? TradeUpdate { get; set; }
    public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

    private double _lastNonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;

    public GeminiAuthenticatedWebSocket(CEExchange geminiConfig)
    {
      CEConfiguration.Merge(geminiConfig);
      WsUrl = "wss://api.gemini.com/v1/order/events"; // Gemini's authenticated WS endpoint
      OnMessageReceived += GeminiWebSocket_OnMessageReceived;
    }

    public async Task RunAsync()
    {
      await GetAuthenticationKeyAsync();
      await ConnectAsync();
      await StartAsync();
    }

    private void GeminiWebSocket_OnMessageReceived(ICEWebSocket sender, string text)
    {
      try
      {
        if (string.IsNullOrEmpty(text) || text.Equals("[]")) return;

        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;

        // Gemini sends an array of events per message
        if (root.ValueKind == JsonValueKind.Array)
        {
          foreach (var evt in root.EnumerateArray())
          {
            ProcessEvent(evt);
          }
        }
        else
        {
          ProcessEvent(root);
        }
      }
      catch (Exception ex)
      {
        Log.Logger.Error("Gemini WS: Error processing message: {Message} Exception: {Exception}", text, ex);
      }
    }

    private void ProcessEvent(JsonElement evt)
    {
      if (!evt.TryGetProperty("type", out var typeElem))
        return;
      switch (typeElem.GetString())
      {
        case "heartbeat":
        case "subscription_ack":
          // Ignore
          break;
        default:
          ProcessOrderEvent(evt);
          break;
      }
    }

    private void ProcessOrderEvent(JsonElement evt)
    {
      // Map Gemini event to CEOrder
      CEOrder ceOrder = new()
      {
        Exchange = CEExchangeType.Gemini,
        OrderId = evt.TryGetProperty("order_id", out var orderIdElem) ? orderIdElem.GetString() : null,
        ClientOrderId = evt.TryGetProperty("client_order_id", out var clientOrderIdElem) ? clientOrderIdElem.GetString() : null,
        Symbol = evt.TryGetProperty("symbol", out var symbolElem) ? symbolElem.GetString() : null,
        Side = evt.TryGetProperty("side", out var sideElem) && sideElem.GetString() == "buy" ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
        Price = evt.TryGetProperty("price", out var priceElem) && priceElem.ValueKind == JsonValueKind.String ? decimal.Parse(priceElem.GetString() ?? "0") : 0m,
        Size = evt.TryGetProperty("original_amount", out var origElem) && origElem.ValueKind == JsonValueKind.String ? decimal.Parse(origElem.GetString() ?? "0") : 0m,
        SizeFilled = evt.TryGetProperty("executed_amount", out var execElem) && execElem.ValueKind == JsonValueKind.String ? decimal.Parse(execElem.GetString() ?? "0") : 0m,
        TimeStamp = evt.TryGetProperty("timestamp", out var tsElem) && long.TryParse(tsElem.GetString(), out var unix)
          ? DateTimeOffset.FromUnixTimeMilliseconds(unix).UtcDateTime
          : DateTime.UtcNow
      };
      decimal remainingAmount = evt.TryGetProperty("remaining_amount", out var remElem) && remElem.ValueKind == JsonValueKind.String ? decimal.Parse(remElem.GetString() ?? "0") : 0m;

      bool isLive = evt.TryGetProperty("is_live", out var isLiveElem) && isLiveElem.ValueKind == JsonValueKind.True && isLiveElem.GetBoolean();
      bool isCancelled = evt.TryGetProperty("is_cancelled", out var isCancelledElem) && isCancelledElem.ValueKind == JsonValueKind.True && isCancelledElem.GetBoolean();

      if (isLive)
      {
        if (ceOrder.SizeFilled == 0)
        {
          ceOrder.Status = CEOrderStatus.PartiallyFilled;
        }
        else if (ceOrder.SizeFilled < ceOrder.Size)
        {
          ceOrder.Status = CEOrderStatus.Open;
        }
      }
      else if (isCancelled)
      {
        ceOrder.Status = CEOrderStatus.Cancelled;
      }
      else if (remainingAmount == 0m)
      {
        ceOrder.Status = CEOrderStatus.Filled;
      }
      else
      {
        ceOrder.Status = CEOrderStatus.Unknown;
      }

      OrderUpdate?.Invoke(ceOrder);

      // Trade event (fill)
      if (evt.TryGetProperty("fill", out var fillElem) && fillElem.ValueKind == JsonValueKind.Object)
      {
        var ceTrade = new CETrade
        {
          Price = fillElem.TryGetProperty("price", out var fillPriceElem) && fillPriceElem.ValueKind == JsonValueKind.String ? decimal.Parse(fillPriceElem.GetString() ?? "0") : 0m,
          Size = fillElem.TryGetProperty("amount", out var fillAmtElem) && fillAmtElem.ValueKind == JsonValueKind.String ? decimal.Parse(fillAmtElem.GetString() ?? "0") : 0m,
          Side = ceOrder.Side == CEOrderSide.BuyOpen ? CETradeSide.Buy : CETradeSide.Sell,
          Symbol = ceOrder.Symbol ?? "",
          Exchange = CEConfiguration.Name,
          Timestamp = ceOrder.TimeStamp
        };
        TradeUpdate?.Invoke(ceTrade);
      }
    }

    internal async Task GetBalancesAsync(GeminiClient client)
    {
      var balances = await client.GetAvailableBalances();
      AccountBalanceUpdate?.Invoke(new CEAccountBalance()
      {
        Balances = balances.ToDictionary(
              b => b.Key,
              b => new CEAssetBalance
              {
                Available = b.Value
              })
      });
    }

    public async Task<string> GetAuthenticationKeyAsync()
    {
      if (CEConfiguration == null) throw new InvalidOperationException("CEConfiguration is not set.");
      CustomHeaders.Clear();
      var payload = new
      {
        request = "/v1/order/events",
        nonce = GetNonce()
      };
      string payloadJson = JsonSerializer.Serialize(payload);
      string payloadBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(payloadJson));
      string signature = HmacSha384Sign(payloadBase64, CEConfiguration.PrivateAPIKey ?? throw new InvalidOperationException("Private API key is not set"));
      CustomHeaders.Add("Content-Type", "text/plain");
      CustomHeaders.Add("Content-Length", "0");
      CustomHeaders.Add("X-GEMINI-APIKEY", CEConfiguration.PublicAPIKey ?? throw new InvalidDataException("No API key provided"));
      CustomHeaders.Add("X-GEMINI-PAYLOAD", payloadBase64);
      CustomHeaders.Add("X-GEMINI-SIGNATURE", signature);
      CustomHeaders.Add("Cache-Control", "no-cache");

      return await Task.FromResult("success");
    }

    private static string HmacSha384Sign(string payloadBase64, string apiSecret)
    {
      // Gemini expects the API secret as a UTF-8 string, not base64
      var keyBytes = Encoding.UTF8.GetBytes(apiSecret);
      var payloadBytes = Encoding.UTF8.GetBytes(payloadBase64);

      using var hmac = new HMACSHA384(keyBytes);
      var hash = hmac.ComputeHash(payloadBytes);
      return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }

    private double GetNonce()
    {
      // Ensure the nonce is always increasing, even if called multiple times in the same millisecond
      double current = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000;
      double original, newValue;
      do
      {
        original = _lastNonce;
        newValue = Math.Max(current, original + 1);
      } while (Interlocked.CompareExchange(ref _lastNonce, newValue, original) != original);
      return newValue;
    }
  }
}
