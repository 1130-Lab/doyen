using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Response model returned after successful authentication
    /// </summary>
    public sealed class LoginResponse
    {
        /// <summary>
        /// JWT authentication token
        /// </summary>
        [JsonPropertyName("token")]
        public string? Token { get; set; }

        /// <summary>
        /// JWT authentication token
        /// </summary>
        [JsonPropertyName("username")]
        public string? Username { get; set; }

        /// <summary>
        /// JWT authentication token
        /// </summary>
        [JsonPropertyName("email")]
        public string? Email { get; set; }

        /// <summary>
        /// User's avatar image URL
        /// </summary>
        [JsonPropertyName("avatar")]
        public string? Avatar { get; set; }

        /// <summary>
        /// Status message about the authentication request
        /// </summary>
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        /// <summary>
        /// The name of the user's active plan
        /// </summary>
        [JsonPropertyName("planName")]
        public string? PlanName { get; set; }

        /// <summary>
        /// Membership details for the user
        /// </summary>
        [JsonPropertyName("membership")]
        public Membership? Membership { get; set; }
    }
}
