using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of OrderSent for public use
    /// </summary>
    public sealed class OrderSent
    {
        /// <summary>
        /// Timestamp when the order was sent
        /// </summary>
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Symbol for the order (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// Side of the order (0 = buy, 1 = sell)
        /// </summary>
        [JsonPropertyName("side")]
        public int Side { get; set; }

        /// <summary>
        /// Price of the order
        /// </summary>
        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        /// <summary>
        /// Quantity of the order
        /// </summary>
        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        /// <summary>
        /// Exchange where the order was sent
        /// </summary>
        [JsonPropertyName("exchange")]
        public required string Exchange { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
