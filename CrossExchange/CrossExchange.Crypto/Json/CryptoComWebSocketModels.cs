using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

// https://exchange-docs.crypto.com/exchange/v1/rest-ws/index.html#websocket-subscriptions
namespace CrossExchange.Crypto.Json
{
    public sealed class CryptoComTradeMessage
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("method")]
        public required string Method { get; set; }

        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("result")]
        public required CryptoComTradeResult Result { get; set; }
    }

    public sealed class CryptoComTradeResult
    {
        [JsonPropertyName("instrument_name")]
        public required string Symbol { get; set; }

        [JsonPropertyName("subscription")]
        public required string Subscription { get; set; }

        [JsonPropertyName("channel")]
        public required string Channel { get; set; }

        [JsonPropertyName("data")]
        public required List<CryptoComTradeData> Data { get; set; }
    }

    public sealed class CryptoComTradeData
    {
        [JsonPropertyName("d")]
        public required string TradeId { get; set; }

        [JsonPropertyName("t")]
        public long Timestamp { get; set; }

        [JsonPropertyName("p"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Price { get; set; }

        [JsonPropertyName("q"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Quantity { get; set; }

        [JsonPropertyName("s")]
        public required string Side { get; set; }

        [JsonPropertyName("i")]
        public required string Instrument { get; set; }
    }

    public sealed class CryptoComOrderBookSnapshotMessage
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("method")]
        public required string Method { get; set; }

        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("result")]
        public required CryptoComOrderBookSnapshotResult Result { get; set; }
    }

    public sealed class CryptoComOrderBookSnapshotResult
    {
        [JsonPropertyName("instrument_name")]
        public required string Symbol { get; set; }

        [JsonPropertyName("subscription")]
        public required string Subscription { get; set; }

        [JsonPropertyName("channel")]
        public required string Channel { get; set; }

        [JsonPropertyName("depth")]
        public int Depth { get; set; }

        [JsonPropertyName("data")]
        public required List<CryptoComOrderBookSnapshotData> Data { get; set; }
    }

    public sealed class CryptoComOrderBookSnapshotData
    {
        [JsonPropertyName("bids")]
        public required List<CryptoComOrderBookLevel> Bids { get; set; }

        [JsonPropertyName("asks")]
        public required List<CryptoComOrderBookLevel> Asks { get; set; }

        [JsonPropertyName("t")]
        public long Timestamp { get; set; }
    }

    public sealed class CryptoComOrderBookUpdateMessage
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("method")]
        public required string Method { get; set; }

        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("result")]
        public required CryptoComOrderBookUpdateResult Result { get; set; }
    }

    public sealed class CryptoComOrderBookUpdateResult
    {
        [JsonPropertyName("instrument_name")]
        public required string Symbol { get; set; }

        [JsonPropertyName("subscription")]
        public required string Subscription { get; set; }

        [JsonPropertyName("channel")]
        public required string Channel { get; set; }

        [JsonPropertyName("depth")]
        public int Depth { get; set; }

        [JsonPropertyName("data")]
        public required List<CryptoComOrderBookUpdateData> Data { get; set; }
    }

    public sealed class CryptoComOrderBookUpdateData
    {
        [JsonPropertyName("update")]
        public required CryptoComOrderBook Update { get; set; }

        [JsonPropertyName("t")]
        public long Timestamp { get; set; }
    }

    public sealed class CryptoComOrderBook
    {
        [JsonPropertyName("bids")]
        public List<CryptoComOrderBookLevel>? Bids { get; set; }

        [JsonPropertyName("asks")]
        public List<CryptoComOrderBookLevel>? Asks { get; set; }
    }

    [JsonConverter(typeof(CryptoComOrderBookLevelConverter))]
    public sealed class CryptoComOrderBookLevel
    {
        public decimal Price { get; set; }
        public decimal Quantity { get; set; }
        public long? NumberOfOrders { get; set; } // optional third element if present
    }

    public sealed class CryptoComResponse
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("method")]
        public required string Method { get; set; }

        [JsonPropertyName("code")]
        public int Code { get; set; }
    }

    public sealed class CryptoComCandlestickMessage
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("method")]
        public required string Method { get; set; }

        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("result")]
        public required CryptoComCandlestickResult Result { get; set; }
    }

    public sealed class CryptoComCandlestickResult
    {
        [JsonPropertyName("instrument_name")]
        public required string Symbol { get; set; }

        [JsonPropertyName("subscription")]
        public required string Subscription { get; set; }

        [JsonPropertyName("channel")]
        public required string Channel { get; set; }

        [JsonPropertyName("interval")]
        public required string Interval { get; set; }

        [JsonPropertyName("data")]
        public required List<CryptoComCandlestickData> Data { get; set; }
    }

    public sealed class CryptoComCandlestickData
    {
        [JsonPropertyName("t")]
        public long Timestamp { get; set; }

        [JsonPropertyName("o"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Open { get; set; }

        [JsonPropertyName("h"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal High { get; set; }

        [JsonPropertyName("l"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Low { get; set; }

        [JsonPropertyName("c"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Close { get; set; }

        [JsonPropertyName("v"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Volume { get; set; }
    }

    /// <summary>
    /// Converter for CryptoCom order book levels which come as arrays: [price, quantity] or [price, quantity, numOrders]
    /// Example: ["9160.20", "0.1921229751"] or ["9160.20", "0.1921229751", 5]
    /// </summary>
    public class CryptoComOrderBookLevelConverter : JsonConverter<CryptoComOrderBookLevel>
    {
        public override CryptoComOrderBookLevel? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException("Expected start of array for CryptoCom order book level");

            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON while reading first element");

            decimal price = ReadDecimalFromToken(ref reader);

            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON while reading second element");

            decimal quantity = ReadDecimalFromToken(ref reader);

            long? numOrders = null;
            // Check if there's a third element (number of orders)
            if (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                numOrders = reader.TokenType switch
                {
                    JsonTokenType.Number => reader.GetInt64(),
                    JsonTokenType.String => long.Parse(
                        reader.GetString()!,
                        CultureInfo.InvariantCulture
                    ),
                    _ => throw new JsonException(
                        $"Unexpected token for numOrders: {reader.TokenType}"
                    ),
                };

                // advance to EndArray
                if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray)
                    throw new JsonException("Expected end of array");
            }

            return new CryptoComOrderBookLevel
            {
                Price = price,
                Quantity = quantity,
                NumberOfOrders = numOrders,
            };
        }

        private static decimal ReadDecimalFromToken(ref Utf8JsonReader reader)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                string? s = reader.GetString();
                if (s is null)
                    throw new JsonException("Null numeric string");
                return decimal.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
            }
            else if (reader.TokenType == JsonTokenType.Number)
            {
                return reader.GetDecimal();
            }
            else
            {
                throw new JsonException(
                    $"Unexpected token when parsing decimal: {reader.TokenType}"
                );
            }
        }

        public override void Write(
            Utf8JsonWriter writer,
            CryptoComOrderBookLevel value,
            JsonSerializerOptions options
        )
        {
            writer.WriteStartArray();
            writer.WriteStringValue(value.Price.ToString(CultureInfo.InvariantCulture));
            writer.WriteStringValue(value.Quantity.ToString(CultureInfo.InvariantCulture));
            if (value.NumberOfOrders.HasValue)
            {
                writer.WriteNumberValue(value.NumberOfOrders.Value);
            }
            writer.WriteEndArray();
        }
    }
}
