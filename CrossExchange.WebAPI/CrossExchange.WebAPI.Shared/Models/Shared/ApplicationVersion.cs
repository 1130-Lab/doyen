using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Shared
{
    public class ApplicationVersion
    {
        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("description")]
        public required string Description { get; set; }

        [JsonPropertyName("version")]
        public required string Version { get; set; }

        [JsonPropertyName("modules-version")]
        public required string ModulesVersion { get; set; }

        [JsonPropertyName("filename")]
        public required string Filename { get; set; }

        [JsonPropertyName("changelog")]
        public required string Changelog { get; set; }

        [JsonPropertyName("releasedate")]
        public required DateTime ReleaseDate { get; set; }

        [JsonPropertyName("operatingsystem")]
        public required string OperatingSystem { get; set; }

        [JsonPropertyName("architecture")]
        public required string Architecture { get; set; }
    }
}
