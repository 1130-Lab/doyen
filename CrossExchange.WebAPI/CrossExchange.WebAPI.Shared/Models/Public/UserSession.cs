using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of UserSession for public use
    /// </summary>
    public sealed class UserSession
    {
        /// <summary>
        /// Session identifier
        /// </summary>
        [JsonPropertyName("sessionId")]
        public required string SessionId { get; set; }

        /// <summary>
        /// Start time of the session
        /// </summary>
        [JsonPropertyName("startTime")]
        public DateTime? StartTime { get; set; }

        /// <summary>
        /// End time of the session
        /// </summary>
        [JsonPropertyName("endTime")]
        public DateTime? EndTime { get; set; }

        /// <summary>
        /// Duration of the session in minutes
        /// </summary>
        [JsonPropertyName("durationMinutes")]
        public double DurationMinutes =>
            EndTime.HasValue && StartTime.HasValue
                ? (EndTime.Value - StartTime.Value).TotalMinutes
                : 0;

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
