using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of Plan for public use
    /// </summary>
    public sealed class Plan
    {
        /// <summary>
        /// Plan name
        /// </summary>
        [JsonPropertyName("name")]
        public required string Name { get; set; }

        /// <summary>
        /// Plan description
        /// </summary>
        [JsonPropertyName("description")]
        public required string Description { get; set; }

        /// <summary>
        /// Plan price
        /// </summary>
        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        /// <summary>
        /// Plan duration in days
        /// </summary>
        [JsonPropertyName("duration")]
        public int Duration { get; set; }

        /// <summary>
        /// Features included in the plan
        /// </summary>
        [JsonPropertyName("features")]
        public required string[] Features { get; set; }

        /// <summary>
        /// Gets the status code representing the current state of the plan.
        /// </summary>
        [JsonPropertyName("status")]
        public int Status { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
