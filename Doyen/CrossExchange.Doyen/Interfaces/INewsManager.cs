using CrossExchange.WebAPI.Shared.Clients;
using System;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Interfaces
{
    internal interface INewsManager
    {
        NewsHubClient? NewsHubClient { get; }
        Task ConnectAsync(string username, string authToken);
        void Disconnect();
    }

    // Null Object Pattern implementation for when news is disabled
    internal class NullNewsManager : INewsManager
    {
        public NewsHubClient? NewsHubClient => null;

        public Task ConnectAsync(string username, string authToken) => Task.CompletedTask;
        public void Disconnect() { }
    }

    // Real implementation wrapper
    internal class NewsManager : INewsManager
    {
        public NewsHubClient? NewsHubClient { get; private set; }

        public async Task ConnectAsync(string username, string authToken)
        {
            NewsHubClient = new NewsHubClient(Controllers.ConfigurationController.Instance.RoutesConfiguration.NewsHub, authToken);
            await NewsHubClient.StartAsync();
        }
        

        public void Disconnect()
        {
            NewsHubClient = null;
        }
    }
}