using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CrossExchange.WebAPI.Shared.Models.Public
{
    /// <summary>
    /// Request model for newsletter subscription
    /// </summary>
    public sealed class NewsletterSubscriptionRequest
    {
        /// <summary>
        /// Email address for the newsletter subscription
        /// </summary>
        [JsonPropertyName("email")]
        [Required(ErrorMessage = "Email address is required")]
        [EmailAddress(ErrorMessage = "Please provide a valid email address")]
        [StringLength(255, ErrorMessage = "Email address must be less than 255 characters")]
        public required string Email { get; set; }
    }
}
