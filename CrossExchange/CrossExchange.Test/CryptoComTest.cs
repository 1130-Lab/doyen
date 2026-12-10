using System.Diagnostics;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Microsoft.Extensions.Configuration;

namespace CrossExchange.Test
{
    [TestClass]
    public class CryptoComTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private readonly CryptoComClient _client;
        private CryptoComPublicWebSocket _publicWebSocket;

        public CryptoComTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            _client = new CryptoComClient(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.CryptoCom)
            );
        }

        [TestMethod]
        public async Task GetBalancesTest()
        {
            await _client.Initialize();
            var balances = await _client.GetAvailableBalances();
            ;
        }

        [TestMethod]
        public async Task SendAndCancelTest()
        {
            await _client.Initialize();
            var order = await _client.SendOrder("XRP_USD", CEOrderSide.BuyOpen, 1.50m, 5m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
        }

        [TestMethod]
        public async Task CandlesTest()
        {
            await _client.Initialize();
            _publicWebSocket = (CryptoComPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTC_USDT";
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task CandlesUnsubsribeTest()
        {
            await _client.Initialize();
            _publicWebSocket = (CryptoComPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTC_USDT";
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
            await _publicWebSocket.UnsubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task CandlesSwitchTimeframeTest()
        {
            await _client.Initialize();
            _publicWebSocket = (CryptoComPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTC_USDT";
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
            await _publicWebSocket.UnsubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task WebSocketPublicTradesTest()
        {
            await _client.Initialize();
            var publicWebSocket = (CryptoComPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTC_USDT";
            publicWebSocket.TradeUpdate += (CETrade trade) =>
            {
                Trace.WriteLine($"{DateTime.UtcNow}: {trade.ToString()}");
            };
            // Act
            await publicWebSocket.SubscribeTradesAsync(symbol);
            while (stopwatch.ElapsedMilliseconds < 30000)
            {
                await Task.Delay(100);
            }
        }

        [TestMethod]
        public async Task OrderBookTest()
        {
            await _client.Initialize();
            _publicWebSocket = (CryptoComPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTC_USD";
            DateTime lastUpdate = DateTime.UtcNow;
            _publicWebSocket.OrderBookUpdate += (CEBook book) =>
            {
                lastUpdate = DateTime.UtcNow;
                Trace.WriteLine(
                    $"""
                    {book.LastUpdate.ToLocalTime()}
                    Bid: {book.BestBid} {book.BestBid2}
                    Ask: {book.BestAsk} {book.BestAsk2}
                    """
                );
                Assert.IsTrue(book.BestBid == decimal.MinValue || book.BestBid > book.BestBid2);
                Assert.IsTrue(book.BestAsk == decimal.MaxValue || book.BestAsk < book.BestAsk2);
                Assert.IsTrue(book.BestBid == decimal.MinValue || book.BestBid < book.BestAsk);
            };
            // Act
            await _publicWebSocket.SubscribeOrderBookAsync(symbol);
            while (stopwatch.ElapsedMilliseconds < 5000)
            {
                await Task.Delay(100);
            }
            await _publicWebSocket.UnsubscribeOrderBookAsync(symbol);
            Trace.WriteLine($"{lastUpdate} Unsubscribed from Order Book");
            await Task.Delay(5000);
            Assert.IsTrue((DateTime.UtcNow - lastUpdate).TotalMilliseconds > 4000);
            Trace.WriteLine($"{lastUpdate} Starting Order Book again");
            await _publicWebSocket.SubscribeOrderBookAsync(symbol);
            stopwatch.Restart();
            while (stopwatch.ElapsedMilliseconds < 5000)
            {
                await Task.Delay(100);
            }
            await _publicWebSocket.UnsubscribeOrderBookAsync(symbol);
            Trace.WriteLine($"{lastUpdate} Unsubscribed from Order Book");
            await Task.Delay(5000);
            Assert.IsTrue((DateTime.UtcNow - lastUpdate).TotalMilliseconds > 4000);
        }

        [TestMethod]
        public async Task ZeroedCandlesTest()
        {
            await _client.Initialize();
            _publicWebSocket = (CryptoComPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTC_USDC";
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task ZeroLevelOrderBookTest()
        {
            await _client.Initialize();
            _publicWebSocket = (CryptoComPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTC_USDC";
            DateTime lastUpdate = DateTime.UtcNow;
            _publicWebSocket.OrderBookUpdate += (CEBook book) =>
            {
                lastUpdate = DateTime.UtcNow;
                Trace.WriteLine(
                    $"""
                    {lastUpdate.ToLongTimeString()}
                    Bid: {book.BestBid} {book.BestBid2}
                    Ask: {book.BestAsk} {book.BestAsk2}
                    """
                );
                Assert.IsTrue(book.BestBid == decimal.MinValue || book.BestBid > book.BestBid2);
                Assert.IsTrue(book.BestAsk == decimal.MaxValue || book.BestAsk < book.BestAsk2);
                Assert.IsTrue(book.BestBid == decimal.MinValue || book.BestBid < book.BestAsk);
            };
            // Act
            await _publicWebSocket.SubscribeOrderBookAsync(symbol);
            while (stopwatch.ElapsedMilliseconds < 5000)
            {
                await Task.Delay(100);
            }
            await _publicWebSocket.UnsubscribeOrderBookAsync(symbol);
            Trace.WriteLine($"{lastUpdate} Unsubscribed from Order Book");
            await Task.Delay(5000);
            Assert.IsTrue((DateTime.UtcNow - lastUpdate).TotalMilliseconds > 4000);
            Trace.WriteLine($"{lastUpdate} Starting Order Book again");
            await _publicWebSocket.SubscribeOrderBookAsync(symbol);
            stopwatch.Restart();
            while (stopwatch.ElapsedMilliseconds < 5000)
            {
                await Task.Delay(100);
            }
            await _publicWebSocket.UnsubscribeOrderBookAsync(symbol);
            Trace.WriteLine($"{lastUpdate} Unsubscribed from Order Book");
            await Task.Delay(5000);
            Assert.IsTrue((DateTime.UtcNow - lastUpdate).TotalMilliseconds > 4000);
        }

        public void OnCandleUpdate(CECandlestick candle)
        {
            Trace.WriteLine(
                $"""
                {candle.StartTime} - {candle.EndTime}
                Open: {candle.Open}
                High: {candle.High}
                Low: {candle.Low}
                Close: {candle.Close}
                Base Volume: {candle.BaseVolume}
                Quote Volume: {candle.QuoteVolume}
                Timeframe: {candle.Timeframe}
                """
            );
            Assert.IsTrue(candle.Open > 0);
            Assert.IsTrue(candle.High > 0);
            Assert.IsTrue(candle.Low > 0);
            Assert.IsTrue(candle.Close > 0);
        }
    }
}
