using System.Diagnostics;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Stocks.Exchange;
using CrossExchange.Stocks.Websockets;
using Microsoft.Extensions.Configuration;
using SchwabApiCS;

namespace CrossExchange.Test
{
    [TestClass]
    public class IBKRTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private readonly IBKRClient _client;

        public IBKRTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            _client = new IBKRClient(_config.Exchanges.Find(t => t.Name == CEExchangeType.IBKR));
        }

        [TestMethod]
        public async Task BookStreamTest()
        {
            await _client.Initialize();
            _client.RequestMarketDepthExchanges();
            var webSocket = _client.GetPublicWebsocket();
            webSocket.OrderBookUpdate += (book) =>
            {
                Trace.WriteLine(
                    $"Order Book Update for {book.Symbol}: Bids: {book.Bids.Count}, Asks: {book.Asks.Count}"
                );
            };
            await webSocket.SubscribeOrderBookAsync("STK-NASDAQ-AAPL");
            await Task.Delay(10000); // Run for 10 seconds to receive updates
            await webSocket.UnsubscribeOrderBookAsync("AAPL");
        }

        [TestMethod]
        public async Task L1StreamTest()
        {
            await _client.Initialize();
            var webSocket = _client.GetPublicWebsocket();
            webSocket.TradeUpdate += (trade) =>
            {
                Trace.WriteLine($"L1 Update for {trade.Symbol} {trade.Price} x {trade.Size}");
            };
            await webSocket.SubscribeTradesAsync("EUR");
            await Task.Delay(10000); // Run for 10 seconds to receive updates
            await webSocket.UnsubscribeTradesAsync("EUR");
        }

        [TestMethod]
        public async Task AccountActivityTest()
        {
            await _client.Initialize();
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
            await _client.Initialize();
            var orders = await _client.GetOpenOrdersAsync();
            Assert.IsNotNull(orders);
        }

        [TestMethod]
        public async Task SendAndCancelTest()
        {
            await _client.Initialize();
            var order = await _client.SendOrder("AAPL", CEOrderSide.BuyOpen, 150m, 1m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
        }

        [TestMethod]
        public async Task GetBalancesTest()
        {
            await _client.Initialize();
            var balances = await _client.GetAvailableBalances();
            Assert.IsNotNull(balances);
        }
    }
}
