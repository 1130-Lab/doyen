using System;
using System.Security.Cryptography;
using System.Text.Json.Serialization;

// https://docs.cdp.coinbase.com/coinbase-app/advanced-trade-apis/websocket/websocket-overview
namespace CrossExchange.Crypto.Json
{
    #region Private Models
    public class CoinbaseOrder
    {
        [JsonPropertyName("avg_price"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal AvgPrice { get; set; }

        [JsonPropertyName("cancel_reason")]
        public string? CancelReason { get; set; }

        [JsonPropertyName("client_order_id")]
        public string? ClientOrderId { get; set; }

        [JsonPropertyName("completion_percentage"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal CompletionPercentage { get; set; }

        [JsonPropertyName("contract_expiry_type")]
        public string? ContractExpiryType { get; set; }

        [JsonPropertyName("cumulative_quantity"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal CumulativeQuantity { get; set; }

        [JsonPropertyName("filled_value"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal FilledValue { get; set; }

        [JsonPropertyName("leaves_quantity"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal LeavesQuantity { get; set; }

        [JsonPropertyName("limit_price"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal LimitPrice { get; set; }

        [JsonPropertyName("number_of_fills"), JsonConverter(typeof(IntegerStringConverter))]
        public int NumberOfFills { get; set; }

        [JsonPropertyName("order_id")]
        public string? OrderId { get; set; }

        [JsonPropertyName("order_side")]
        public string? OrderSide { get; set; }

        [JsonPropertyName("order_type")]
        public string? OrderType { get; set; }

        [JsonPropertyName("outstanding_hold_amount"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal OutstandingHoldAmount { get; set; }

        [JsonPropertyName("post_only")]
        public string? PostOnly { get; set; }

        [JsonPropertyName("product_id")]
        public string? ProductId { get; set; }

        [JsonPropertyName("product_type")]
        public string? ProductType { get; set; }

        [JsonPropertyName("reject_reason")]
        public string? RejectReason { get; set; }

        [JsonPropertyName("retail_portfolio_id")]
        public string? RetailPortfolioId { get; set; }

        [JsonPropertyName("risk_managed_by")]
        public string? RiskManagedBy { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("stop_price"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal StopPrice { get; set; }

        [JsonPropertyName("time_in_force")]
        public string? TimeInForce { get; set; }

        [JsonPropertyName("total_fees"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal TotalFees { get; set; }

        [JsonPropertyName("total_value_after_fees"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal TotalValueAfterFees { get; set; }

        [JsonPropertyName("trigger_status")]
        public string? TriggerStatus { get; set; }

        [JsonPropertyName("creation_time")]
        public DateTimeOffset CreationTime { get; set; }

        [JsonPropertyName("end_time")]
        public DateTimeOffset EndTime { get; set; }

        [JsonPropertyName("start_time")]
        public DateTimeOffset StartTime { get; set; }
    }

    public class CoinbaseOrderEvent
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("orders")]
        public List<CoinbaseOrder>? Orders { get; set; }
    }

    public class CoinbaseUserMessage
    {
        [JsonPropertyName("channel")]
        public string? Channel { get; set; }

        [JsonPropertyName("client_id")]
        public string? ClientId { get; set; }

        [JsonPropertyName("timestamp")]
        public DateTimeOffset Timestamp { get; set; }

        [JsonPropertyName("sequence_num")]
        public int SequenceNum { get; set; }

        [JsonPropertyName("events")]
        public required List<CoinbaseOrderEvent> Events { get; set; }
    }

    #endregion

    public sealed class CoinbaseOrderBookMessage
    {
        [JsonPropertyName("channel")]
        public string? Channel { get; set; }

        [JsonPropertyName("client_id")]
        public string? ClientId { get; set; }

        [JsonPropertyName("timestamp")]
        public DateTimeOffset Timestamp { get; set; }

        [JsonPropertyName("sequence_num")]
        public int SequenceNum { get; set; }

        [JsonPropertyName("events")]
        public required List<CoinbaseOrderBookEvent> Events { get; set; }
    }

    public sealed class CoinbaseOrderBookEvent
    {
        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("product_id")]
        public required string Symbol { get; set; }

        [JsonPropertyName("updates")]
        public required List<CoinbaseOrderBookLevel> Updates { get; set; }
    }

    public sealed class CoinbaseOrderBookLevel
    {
        [JsonPropertyName("side")]
        public required string Side { get; set; } // e.g. "bid", "ask"

        [JsonPropertyName("event_time")]
        public DateTimeOffset EventTime { get; set; }

        [JsonPropertyName("price_level"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal PriceLevel { get; set; }

        [JsonPropertyName("new_quantity"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Quantity { get; set; }
    }

    public sealed class CoinbaseTradeMessage
    {
        [JsonPropertyName("channel")]
        public string? Channel { get; set; }

        [JsonPropertyName("client_id")]
        public string? ClientId { get; set; }

        [JsonPropertyName("timestamp")]
        public DateTimeOffset Timestamp { get; set; }

        [JsonPropertyName("sequence_num")]
        public int SequenceNum { get; set; }

        [JsonPropertyName("events")]
        public required List<CoinbaseTradeEvent> Events { get; set; }
    }

    public sealed class CoinbaseTradeEvent
    {
        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("trades")]
        public required List<CoinbaseMarketTrade> Trades { get; set; }
    }

    public sealed class CoinbaseMarketTrade
    {
        [JsonPropertyName("trade_id")]
        public required string TradeId { get; set; }

        [JsonPropertyName("product_id")]
        public required string Symbol { get; set; }

        [JsonPropertyName("price"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Price { get; set; }

        [JsonPropertyName("size"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Size { get; set; }

        [JsonPropertyName("side")]
        public required string Side { get; set; }

        [JsonPropertyName("time")]
        public DateTimeOffset Time { get; set; }
    }

    public sealed class CoinbaseCandlestickMessage
    {
        [JsonPropertyName("channel")]
        public string? Channel { get; set; }

        [JsonPropertyName("client_id")]
        public string? ClientId { get; set; }

        [JsonPropertyName("timestamp")]
        public DateTimeOffset Timestamp { get; set; }

        [JsonPropertyName("sequence_num")]
        public int SequenceNum { get; set; }

        [JsonPropertyName("events")]
        public required List<CoinbaseCandlestickEvent> Events { get; set; }
    }

    public sealed class CoinbaseCandlestickEvent
    {
        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("candles")]
        public required List<CoinbaseCandlestick> Candlesticks { get; set; }
    }

    public class CoinbaseCandlestick
    {
        [JsonPropertyName("start")]
        [JsonConverter(typeof(LongStringDateConverter))]
        public DateTimeOffset StartTime { get; set; }

        [JsonPropertyName("high")]
        [JsonConverter(typeof(DecimalStringConverter))]
        public decimal High { get; set; }

        [JsonPropertyName("low")]
        [JsonConverter(typeof(DecimalStringConverter))]
        public decimal Low { get; set; }

        [JsonPropertyName("open")]
        [JsonConverter(typeof(DecimalStringConverter))]
        public decimal Open { get; set; }

        [JsonPropertyName("close")]
        [JsonConverter(typeof(DecimalStringConverter))]
        public decimal Close { get; set; }

        [JsonPropertyName("volume")]
        [JsonConverter(typeof(DecimalStringConverter))]
        public decimal Volume { get; set; }

        [JsonPropertyName("product_id")]
        public required string Symbol { get; set; }
    }

    public class CoinbaseAuthenticator
    {
        private string _name;
        private string _secret;

        private Random random = new Random();
        private string? _authToken;
        private DateTime _tokenExpiry;

        public string AuthToken
        {
            get
            {
                if (_authToken == null || DateTime.UtcNow >= _tokenExpiry)
                {
                    _authToken = GenerateToken(_name, _secret);
                }
                return _authToken;
            }
        }

        public CoinbaseAuthenticator(string name, string secret)
        {
            _name = name;
            _secret = ParseKey(secret);
        }

        private string GenerateToken(string name, string secret)
        {
            var privateKeyBytes = Convert.FromBase64String(secret);
            using var key = ECDsa.Create();
            key.ImportECPrivateKey(privateKeyBytes, out _);

            var payload = new Dictionary<string, object>
            {
                { "sub", name },
                { "iss", "coinbase-cloud" },
                {
                    "nbf",
                    Convert.ToInt64(
                        (
                            DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                        ).TotalSeconds
                    )
                },
                {
                    "exp",
                    Convert.ToInt64(
                        (
                            DateTime.UtcNow.AddMinutes(1)
                            - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                        ).TotalSeconds
                    )
                },
            };

            var extraHeaders = new Dictionary<string, object>
            {
                { "kid", name },
                { "nonce", RandomHex(10) },
                { "typ", "JWT" },
            };

            var encodedToken = Jose.JWT.Encode(payload, key, Jose.JwsAlgorithm.ES256, extraHeaders);
            return encodedToken;
        }

        private string ParseKey(string key)
        {
            List<string> keyLines = new List<string>();
            keyLines.AddRange(key.Split('\n', StringSplitOptions.RemoveEmptyEntries));

            if (keyLines.Count > 2)
            {
                keyLines.RemoveAt(0);
                keyLines.RemoveAt(keyLines.Count - 1);
            }

            return String.Join("", keyLines);
        }

        private string RandomHex(int digits)
        {
            byte[] buffer = new byte[digits / 2];
            random.NextBytes(buffer);
            string result = String.Concat(buffer.Select(x => x.ToString("X2")).ToArray());
            if (digits % 2 == 0)
                return result;
            return result + random.Next(16).ToString("X");
        }
    }
}
