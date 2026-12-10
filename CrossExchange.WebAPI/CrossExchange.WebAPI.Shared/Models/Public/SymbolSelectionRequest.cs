using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Request model for adding a symbol selection
    /// </summary>
    public sealed class SymbolSelectionRequest
    {
        /// <summary>
        /// The symbol being selected (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }
    }
}
