using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Exchange;
using CrossExchange.Stocks.Websockets;
using Microsoft.Extensions.Configuration;
using SchwabApiCS;

namespace CrossExchange.Test
{
    [TestClass]
    public class SchwabTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private readonly SchwabClient _client;

        public SchwabTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            _client = new SchwabClient(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Schwab)
            );

            var tokens = new SchwabTokens(_location + "/Settings/SchwabTokens.json");
            _client.LoadSchwabTokens(tokens);
        }

        [TestMethod]
        public async Task BookStreamTest()
        {
            await _client.Initialize();
            SchwabPublicWebSocket webSocket = new SchwabPublicWebSocket(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Schwab),
                _client
            );
            webSocket.OrderBookUpdate += LogOrderBookUpdate;
            await webSocket.SubscribeOrderBookAsync("NYSE-USFR");
            await webSocket.SubscribeOrderBookAsync("NASDAQ-USFR");
            await Task.Delay(10000); // Run for 10 seconds to receive updates
            webSocket.OrderBookUpdate -= LogOrderBookUpdate;
            await webSocket.UnsubscribeOrderBookAsync("NYSE-USFR");
            await webSocket.UnsubscribeOrderBookAsync("NASDAQ-USFR");
        }

        private void LogOrderBookUpdate(CEBook book)
        {
            System.Diagnostics.Trace.WriteLine(
                $"Book update received for {book.Symbol}: {book.Bids.Count} bids, {book.Asks.Count} asks."
            );
            System.Diagnostics.Trace.WriteLine(
                $"BBO {book.Bids.FirstOrDefault()?.Price} x {book.Bids.FirstOrDefault()?.Size} @ {book.Asks.FirstOrDefault()?.Price} x {book.Asks.FirstOrDefault()?.Size}"
            );
            System.Diagnostics.Trace.WriteLine($"Full book: {book}");
        }

        [TestMethod]
        public async Task L1StreamTest()
        {
            await _client.Initialize();
            SchwabPublicWebSocket webSocket = new SchwabPublicWebSocket(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Schwab),
                _client
            );
            webSocket.TradeUpdate += LogTradeUpdate;
            await webSocket.SubscribeTradesAsync("USFR");
            await Task.Delay(10000); // Run for 10 seconds to receive updates
            webSocket.TradeUpdate -= LogTradeUpdate;
            await webSocket.UnsubscribeTradesAsync("USFR");
        }

        [TestMethod]
        public async Task AccountActivityTest()
        {
            await InitializeSchwabClient();
            await _client.Initialize();
            SchwabAuthenticatedWebSocket webSocket = new SchwabAuthenticatedWebSocket(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Schwab),
                _client
            );
            await webSocket.RunAsync();
            await Task.Delay(2000); // Wait for the websocket to connect
            var order = await _client.SendOrder("UPRO", CEOrderSide.BuyOpen, 60m, 1m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
        }

        [TestMethod]
        public async Task AccountActivityWithDataTest()
        {
            await InitializeSchwabClient();
            await _client.Initialize();
            ICEPublicWebSocket dataSocket = _client.GetPublicWebsocket();
            if (dataSocket == null)
            {
                throw new InvalidOperationException("Failed to get Schwab public websocket.");
            }
            await dataSocket.ConnectAsync();
            dataSocket.OrderBookUpdate += LogOrderBookUpdate;
            await dataSocket.SubscribeOrderBookAsync("NYSE-UPRO");
            await dataSocket.SubscribeOrderBookAsync("NASDAQ-UPRO");
            await dataSocket.SubscribeTradesAsync("UPRO");
            while (
                dataSocket.State != Websockets.CEWebSocketState.Connected
                && (dataSocket as SchwabPublicWebSocket).Streamer.IsLoggedIn == false
            )
            {
                await Task.Delay(100);
            }
            var accountSocket = _client.GetAuthenticatedWebsocket();
            accountSocket.OrderUpdate += (order) =>
            {
                System.Diagnostics.Trace.WriteLine(
                    $"Order update received for {order.Symbol}: {order.Side} {order.Size} @ {order.Price} - Status: {order.Status}"
                );
            };
            await accountSocket.RunAsync();
            await Task.Delay(2000);
            var order = await _client.SendOrder("UPRO", CEOrderSide.BuyOpen, 60m, 1m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
            await Task.Delay(2000);
            await dataSocket.DisconnectAsync();
        }

        private void LogTradeUpdate(CETrade trade)
        {
            System.Diagnostics.Trace.WriteLine(
                $"Trade update received for {trade.Symbol}: {trade.Price} x {trade.Size} at {trade.Timestamp}."
            );
        }

        [TestMethod]
        public async Task GetAccountsTest()
        {
            await _client.Initialize();
            List<string> accounts = await _client.GetSchwabAccounts();
            Assert.IsTrue(accounts.Count > 0, "No accounts found.");
        }

        [TestMethod]
        public async Task GetBalancesTest()
        {
            await InitializeSchwabClient();
            var balances = await _client.GetAvailableBalances();
            ;
        }

        [TestMethod]
        public async Task GetOpenOrders()
        {
            await InitializeSchwabClient();
            var orders = await _client.GetOpenOrdersAsync();
        }

        [TestMethod]
        public async Task SendAndCancelTest()
        {
            await InitializeSchwabClient();
            var order = await _client.SendOrder("UPRO", CEOrderSide.BuyOpen, 60m, 1m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
        }

        [TestMethod]
        public async Task GetSymbols()
        {
            await _client.Initialize();
            var symbols = await _client.GetSymbolsAsync();
        }

        private async Task InitializeSchwabClient()
        {
            if (_client == null)
            {
                throw new InvalidOperationException(
                    "Schwab client is not initialized. Call Initialize() first."
                );
            }
            await _client.Initialize();
            await _client.SetAccount();
        }
    }
}
