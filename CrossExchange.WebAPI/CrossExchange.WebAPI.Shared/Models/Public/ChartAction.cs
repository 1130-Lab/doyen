using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of ChartAction for public use
    /// </summary>
    public sealed class ChartAction
    {
        /// <summary>
        /// Timestamp when the chart action occurred
        /// </summary>
        [JsonPropertyName("timestamp")]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Symbol for the chart (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// Exchange for the chart (e.g., "Binance")
        /// </summary>
        [JsonPropertyName("exchange")]
        public required string Exchange { get; set; }

        /// <summary>
        /// Timeframe for the chart (e.g., "1m", "5m", "1h", "1d")
        /// </summary>
        [JsonPropertyName("timeframe")]
        public required string Timeframe { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
