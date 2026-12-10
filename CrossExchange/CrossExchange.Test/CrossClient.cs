using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Stocks.Exchange;
using Microsoft.Extensions.Configuration;
using SchwabApiCS;
using System.Diagnostics;

namespace CrossExchange.Test
{
    [TestClass]
    public class CrossTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private readonly IBKRClient _ibClient;
        private readonly SchwabClient _schwabClient;
        private readonly CrossClient _client;

        public CrossTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            _ibClient = new IBKRClient(_config.Exchanges.Find(t => t.Name == CEExchangeType.IBKR));
            _schwabClient = new SchwabClient(_config.Exchanges.Find(t => t.Name == CEExchangeType.Schwab));

            var tokens = new SchwabTokens(_location + "/Settings/SchwabTokens.json");
            _schwabClient.LoadSchwabTokens(tokens);

            _client = new CrossClient(_schwabClient, _ibClient);
        }

        [TestMethod]
        public async Task BookStreamTest()
        {
            await InitializeCrossClient();

            var webSocket = _client.GetPublicWebsocket();
            webSocket.OrderBookUpdate += (book) =>
            {
                Trace.WriteLine($"Order Book Update for {book.Symbol}: Bids: {book.Bids.Count}, Asks: {book.Asks.Count}");
            };
            await webSocket.SubscribeOrderBookAsync("NASDAQ-AAPL");
            await webSocket.SubscribeOrderBookAsync("NYSE-AAPL");
            await Task.Delay(10000); // Run for 10 seconds to receive updates
            await webSocket.UnsubscribeOrderBookAsync("NASDAQ-AAPL");
            await webSocket.UnsubscribeOrderBookAsync("NYSE-AAPL");
        }

        [TestMethod]
        public async Task AccountActivityTest()
        {
            await InitializeCrossClient();

            var webSocket = _client.GetAuthenticatedWebsocket();
            await webSocket.RunAsync();
            await Task.Delay(2000); // Wait for the websocket to connect
            var order = await _client.SendOrder("AAPL", CEOrderSide.BuyOpen, 150m, 1m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
        }

        [TestMethod]
        public async Task GetOpenOrders()
        {
            await InitializeCrossClient();

            var orders = await _client.GetOpenOrdersAsync();
            Assert.IsNotNull(orders);
        }

        [TestMethod]
        public async Task SendAndCancelTest()
        {
            await InitializeCrossClient();

            var order = await _client.SendOrder("AAPL", CEOrderSide.BuyOpen, 150m, 1m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
        }

        [TestMethod]
        public async Task GetBalancesTest()
        {
            await InitializeCrossClient();

            var balances = await _client.GetAvailableBalances();
            Assert.IsNotNull(balances);
        }

        private async Task InitializeCrossClient()
        {
            if (_schwabClient == null)
            {
                throw new InvalidOperationException("Schwab client is not initialized. Call Initialize() first.");
            }
            if (_ibClient == null)
            {
                throw new InvalidOperationException("IB client is not initialized. Call Initialize() first.");
            }
            if (_client == null)
            {
                throw new InvalidOperationException("Cross client is not initialized. Call Initialize() first.");
            }

            await _schwabClient.Initialize();
            await _schwabClient.SetAccount();

            await _ibClient.Initialize();
        }
    }
}
