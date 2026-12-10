using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CrossExchange.Models.Enums;

// https://docs.gemini.com/websocket/market-data/v2/about
namespace CrossExchange.Crypto.Json
{
    public sealed class GeminiL2Message
    {
        [JsonPropertyName("type")]
        public required string Type { get; set; } // "l2_updates" or "snapshot"

        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        [JsonPropertyName("changes")]
        public List<GeminiOrderBookLevel>? Changes { get; set; } // [ [ side, price, quantity ], ... ]

        [JsonPropertyName("trades")]
        public List<GeminiTradeMessage>? Trades { get; set; }

        [JsonPropertyName("events")]
        public List<GeminiTradeMessage>? Events { get; set; }
    }

    [JsonConverter(typeof(GeminiOrderBookLevelConverter))]
    public sealed class GeminiOrderBookLevel
    {
        public bool IsBid { get; set; }
        public decimal Price { get; set; }
        public decimal Quantity { get; set; }
    }

    public sealed class GeminiTradeMessage
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("symbol")]
        public string? Symbol { get; set; }

        [JsonPropertyName("event_id")]
        public long EventId { get; set; }

        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; }

        [JsonPropertyName("price"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Price { get; set; }

        [JsonPropertyName("quantity"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Quantity { get; set; }

        [JsonPropertyName("side")]
        public string? Side { get; set; }

        [JsonPropertyName("tid")]
        public long Tid { get; set; }
    }

    public sealed class GeminiMarkPriceMessage
    {
        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        [JsonPropertyName("changes")]
        public List<GeminiMarkPrice> Changes { get; set; }
    }

    public sealed class GeminiMarkPrice
    {
        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; }

        [JsonPropertyName("mark_price"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal MarkPrice { get; set; }

        [JsonPropertyName("spot_index")]
        public decimal SpotIndex { get; set; }
    }

    public sealed class GeminiCandlestickMessage
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; } // "candles"

        [JsonPropertyName("symbol")]
        public string? Symbol { get; set; }

        [JsonPropertyName("changes")]
        public required List<GeminiCandlestick> Candles { get; set; }
    }

    [JsonConverter(typeof(GeminiCandlestickConverter))]
    public sealed class GeminiCandlestick
    {
        public long Timestamp { get; set; }
        public decimal Open { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Close { get; set; }
        public decimal Volume { get; set; }
    }

    public class GeminiEventMessage
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; } // e.g. "accepted", "booked", "fill", "cancelled", etc.
    }

    // Authenticated: Order event message
    public sealed class GeminiOrderEventMessage : GeminiEventMessage
    {
        [JsonPropertyName("order_id")]
        public string? OrderId { get; set; }

        [JsonPropertyName("client_order_id")]
        public string? ClientOrderId { get; set; }

        [JsonPropertyName("symbol")]
        public string? Symbol { get; set; }

        [JsonPropertyName("api_session")]
        public string? ApiSession { get; set; }

        [JsonPropertyName("reason")]
        public string? Reason { get; set; }

        [JsonPropertyName("side")]
        public string? Side { get; set; } // "buy" or "sell"

        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; }

        [JsonPropertyName("price"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Price { get; set; }

        [JsonPropertyName("original_amount"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal OriginalAmount { get; set; }

        [JsonPropertyName("remaining_amount"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal RemainingAmount { get; set; }

        [JsonPropertyName("executed_amount"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal ExecutedAmount { get; set; }

        [JsonPropertyName("fill")]
        public GeminiOrderFill? Fill { get; set; }
    }

    // Fill details for order event
    public sealed class GeminiOrderFill
    {
        [JsonPropertyName("trade_id")]
        public string? TradeId { get; set; }

        [JsonPropertyName("liquidity")]
        public string? Liquidity { get; set; } // "maker" or "taker"

        [JsonPropertyName("price"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Price { get; set; }

        [JsonPropertyName("amount"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Amount { get; set; }

        [JsonPropertyName("fee_amount"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal FeeAmount { get; set; }

        [JsonPropertyName("fee_currency")]
        public string? FeeCurrency { get; set; }
    }

    // Authenticated: Account update message (example, adjust as needed)
    public sealed class GeminiAccountUpdateMessage : GeminiEventMessage
    {
        [JsonPropertyName("account")]
        public string? Account { get; set; }

        [JsonPropertyName("balances")]
        public List<GeminiBalance>? Balances { get; set; }
    }

    public sealed class GeminiBalance
    {
        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        [JsonPropertyName("amount"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Amount { get; set; }

        [JsonPropertyName("available"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Available { get; set; }
    }

    public class GeminiOrderBookLevelConverter : JsonConverter<GeminiOrderBookLevel>
    {
        public override GeminiOrderBookLevel? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException("Expected start of array");

            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON while reading array elements");

            bool isBid = reader.GetString() == "buy";

            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON while reading first element");

            decimal price = ReadDecimalFromToken(ref reader);

            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON while reading second element");

            decimal quantity = ReadDecimalFromToken(ref reader);

            if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray)
                throw new JsonException("Expected end of array");

            return new GeminiOrderBookLevel
            {
                IsBid = isBid,
                Price = price,
                Quantity = quantity,
            };
        }

        private static decimal ReadDecimalFromToken(ref Utf8JsonReader reader)
        {
            string? s = reader.GetString();
            if (s is null)
                throw new JsonException("Null numeric string");
            return decimal.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        public override void Write(
            Utf8JsonWriter writer,
            GeminiOrderBookLevel value,
            JsonSerializerOptions options
        )
        {
            writer.WriteStartArray();
            writer.WriteBooleanValue(value.IsBid);
            writer.WriteStringValue(value.Price.ToString(CultureInfo.InvariantCulture));
            writer.WriteStringValue(value.Quantity.ToString(CultureInfo.InvariantCulture));
            writer.WriteEndArray();
        }
    }

    public class GeminiCandlestickConverter : JsonConverter<GeminiCandlestick>
    {
        public override GeminiCandlestick? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException("Expected start of array");

            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON while reading array elements");

            long timestamp = reader.GetInt64();
            reader.Read();
            decimal open = reader.GetDecimal();
            reader.Read();
            decimal high = reader.GetDecimal();
            reader.Read();
            decimal low = reader.GetDecimal();
            reader.Read();
            decimal close = reader.GetDecimal();
            reader.Read();
            decimal volume = reader.GetDecimal();
            reader.Read();

            if (reader.TokenType != JsonTokenType.EndArray)
                throw new JsonException("Expected end of array");

            return new GeminiCandlestick
            {
                Timestamp = timestamp,
                Open = open,
                High = high,
                Low = low,
                Close = close,
                Volume = volume,
            };
        }

        public override void Write(
            Utf8JsonWriter writer,
            GeminiCandlestick value,
            JsonSerializerOptions options
        )
        {
            writer.WriteStartArray();
            writer.WriteNumberValue(value.Timestamp);
            writer.WriteNumberValue(value.Open);
            writer.WriteNumberValue(value.High);
            writer.WriteNumberValue(value.Low);
            writer.WriteNumberValue(value.Close);
            writer.WriteNumberValue(value.Volume);
            writer.WriteEndArray();
        }
    }
}
