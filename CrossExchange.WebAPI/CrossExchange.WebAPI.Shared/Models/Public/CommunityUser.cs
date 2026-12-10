using System.Text.Json.Serialization;
using CrossExchange.WebAPI.Shared.Models.Enum;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// CommunityUser represents a combination of a CommercialUser and Profile.
    /// This is a view model that doesn't directly map to a database table.
    /// </summary>
    public sealed class CommunityUser
    {
        // Base user information from CommercialUser
        [JsonPropertyName("username")]
        public required string Username { get; set; }

        [JsonPropertyName("email")]
        public required string Email { get; set; }

        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("accountstatus")]
        public AccountStatusType AccountStatus { get; set; }

        // Community-specific information
        [JsonPropertyName("membership")]
        public required string Membership { get; set; }

        [JsonPropertyName("status")]
        public UserStatusType Status { get; set; }

        [JsonPropertyName("lastupdate")]
        public DateTime LastUpdate { get; set; }

        // Profile information
        [JsonPropertyName("bio")]
        public string? Bio { get; set; }

        [JsonPropertyName("avatar")]
        public string? Avatar { get; set; }

        [JsonPropertyName("website")]
        public string? Website { get; set; }
    }
}
