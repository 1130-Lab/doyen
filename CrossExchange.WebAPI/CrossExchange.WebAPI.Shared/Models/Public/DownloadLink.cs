using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    public sealed class DownloadLink
    {
        [JsonPropertyName("downloadurl")]
        public required string DownloadUrl { get; set; }
    }
}
