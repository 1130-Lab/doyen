using CrossExchange.WebAPI.Shared.Models.Public;
using Microsoft.AspNetCore.SignalR.Client;

namespace CrossExchange.WebAPI.Shared.Clients
{
    public class NewsHubClient
    {
        private readonly HubConnection _newsHub;

        public event Action<News>? OnNewsReceived;
        public event Action<News>? OnSymbolNewsReceived;
        public event Action<News>? OnNewsUpdated;
        public event Action<News>? OnSymbolNewsUpdated;

        public NewsHubClient(string hubUrl, string authToken)
        {   
            _newsHub = new HubConnectionBuilder()
                .WithUrl(hubUrl, options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(authToken);
                })
                .WithAutomaticReconnect()
                .Build();

            // Register event handlers
            _newsHub.On<News>("NewsMessage", (news) =>
            {
                Console.WriteLine($"News received: {news.Title}");
                OnNewsReceived?.Invoke(news);
            });
            
            _newsHub.On<News>("SymbolNewsMessage", (news) =>
            {
                Console.WriteLine($"Symbol news received for {news.Symbol}: {news.Title}");
                OnSymbolNewsReceived?.Invoke(news);
            });
            
            // Register handlers for news updates
            _newsHub.On<News>("NewsUpdated", (news) =>
            {
                Console.WriteLine($"News updated: {news.Title}");
                OnNewsUpdated?.Invoke(news);
            });
            
            _newsHub.On<News>("SymbolNewsUpdated", (news) =>
            {
                Console.WriteLine($"Symbol news updated for {news.Symbol}: {news.Title}");
                OnSymbolNewsUpdated?.Invoke(news);
            });
        }

        public async Task StartAsync()
        {
            await _newsHub.StartAsync();
            Console.WriteLine("Connected to NewsHub.");
        }

        public async Task StopAsync()
        {
            await _newsHub.StopAsync();
            Console.WriteLine("Disconnected from NewsHub.");
        }

        /// <summary>
        /// Gets the latest news articles (admin only)
        /// </summary>
        /// <param name="username">Admin username</param>
        /// <param name="authKey">Admin authentication key</param>
        /// <param name="count">Maximum number of news articles to retrieve</param>
        /// <returns>List of news articles</returns>
        public async Task<List<News>> GetLatestNewsAsync(int count = 100)
        {
            try
            {
                var result = await _newsHub.InvokeAsync<List<News>>("GetLatestNews", count);
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to get latest news: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Publishes a news article (admin only)
        /// </summary>
        /// <param name="username">Admin username</param>
        /// <param name="authKey">Admin authentication key</param>
        /// <param name="newsArticle">News article to publish</param>
        /// <returns>Result of the publish operation</returns>
        public async Task<string> PublishArticleAsync(News newsArticle)
        {
            try
            {
                return await _newsHub.InvokeAsync<string>("PublishArticle", newsArticle);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to publish news article: {ex.Message}");
                throw;
            }
        }
        
        /// <summary>
        /// Updates an existing news article (admin only)
        /// </summary>
        /// <param name="username">Admin username</param>
        /// <param name="authKey">Admin authentication key</param>
        /// <param name="newsArticle">News article with updated information</param>
        /// <returns>Result of the update operation</returns>
        public async Task<string> UpdateArticleAsync(News newsArticle)
        {
            if (string.IsNullOrEmpty(newsArticle.Key))
            {
                throw new ArgumentException("News article must have a key for updating", nameof(newsArticle));
            }
            
            try
            {
                return await _newsHub.InvokeAsync<string>("UpdateArticle", newsArticle);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to update news article: {ex.Message}");
                throw;
            }
        }
        
        /// <summary>
        /// Subscribes to news updates for a specific symbol
        /// </summary>
        /// <param name="username">Username</param>
        /// <param name="newsKey">News feature key</param>
        /// <param name="symbol">Stock symbol to subscribe to (e.g., "AAPL")</param>
        /// <returns>Result of the subscription operation</returns>
        public async Task<string> SubscribeToSymbolAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
            {
                throw new ArgumentException("Symbol cannot be empty", nameof(symbol));
            }
            
            try
            {
                return await _newsHub.InvokeAsync<string>("SubscribeToSymbol", symbol);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to subscribe to symbol {symbol}: {ex.Message}");
                throw;
            }
        }
        
        /// <summary>
        /// Unsubscribes from news updates for a specific symbol
        /// </summary>
        /// <param name="username">Username</param>
        /// <param name="newsKey">News feature key</param>
        /// <param name="symbol">Stock symbol to unsubscribe from</param>
        /// <returns>Result of the unsubscription operation</returns>
        public async Task<string> UnsubscribeFromSymbolAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
            {
                throw new ArgumentException("Symbol cannot be empty", nameof(symbol));
            }
            
            try
            {
                return await _newsHub.InvokeAsync<string>("UnsubscribeFromSymbol", symbol);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to unsubscribe from symbol {symbol}: {ex.Message}");
                throw;
            }
        }
        
        /// <summary>
        /// Gets news articles for a specific symbol
        /// </summary>
        /// <param name="username">Username</param>
        /// <param name="newsKey">News feature key</param>
        /// <param name="symbol">Stock symbol to get news for</param>
        /// <returns>List of news articles for the symbol</returns>
        public async Task<List<News>> GetSymbolNewsAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
            {
                throw new ArgumentException("Symbol cannot be empty", nameof(symbol));
            }
            
            try
            {
                return await _newsHub.InvokeAsync<List<News>>("GetSymbolNews", symbol);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to get news for symbol {symbol}: {ex.Message}");
                throw;
            }
        }
    }
}