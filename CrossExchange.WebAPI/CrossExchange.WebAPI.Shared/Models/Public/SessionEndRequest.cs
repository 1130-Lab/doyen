using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Request model for ending a user session
    /// </summary>
    public sealed class SessionEndRequest
    {
        /// <summary>
        /// The session ID to end
        /// </summary>
        [JsonPropertyName("sessionId")]
        public required string SessionId { get; set; }
    }
}
