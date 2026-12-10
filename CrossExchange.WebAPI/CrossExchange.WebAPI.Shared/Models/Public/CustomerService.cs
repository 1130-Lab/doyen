using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    public sealed class CustomerService
    {
        [JsonPropertyName("servicename")]
        public required string ServiceName { get; set; }

        [JsonPropertyName("description")]
        public required string Description { get; set; }

        [JsonPropertyName("contactemail")]
        public required string ContactEmail { get; set; }

        [JsonPropertyName("contactphone")]
        public required string ContactPhone { get; set; }

        [JsonPropertyName("starthourutc")]
        public int StartHourUtc { get; set; }

        [JsonPropertyName("endhourutc")]
        public int EndHourUtc { get; set; }

        [JsonPropertyName("daysofweek")]
        public required int[] DaysOfWeek { get; set; }
    }
}
