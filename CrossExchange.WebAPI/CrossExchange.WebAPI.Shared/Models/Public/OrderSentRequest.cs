using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Request model for adding an order sent
    /// </summary>
    public sealed class OrderSentRequest
    {
        /// <summary>
        /// The symbol for the order (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// The exchange where the order is sent (e.g., "Binance")
        /// </summary>
        [JsonPropertyName("exchange")]
        public required string Exchange { get; set; }

        /// <summary>
        /// The side of the order (0 for buy, 1 for sell)
        /// </summary>
        [JsonPropertyName("side")]
        public int Side { get; set; }

        /// <summary>
        /// The price of the order
        /// </summary>
        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        /// <summary>
        /// The quantity of the order
        /// </summary>
        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }
    }
}
