using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Public model for newsletter subscription
    /// </summary>
    public sealed class NewsletterSubscription
    {
        /// <summary>
        /// Subscription ID
        /// </summary>
        [JsonPropertyName("id")]
        public int Id { get; set; }

        /// <summary>
        /// Email address
        /// </summary>
        [JsonPropertyName("email")]
        public required string Email { get; set; }

        /// <summary>
        /// Subscription date
        /// </summary>
        [JsonPropertyName("subscriptionDate")]
        public DateTime SubscriptionDate { get; set; }

        /// <summary>
        /// Subscription status (0 = Inactive, 1 = Active)
        /// </summary>
        [JsonPropertyName("status")]
        public int Status { get; set; }

        /// <summary>
        /// Whether the subscription is active
        /// </summary>
        [JsonPropertyName("isActive")]
        public bool IsActive => Status == 1;

        public override string ToString()
        {
            return System.Text.Json.JsonSerializer.Serialize(this);
        }
    }
}
