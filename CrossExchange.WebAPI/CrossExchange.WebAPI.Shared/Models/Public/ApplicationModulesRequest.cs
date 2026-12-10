using System.Text.Json.Serialization;
using CrossExchange.WebAPI.Shared.Models.Shared;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    public sealed class ApplicationModulesRequest
    {
        [JsonPropertyName("applicationversion")]
        public required ApplicationVersion ApplicationVersion { get; set; }

        [JsonPropertyName("checksum")]
        public required byte[] Checksum { get; set; }
    }
}
