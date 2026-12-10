using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of Membership for public use
    /// </summary>
    public sealed class Membership
    {
        /// <summary>
        /// Plan ID
        /// </summary>
        [JsonPropertyName("plan")]
        public int Plan { get; set; }

        /// <summary>
        /// Start date of the membership
        /// </summary>
        [JsonPropertyName("startDate")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// End date of the membership
        /// </summary>
        [JsonPropertyName("endDate")]
        public DateTime EndDate { get; set; }

        /// <summary>
        /// Membership status (1 = active, 0 = inactive)
        /// </summary>
        [JsonPropertyName("status")]
        public int Status { get; set; }

        /// <summary>
        /// Features included in the membership
        /// </summary>
        [JsonPropertyName("features")]
        public required List<Feature> Features { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
