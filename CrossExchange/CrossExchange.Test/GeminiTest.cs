using System.Diagnostics;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Microsoft.Extensions.Configuration;

namespace CrossExchange.Test
{
    [TestClass]
    public class GeminiTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private readonly GeminiClient _client;
        private GeminiPublicWebSocket _publicWebSocket;

        public GeminiTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            _client = new GeminiClient(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Gemini)
            );
            _client.Initialize().GetAwaiter().GetResult();
        }

        [TestMethod]
        public async Task SendAndCancelTest()
        {
            await _client.Initialize();
            var order = await _client.SendOrder("BTCUSD", CEOrderSide.BuyOpen, 90_000M, 0.0001m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
        }

        [TestMethod]
        [DataRow("BTC-USDT")]
        public async Task GeminiTimeAndSales(string symbol)
        {
            var exchangeSymbol = _client.GetNormalizedSymbol(symbol);
            var trades = await _client.GetTimeAndSales(exchangeSymbol);
            Assert.IsNotNull(trades);
        }

        [TestMethod]
        public async Task CancelAllOrdersTest()
        {
            await _client.Initialize();
            await _client.CancelAllOrders();
        }

        [TestMethod]
        public async Task SubscribeToLevel2Test()
        {
            await _client.Initialize();
            _publicWebSocket = (GeminiPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTCUSD";
            _publicWebSocket.OrderBookUpdate += (book) =>
            {
                Trace.WriteLine(book.BestBid + " x " + book.BestAsk);
            };
            _publicWebSocket.TradeUpdate += (trade) =>
            {
                Trace.WriteLine(trade.Price + " @ " + trade.Size);
            };
            // Act
            await _publicWebSocket.SubscribeLevel2Async(symbol);
            while (stopwatch.ElapsedMilliseconds < 10000)
            {
                await Task.Delay(100);
            }
        }

        [TestMethod]
        public async Task GetSymbolsTest()
        {
            await _client.Initialize();
            var ticker = await _client.GetSymbolsAsync();
            var btcSymbols = ticker.Where(t => t.Key.Contains("BTC")).ToList();
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task GetFeesTest()
        {
            var ticker = await _client.GetFeesAsync();
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task GetBookTest()
        {
            var ticker = await _client.GetOrderBook("BTCUSDT", 0.005m, 10);
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task GetTimeAndSalesTest()
        {
            var ticker = await _client.GetTimeAndSales("BTCUSDT");
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task Level2Test()
        {
            await _client.Initialize();
            var publicWebSocket = (GeminiPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTCUSDT";
            publicWebSocket.OrderBookUpdate += (CEBook book) =>
            {
                Trace.WriteLine(
                    $"""
                    Bid: {book.BestBid} {book.BestBid2}
                    Ask: {book.BestAsk} {book.BestAsk2}
                    """
                );
                Assert.IsTrue(book.BestBid == decimal.MinValue || book.BestBid > book.BestBid2);
                Assert.IsTrue(book.BestAsk == decimal.MaxValue || book.BestAsk < book.BestAsk2);
                Assert.IsTrue(book.BestBid == decimal.MinValue || book.BestBid < book.BestAsk);
            };
            // Act
            await publicWebSocket.SubscribeLevel2Async(symbol);
            while (stopwatch.ElapsedMilliseconds < 20000)
            {
                await Task.Delay(100);
            }
        }

        [TestMethod]
        public async Task MarkPriceSubscribe()
        {
            await _client.Initialize();
            _publicWebSocket = (GeminiPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTCGUSDPERP";
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeMarkPriceAsync(symbol);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task HistoricalOrdersAndTrades()
        {
            // This is currently not available in the public API, so this test is commented out.
            /*
            await _client.Initialize();
            await _client.GetHistoricalOrdersAndTradesAsync();
            */
        }

        [TestMethod]
        public async Task CandlesSubscribe()
        {
            await _client.Initialize();
            _publicWebSocket = (GeminiPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTCUSD";
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeLevel2Async(symbol);
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 60);
            await Task.Delay(90000);
        }

        [TestMethod]
        public async Task CandlesUnsubsribe()
        {
            await _client.Initialize();
            _publicWebSocket = (GeminiPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTCUSD";
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
            await _publicWebSocket.UnsubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task CandlesSwitchTimeframe()
        {
            await _client.Initialize();
            _publicWebSocket = (GeminiPublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTCUSD";
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
            _publicWebSocket.CandlestickUpdate -= OnCandleUpdate;
            await _publicWebSocket.UnsubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
            _publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 900);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task Level2UnsubscribeTest()
        {
            await _client.Initialize();
            var publicWebSocket = (GeminiPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTCUSDT";
            DateTime lastUpdate = DateTime.UtcNow;
            publicWebSocket.OrderBookUpdate += (CEBook book) =>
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
            await publicWebSocket.SubscribeLevel2Async(symbol);
            while (stopwatch.ElapsedMilliseconds < 5000)
            {
                await Task.Delay(100);
            }
            await publicWebSocket.UnsubscribeLevel2Async(symbol);
            await Task.Delay(500);
            Assert.IsTrue((DateTime.UtcNow - lastUpdate).TotalMilliseconds > 300);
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
