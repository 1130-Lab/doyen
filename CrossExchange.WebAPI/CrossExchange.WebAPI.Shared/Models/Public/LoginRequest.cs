using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Data transfer object for authentication requests
    /// </summary>
    public sealed class LoginRequest
    {
        /// <summary>
        /// Username for authentication
        /// </summary>
        [JsonPropertyName("username")]
        public required string Username { get; set; }

        /// <summary>
        /// Password for authentication
        /// </summary>
        [JsonPropertyName("password")]
        public required string Password { get; set; }

        /// <summary>
        /// The origin of the login (website, doyen)
        /// </summary>
        public required string Origin { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
