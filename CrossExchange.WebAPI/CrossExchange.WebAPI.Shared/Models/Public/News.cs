using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// A stripped down version of News for public use
    /// </summary>
    public class News
    {
        /// <summary>
        /// Unique identifier for the news item
        /// </summary>
        [JsonPropertyName("key")]
        public required string Key { get; set; }

        /// <summary>
        /// Trading symbol related to the news (e.g., "BTC/USD")
        /// </summary>
        [JsonPropertyName("symbol")]
        public required string Symbol { get; set; }

        /// <summary>
        /// News title
        /// </summary>
        [JsonPropertyName("title")]
        public required string Title { get; set; }

        /// <summary>
        /// Publisher of the news
        /// </summary>
        [JsonPropertyName("publisher")]
        public required string Publisher { get; set; }

        /// <summary>
        /// Date when the news was published
        /// </summary>
        [JsonPropertyName("publishDate")]
        public DateTime PublishDate { get; set; }

        /// <summary>
        /// Source URL or reference
        /// </summary>
        [JsonPropertyName("source")]
        public required string Source { get; set; }

        /// <summary>
        /// Summary of the news article
        /// </summary>
        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        /// <summary>
        /// Sentiment label (e.g., "positive", "negative", "neutral")
        /// </summary>
        [JsonPropertyName("sentimentLabel")]
        public string? SentimentLabel { get; set; }

        /// <summary>
        /// Sentiment score (-1.0 to 1.0)
        /// </summary>
        [JsonPropertyName("sentimentScore")]
        public decimal? SentimentScore { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, JsonSerializerOptions.Default);
        }
    }
}
