using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    public sealed class AuthenticationRequest
    {
        [JsonPropertyName("username")]
        public required string Username { get; set; }

        [JsonPropertyName("authKey")]
        public required string AuthKey { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
