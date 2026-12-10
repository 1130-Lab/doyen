using System.Text.Json;
using System.Text.Json.Serialization;
using CrossExchange.WebAPI.Shared.Models.Enum;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of Profile for public use
    /// </summary>
    public class Profile
    {
        /// <summary>
        /// Username of the user
        /// </summary>
        [JsonPropertyName("username")]
        public required string Username { get; set; }

        /// <summary>
        /// Status of their account: Pending Verification, Active, Administrator, etc.
        /// </summary>
        [JsonPropertyName("accountstatus")]
        public AccountStatusType AccountStatus { get; set; }

        /// <summary>
        /// Membership name of the user, e.g. "Free", "Algo", "Premium", etc.
        /// </summary>
        [JsonPropertyName("membership")]
        public required string Membership { get; set; }

        /// <summary>
        /// User bio/about information
        /// </summary>
        [JsonPropertyName("bio")]
        public string? Bio { get; set; }

        /// <summary>
        /// User avatar URL
        /// </summary>
        [JsonPropertyName("avatar")]
        public string? Avatar { get; set; }

        /// <summary>
        /// User website URL
        /// </summary>
        [JsonPropertyName("website")]
        public string? Website { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
