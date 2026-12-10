using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Serilog;

// https://docs.kraken.com/api/docs/websocket-v2/book
namespace CrossExchange.Crypto.Json.Kraken
{
    #region Private Models

    public class KrakenWalletMessage
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("balance")]
        public decimal Balance { get; set; }
    }

    public class KrakenBalanceMessage
    {
        [JsonPropertyName("asset")]
        public string? Asset { get; set; }

        [JsonPropertyName("asset_class")]
        public string? Assetclass { get; set; }

        [JsonPropertyName("balance")]
        public decimal Balance { get; set; }

        [JsonPropertyName("wallets")]
        public List<KrakenWalletMessage>? Wallets { get; set; }
    }

    public class KrakenExecutionMessage
    {
        [JsonPropertyName("order_id")]
        public string? OrderId { get; set; }

        [JsonPropertyName("order_userref")]
        public int OrderUserRef { get; set; }

        [JsonPropertyName("exec_id")]
        public string? ExecutionId { get; set; }

        [JsonPropertyName("exec_type")]
        public string? ExecutionType { get; set; }

        [JsonPropertyName("trade_id")]
        public ulong TradeId { get; set; }

        [JsonPropertyName("symbol")]
        public string? Symbol { get; set; }

        [JsonPropertyName("side")]
        public string? Side { get; set; }

        [JsonPropertyName("last_qty")]
        public decimal LastQuantity { get; set; }

        [JsonPropertyName("last_price")]
        public decimal LastPrice { get; set; }

        [JsonPropertyName("liquidity_ind")]
        public string? LiquidityIndicator { get; set; }

        [JsonPropertyName("cost")]
        public decimal Cost { get; set; }

        [JsonPropertyName("order_type")]
        public string? OrderType { get; set; }

        [JsonPropertyName("timestamp")]
        public string? Timestamp { get; set; }

        [JsonPropertyName("order_status")]
        public string? OrderStatus { get; set; }

        [JsonPropertyName("time_in_force")]
        public string? TimeInForce { get; set; }

        [JsonPropertyName("limit_price_type")]
        public string? LimitPriceType { get; set; }

        [JsonPropertyName("limit_price")]
        public decimal LimitPrice { get; set; }

        [JsonPropertyName("stop_price")]
        public decimal StopPrice { get; set; }

        [JsonPropertyName("order_qty")]
        public decimal OrderQuantity { get; set; }

        [JsonPropertyName("cum_qty")]
        public decimal CumulativeQuantity { get; set; }

        [JsonPropertyName("cum_cost")]
        public decimal CumulativeCost { get; set; }

        [JsonPropertyName("avg_price")]
        public decimal AveragePrice { get; set; }

        [JsonPropertyName("fee_usd_equiv")]
        public decimal FeeUsdEquivalent { get; set; }

        [JsonPropertyName("fees")]
        public List<KrakenFeeMessage>? Fees { get; set; }
    }

    public class KrakenFeeMessage
    {
        [JsonPropertyName("asset")]
        public string Asset { get; set; }

        [JsonPropertyName("qty")]
        public decimal Quantity { get; set; }
    }

    public class KrakenOpenOrderMessage
    {
        [JsonPropertyName("avg_price")]
        public string AvgPrice { get; set; }

        [JsonPropertyName("cost")]
        public string Cost { get; set; }

        [JsonPropertyName("descr")]
        public KrakenOrderDescription Description { get; set; }

        [JsonPropertyName("expiretm")]
        public string ExpireTime { get; set; }

        [JsonPropertyName("fee")]
        public string Fee { get; set; }

        [JsonPropertyName("status")]
        public string StatusRaw { get; set; }

        [JsonPropertyName("vol")]
        public string Volume { get; set; }

        [JsonPropertyName("vol_exec")]
        public string VolumeExecuted { get; set; }
    }

    public class KrakenOrderDescription
    {
        [JsonPropertyName("order")]
        public string OrderRaw { get; set; }

        [JsonPropertyName("ordertype")]
        public string OrderType { get; set; }

        [JsonPropertyName("pair")]
        public string Pair { get; set; }

        [JsonPropertyName("price")]
        public string Price { get; set; }

        [JsonPropertyName("type")]
        public string Side { get; set; }
    }

    // Model for Own Trades
    public class KrakenOwnTradeMessage
    {
        [JsonPropertyName("pair")]
        public string Pair { get; set; }

        [JsonPropertyName("price")]
        public string Price { get; set; }

        [JsonPropertyName("vol")]
        public string Volume { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }
    }

    #endregion

    public sealed class KrakenOrderBookMessage
    {
        [JsonPropertyName("channel")]
        public required string Channel { get; set; }

        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("data")]
        public required List<KrakenOrderBook> Data { get; set; }
    }

    public sealed class KrakenOrderBook
    {
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        [JsonPropertyName("bids")]
        public List<KrakenOrderBookLevel>? Bids { get; set; }

        [JsonPropertyName("asks")]
        public List<KrakenOrderBookLevel>? Asks { get; set; }
    }

    public sealed class KrakenOrderBookLevel
    {
        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("qty")]
        public decimal Quantity { get; set; }
    }

    public sealed class KrakenTradeMessage
    {
        [JsonPropertyName("channel")]
        public required string Channel { get; set; }

        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("data")]
        public required List<KrakenTrade> Data { get; set; }
    }

    public sealed class KrakenTrade
    {
        [JsonPropertyName("symbol")]
        public string? Symbol { get; set; }

        [JsonPropertyName("side")]
        public string? Side { get; set; }

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("qty")]
        public decimal Quantity { get; set; }

        [JsonPropertyName("ord_type")]
        public string? OrderType { get; set; }

        [JsonPropertyName("trade_id")]
        public ulong TradeId { get; set; }

        [JsonPropertyName("timestamp")]
        [JsonConverter(typeof(KrakenTimestampConverter))]
        public DateTimeOffset Timestamp { get; set; }
    }

    public sealed class KrakenCandlestickMessage
    {
        [JsonPropertyName("channel")]
        public required string Channel { get; set; }

        [JsonPropertyName("type")]
        public required string Type { get; set; }

        [JsonPropertyName("data")]
        public List<KrakenCandlestick> Data { get; set; }
    }

    public sealed class KrakenCandlestick
    {
        [JsonPropertyName("symbol")]
        public string? Symbol { get; set; }

        [JsonPropertyName("interval")]
        public int Interval { get; set; }

        [JsonPropertyName("interval_begin")]
        public DateTimeOffset IntervalBegin { get; set; }

        [JsonPropertyName("time")]
        public string? Time { get; set; }

        [JsonPropertyName("open")]
        public decimal Open { get; set; }

        [JsonPropertyName("high")]
        public decimal High { get; set; }

        [JsonPropertyName("low")]
        public decimal Low { get; set; }

        [JsonPropertyName("close")]
        public decimal Close { get; set; }

        [JsonPropertyName("trades")]
        public int TradeCount { get; set; }

        [JsonPropertyName("volume")]
        public decimal Volume { get; set; }

        [JsonPropertyName("vwap")]
        public decimal Vwap { get; set; }
    }

    public class KrakenTimestampConverter : JsonConverter<DateTimeOffset>
    {
        public override DateTimeOffset Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                var s = reader.GetString();
                if (string.IsNullOrWhiteSpace(s))
                    return DateTimeOffset.MinValue;

                // Try ISO / offset parse first
                if (
                    DateTimeOffset.TryParse(
                        s,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                        out var dto
                    )
                )
                {
                    return dto;
                }

                // Try numeric inside string
                if (
                    long.TryParse(
                        s,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var longValue
                    )
                )
                {
                    return ParseEpoch(longValue);
                }

                throw new JsonException($"Unable to parse Kraken timestamp string: '{s}'");
            }
            else if (reader.TokenType == JsonTokenType.Number)
            {
                if (reader.TryGetInt64(out long longVal))
                {
                    return ParseEpoch(longVal);
                }

                // as fallback parse double
                var dbl = reader.GetDouble();
                return ParseEpochFromDouble(dbl);
            }
            else if (reader.TokenType == JsonTokenType.Null)
            {
                return DateTimeOffset.MinValue;
            }

            throw new JsonException(
                $"Unexpected token parsing Kraken timestamp: {reader.TokenType}"
            );
        }

        public override void Write(
            Utf8JsonWriter writer,
            DateTimeOffset value,
            JsonSerializerOptions options
        )
        {
            // emit ISO 8601 UTC string
            writer.WriteStringValue(
                value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)
            );
        }

        private static DateTimeOffset ParseEpoch(long value)
        {
            // Heuristic: values larger than ~10^11 are milliseconds (e.g. 13 digits)
            if (Math.Abs(value) > 99999999999L)
            {
                return DateTimeOffset.FromUnixTimeMilliseconds(value);
            }
            else
            {
                return DateTimeOffset.FromUnixTimeSeconds(value);
            }
        }

        private static DateTimeOffset ParseEpochFromDouble(double d)
        {
            // treat as seconds with fractional part
            long seconds = (long)Math.Truncate(d);
            double frac = d - seconds;
            return DateTimeOffset.FromUnixTimeSeconds(seconds).AddMilliseconds(frac * 1000.0);
        }
    }
}
