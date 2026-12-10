using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of Company for public use
    /// </summary>
    public sealed class Company
    {
        /// <summary>
        /// Company name
        /// </summary>
        [JsonPropertyName("name")]
        public required string Name { get; set; }

        /// <summary>
        /// Company description
        /// </summary>
        [JsonPropertyName("description")]
        public required string Description { get; set; }

        /// <summary>
        /// Company creation date
        /// </summary>
        [JsonPropertyName("creationDate")]
        public DateTime CreationDate { get; set; }

        /// <summary>
        /// Company website
        /// </summary>
        [JsonPropertyName("website")]
        public string? Website { get; set; }

        /// <summary>
        /// Company status (1 = active, 0 = inactive)
        /// </summary>
        [JsonPropertyName("status")]
        public required int Status { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
