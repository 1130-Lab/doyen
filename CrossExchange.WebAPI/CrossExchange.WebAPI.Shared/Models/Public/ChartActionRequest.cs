using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Request model for adding a chart action
    /// </summary>
    public sealed class ChartActionRequest
    {
        /// <summary>
        /// The symbol for the chart (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// The exchange where the chart data is from (e.g., "Binance")
        /// </summary>
        [JsonPropertyName("exchange")]
        public required string Exchange { get; set; }

        /// <summary>
        /// The timeframe of the chart (e.g., "1m", "5m", "1h", "1d")
        /// </summary>
        [JsonPropertyName("timeframe")]
        public required string Timeframe { get; set; }
    }
}
