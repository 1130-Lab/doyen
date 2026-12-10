using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CrossExchange.Crypto.Json;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Websockets;
using Org.BouncyCastle.Asn1.Mozilla;
using Serilog;

// https://docs.binance.us/#public-api-requests
namespace CrossExchange.Crypto.Json
{
    #region Private Models

    public class BinanceWebSocketMessage
    {
        [JsonPropertyName("e")]
        public string EventType { get; set; }
    }

    public class BinanceOrderMessage : BinanceWebSocketMessage
    {
        [JsonPropertyName("s")]
        public string Symbol { get; set; }

        [JsonPropertyName("i")]
        public ulong OrderId { get; set; }

        [JsonPropertyName("c")]
        public string ClientOrderId { get; set; }

        [JsonPropertyName("S")]
        public string Side { get; set; }

        [JsonPropertyName("o")]
        public string OrderType { get; set; }

        [JsonPropertyName("p"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Price { get; set; }

        [JsonPropertyName("q"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Size { get; set; }

        [JsonPropertyName("z"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal SizeFilled { get; set; }

        [JsonPropertyName("X")]
        public string OrderStatus { get; set; }

        [JsonPropertyName("x")]
        public string ExecutionType { get; set; }

        [JsonPropertyName("r")]
        public string RejectReason { get; set; }

        [JsonPropertyName("L"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal LastTradePrice { get; set; }
    }

    public class BinanceAccountBalanceMessage : BinanceWebSocketMessage
    {
        [JsonPropertyName("B")]
        public List<BinanceBalanceMessage> Balances { get; set; }

        [JsonPropertyName("E")]
        public long UnixTimestamp { get; set; }

        [JsonIgnore]
        public DateTime Timestamp => DateTime.FromFileTimeUtc(UnixTimestamp);
    }

    public class BinanceBalanceMessage
    {
        [JsonPropertyName("a")]
        public string Asset { get; set; }

        [JsonPropertyName("f"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Free { get; set; }

        [JsonPropertyName("l"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Locked { get; set; }
    }

    #endregion

    public class BinanceTradeMessage
    {
        [JsonPropertyName("e")]
        public string EventType { get; set; }

        [JsonPropertyName("E")]
        public long EventTime { get; set; }

        [JsonPropertyName("s")]
        public string Symbol { get; set; }

        [JsonPropertyName("t")]
        public long TradeId { get; set; }

        [JsonPropertyName("p"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Price { get; set; }

        [JsonPropertyName("q"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal Quantity { get; set; }

        [JsonPropertyName("m")]
        public bool IsBuyerMaker { get; set; }

        [JsonPropertyName("M")]
        public bool IsBestPriceMatch { get; set; }
    }

    public class BinanceOrderBookSnapshot
    {
        [JsonPropertyName("lastUpdateId")]
        public long LastUpdateId { get; set; }

        [JsonPropertyName("bids")]
        public List<BinanceOrderBookLevel>? Bids { get; set; }

        [JsonPropertyName("asks")]
        public List<BinanceOrderBookLevel>? Asks { get; set; }
    }

    [JsonConverter(typeof(BinanceOrderBookLevelConverter))]
    public class BinanceOrderBookLevel
    {
        public decimal Price { get; set; }
        public decimal Quantity { get; set; }
    }

    public class BinanceOrderBookUpdate
    {
        [JsonPropertyName("U")]
        public long FirstUpdateId { get; set; }

        [JsonPropertyName("u")]
        public long LastUpdateId { get; set; }

        [JsonPropertyName("b")]
        public List<BinanceOrderBookLevel>? Bids { get; set; }

        [JsonPropertyName("a")]
        public List<BinanceOrderBookLevel>? Asks { get; set; }
    }

    public class BinanceKlineMessage : BinanceWebSocketMessage
    {
        [JsonPropertyName("s")]
        public string Symbol { get; set; }

        [JsonPropertyName("k")]
        public BinanceKlineData Kline { get; set; }
    }

    public class BinanceKlineData
    {
        [JsonPropertyName("t")]
        public long StartTime { get; set; }

        [JsonPropertyName("T")]
        public long EndTime { get; set; }

        [JsonPropertyName("s")]
        public string Symbol { get; set; }

        [JsonPropertyName("i")]
        public string Interval { get; set; }

        [JsonPropertyName("f")]
        public long FirstTradeId { get; set; }

        [JsonPropertyName("L")]
        public long LastTradeId { get; set; }

        [JsonPropertyName("o"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal OpenPrice { get; set; }

        [JsonPropertyName("c"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal ClosePrice { get; set; }

        [JsonPropertyName("h"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal HighPrice { get; set; }

        [JsonPropertyName("l"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal LowPrice { get; set; }

        [JsonPropertyName("v"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal BaseAssetVolume { get; set; }

        [JsonPropertyName("n")]
        public long NumberOfTrades { get; set; }

        [JsonPropertyName("x")]
        public bool IsFinal { get; set; }

        [JsonPropertyName("q"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal QuoteAssetVolume { get; set; }

        [JsonPropertyName("V"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal TakerBuyBaseAssetVolume { get; set; }

        [JsonPropertyName("Q"), JsonConverter(typeof(DecimalStringConverter))]
        public decimal TakerBuyQuoteAssetVolume { get; set; }
    }

    public class BinanceOrderBookLevelConverter : JsonConverter<BinanceOrderBookLevel>
    {
        public override BinanceOrderBookLevel? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType != JsonTokenType.StartArray)
                throw new JsonException("Expected start of array");

            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON while reading first element");

            decimal price = ReadDecimalFromToken(ref reader);

            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON while reading second element");

            decimal quantity = ReadDecimalFromToken(ref reader);

            if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray)
                throw new JsonException("Expected end of array");

            return new BinanceOrderBookLevel { Price = price, Quantity = quantity };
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
            BinanceOrderBookLevel value,
            JsonSerializerOptions options
        )
        {
            writer.WriteStartArray();
            writer.WriteStringValue(value.Price.ToString(CultureInfo.InvariantCulture));
            writer.WriteStringValue(value.Quantity.ToString(CultureInfo.InvariantCulture));
            writer.WriteEndArray();
        }
    }
}
