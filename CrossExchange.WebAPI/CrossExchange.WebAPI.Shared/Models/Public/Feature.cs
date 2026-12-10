using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Public model for Feature data
    /// </summary>
    public sealed class Feature
    {
        /// <summary>
        /// The unique identifier for the feature
        /// </summary>
        [JsonPropertyName("id")]
        public int Id { get; set; }

        /// <summary>
        /// Name of the feature
        /// </summary>
        [JsonPropertyName("name")]
        public required string Name { get; set; }

        /// <summary>
        /// Description of the feature
        /// </summary>
        [JsonPropertyName("description")]
        public required string Description { get; set; }

        /// <summary>
        /// The key associated with this feature
        /// </summary>
        [JsonPropertyName("key")]
        public string? Key { get; set; }
    }
}
