using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    public sealed class AddModulesRequest
    {
        [JsonPropertyName("version")]
        public required string Version { get; set; }

        [JsonPropertyName("operatingsystem")]
        public required string OperatingSystem { get; set; }

        [JsonPropertyName("architecture")]
        public required string Architecture { get; set; }

        [JsonPropertyName("modules")]
        public required List<EncryptedModule> Modules { get; set; }
    }
}
