using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Request model for adding an order cancel
    /// </summary>
    public sealed class OrderCancelRequest
    {
        /// <summary>
        /// The symbol for the cancelled order (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// The exchange where the order is cancelled (e.g., "Binance")
        /// </summary>
        [JsonPropertyName("exchange")]
        public required string Exchange { get; set; }
    }
}
