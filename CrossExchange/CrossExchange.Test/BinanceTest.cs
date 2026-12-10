using System.Diagnostics;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using ExchangeSharp;
using Microsoft.Extensions.Configuration;

namespace CrossExchange.Test
{
    [TestClass]
    public class BinanceTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private readonly BinanceClient _client;
        private BinancePublicWebSocket _publicWebSocket;
        private BinanceAuthenticatedWebSocket _authenticatedWebSocket;

        public BinanceTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            var binanceConfig = _config.Exchanges.Find(t => t.Name == CEExchangeType.BinanceUS);
            _client = new BinanceClient(binanceConfig);
            _client.Initialize().Wait();

            _publicWebSocket = new BinancePublicWebSocket(binanceConfig);
            _authenticatedWebSocket = new BinanceAuthenticatedWebSocket(binanceConfig);
        }

        [TestMethod]
        public void GetSymbolsTest()
        {
            var ticker = _client.GetSymbolsAsync().Result;
            var btcSymbols = ticker.Where(t => t.Key.Contains("BTC")).ToList();
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public void GetFeesTest()
        {
            var ticker = _client.GetFeesAsync().Result;
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public void SendOrderTest()
        {
            var orderDetails = _client
                .SendOrder("BTCUSDC", CEOrderSide.BuyOpen, 63970m, 0.001m)
                .Result;
            Assert.IsNotNull(orderDetails);
        }

        [TestMethod]
        public void GetBookTest()
        {
            var ticker = _client.GetOrderBook("BTCUSDT", 0.005m, 10).Result;
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public void GetTimeAndSalesTest()
        {
            var ticker = _client.GetTimeAndSales("BTCUSDT").Result;
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public void GetOpenPositionsWebSocketTest()
        {
            var openOrdersCallback = new Action<ExchangePosition>(
                (order) =>
                {
                    ;
                }
            );
            var socket = _client.GetPositionsWebSocketAsync(openOrdersCallback).Result;
            var now = DateTime.UtcNow;
            while (socket != null && (DateTime.UtcNow - now).TotalMilliseconds < 30000)
            {
                ;
            }
        }

        [TestMethod]
        public async Task SendAndCancelOrderTest()
        {
            await _authenticatedWebSocket.ConnectAsync();
            await _authenticatedWebSocket.StartAsync();
            _authenticatedWebSocket.OrderUpdate += (CEOrder order) =>
            {
                Console.WriteLine(order.Status);
            };
            try
            {
                var orderDetails = await _client.SendOrder(
                    "BTCUSDC",
                    CEOrderSide.SellClose,
                    60000m,
                    0.001m
                );
                Assert.IsNotNull(orderDetails);
                await Task.Delay(1000);
                await _client.CancelOrder(orderDetails.ClientOrderId, orderDetails.Symbol);
                await Task.Delay(5000);
            }
            finally
            {
                await _authenticatedWebSocket.DisconnectAsync();
            }
        }

        [TestMethod]
        public async Task SubscribeToOrderBookTest()
        {
            var pair = "BTCUSDT";
            await _publicWebSocket.SubscribeOrderBookAsync(pair);
            Assert.IsNotNull(_publicWebSocket);
        }

        [TestMethod]
        public async Task SubscribeToTradesTest()
        {
            var pair = "BTCUSDT";
            await _publicWebSocket.SubscribeTradesAsync(pair);
            Assert.IsNotNull(_publicWebSocket);
        }

        [TestMethod]
        public async Task SubscribeToLevel2Test()
        {
            var pair = "BTCUSDT";
        }

        [TestMethod]
        public void OrderBookUpdateTest()
        {
            _publicWebSocket.OrderBookUpdate = (orderBook) =>
            {
                Assert.IsNotNull(orderBook);
            };
        }

        [TestMethod]
        public void TradeUpdateTest()
        {
            _publicWebSocket.TradeUpdate = (trades) =>
            {
                Assert.IsNotNull(trades);
            };
        }

        [TestMethod]
        public async Task GetHistoricalOrdersAndTrades()
        {
            var historical = await _client.GetHistoricalOrdersAndTradesAsync();
            Assert.IsNotNull(historical);
        }

        [TestMethod]
        public async Task WebSocketPublicCandlesTest()
        {
            await _client.Initialize();
            _publicWebSocket = (BinancePublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTCUSD";
            _publicWebSocket.CandlestickUpdate += (candle) =>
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
            };
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 60);
            await Task.Delay(90000);
        }

        [TestMethod]
        public async Task WebSocketPublicOrderBookTest()
        {
            await _client.Initialize();
            var publicWebSocket = (BinancePublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTCUSDC";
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
            await publicWebSocket.SubscribeOrderBookAsync(symbol);
            while (stopwatch.ElapsedMilliseconds < 5000)
            {
                await Task.Delay(100);
            }
        }

        [TestMethod]
        public async Task WebSocketPublicOrderBookUnsubscribeTest()
        {
            await _client.Initialize();
            var publicWebSocket = (BinancePublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTCUSDC";
            DateTime lastUpdate = DateTime.UtcNow;
            publicWebSocket.OrderBookUpdate += (CEBook book) =>
            {
                Trace.WriteLine(
                    $"""
                    Bid: {book.BestBid} {book.BestBid2}
                    Ask: {book.BestAsk} {book.BestAsk2}
                    """
                );
                lastUpdate = DateTime.UtcNow;
                Assert.IsTrue(book.BestBid == decimal.MinValue || book.BestBid > book.BestBid2);
                Assert.IsTrue(book.BestAsk == decimal.MaxValue || book.BestAsk < book.BestAsk2);
                Assert.IsTrue(book.BestBid == decimal.MinValue || book.BestBid < book.BestAsk);
            };
            // Act
            await publicWebSocket.SubscribeOrderBookAsync(symbol);
            while (stopwatch.ElapsedMilliseconds < 5000)
            {
                await Task.Delay(100);
            }
            await publicWebSocket.UnsubscribeOrderBookAsync(symbol);
            await Task.Delay(500);
            Assert.IsTrue((DateTime.UtcNow - lastUpdate).TotalMilliseconds > 300);
        }

        [TestMethod]
        public async Task WebSocketPublicTradesTest()
        {
            await _client.Initialize();
            var publicWebSocket = (BinancePublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTCUSDT";
            publicWebSocket.TradeUpdate += (CETrade trades) =>
            {
                Trace.WriteLine($"{DateTime.UtcNow}: {trades.ToString()}");
            };
            // Act
            await publicWebSocket.SubscribeTradesAsync(symbol);
            while (stopwatch.ElapsedMilliseconds < 120000)
            {
                await Task.Delay(100);
            }
        }

        [TestMethod]
        public async Task GetCandlesTest()
        {
            await _client.Initialize();
            _publicWebSocket = (BinancePublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTCUSDT";
            _publicWebSocket.CandlestickUpdate += (CECandlestick candle) =>
            {
                Trace.WriteLine(
                    $"""
                    {candle.StartTime}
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
            };
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task GetCandlesUnsubsribeTest()
        {
            await _client.Initialize();
            _publicWebSocket = (BinancePublicWebSocket)_client.GetPublicWebsocket();
            await _publicWebSocket.ConnectAsync();
            await _publicWebSocket.StartAsync();
            var symbol = "BTCUSDT";
            _publicWebSocket.CandlestickUpdate += (CECandlestick candle) =>
            {
                Trace.WriteLine(
                    $"""
                    {candle.StartTime}
                    Open: {candle.Open}
                    High: {candle.High}
                    Low: {candle.Low}
                    Close: {candle.Close}
                    Base Volume: {candle.BaseVolume}
                    Quote Volume: {candle.QuoteVolume}
                    """
                );
                Assert.IsTrue(candle.Open > 0);
                Assert.IsTrue(candle.High > 0);
                Assert.IsTrue(candle.Low > 0);
                Assert.IsTrue(candle.Close > 0);
            };
            await _publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
            await _publicWebSocket.UnsubscribeCandlesticksAsync(symbol, 300);
        }
    }
}
