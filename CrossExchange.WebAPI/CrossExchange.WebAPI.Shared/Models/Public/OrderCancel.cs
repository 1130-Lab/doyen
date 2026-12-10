using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of OrderCancel for public use
    /// </summary>
    public sealed class OrderCancel
    {
        /// <summary>
        /// Timestamp when the order was cancelled
        /// </summary>
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Symbol for the cancelled order (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// Exchange where the order was cancelled
        /// </summary>
        [JsonPropertyName("exchange")]
        public required string Exchange { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
