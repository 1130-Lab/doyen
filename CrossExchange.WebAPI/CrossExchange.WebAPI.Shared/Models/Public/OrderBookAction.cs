using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of OrderBookAction for public use
    /// </summary>
    public sealed class OrderBookAction
    {
        /// <summary>
        /// Timestamp when the order book action occurred
        /// </summary>
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Symbol for the order book (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// Exchange for the order book (e.g., "Binance")
        /// </summary>
        [JsonPropertyName("exchange")]
        public required string Exchange { get; set; }

        /// <summary>
        /// Depth of the order book (number of levels)
        /// </summary>
        [JsonPropertyName("depth")]
        public int Depth { get; set; }

        /// <summary>
        /// Whether the order book is displayed in condensed view
        /// </summary>
        [JsonPropertyName("condensed")]
        public bool Condensed { get; set; }

        /// <summary>
        /// Type of condensing (0 = none, 1 = price, 2 = asset size, 3 = notional)
        /// </summary>
        [JsonPropertyName("condenseType")]
        public int CondenseType { get; set; }

        /// <summary>
        /// Amount for condensing orders
        /// </summary>
        [JsonPropertyName("condenseAmount")]
        public decimal CondenseAmount { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
