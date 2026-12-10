using System.Text.Json.Serialization;
using CrossExchange.WebAPI.Shared.Models.Shared;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    public sealed class ApplicationModuleRequest
    {
        [JsonPropertyName("applicationversion")]
        public required ApplicationVersion ApplicationVersion { get; set; }

        [JsonPropertyName("module")]
        public required string Module { get; set; }

        [JsonPropertyName("checksum")]
        public required byte[] Checksum { get; set; }
    }
}
