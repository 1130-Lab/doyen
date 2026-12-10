using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Request model for adding an order book action
    /// </summary>
    public sealed class OrderBookActionRequest
    {
        /// <summary>
        /// The symbol for the order book (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// The exchange where the order book data is from (e.g., "Binance")
        /// </summary>
        [JsonPropertyName("exchange")]
        public required string Exchange { get; set; }

        /// <summary>
        /// The depth of the order book (number of levels to display)
        /// </summary>
        [JsonPropertyName("depth")]
        public int Depth { get; set; }

        /// <summary>
        /// Whether the order book is in condensed view
        /// </summary>
        [JsonPropertyName("condensed")]
        public bool Condensed { get; set; }

        /// <summary>
        /// The type of condensing (0 = none, 1 = price, 2 = asset size, 3 = notional)
        /// </summary>
        [JsonPropertyName("condenseType")]
        public int CondenseType { get; set; }

        /// <summary>
        /// The amount for condensing orders
        /// </summary>
        [JsonPropertyName("condenseAmount")]
        public decimal CondenseAmount { get; set; }
    }
}
