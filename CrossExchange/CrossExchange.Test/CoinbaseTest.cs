using System.Diagnostics;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Microsoft.Extensions.Configuration;

namespace CrossExchange.Test
{
    [TestClass]
    public class CoinbaseTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private readonly CoinbaseClient _client;

        public CoinbaseTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            _client = new CoinbaseClient(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Coinbase)
            );
        }

        [TestMethod]
        public async Task SendAndCancelTest()
        {
            await _client.Initialize();
            var order = await _client.SendOrder("ETH-USD", CEOrderSide.BuyOpen, 2500m, 0.001m);
            await Task.Delay(3000);
            await _client.CancelOrder(order.OrderId);
        }

        [TestMethod]
        public async Task GetSymbolsTest()
        {
            await _client.Initialize();
            var ticker = await _client.GetSymbolsAsync();
            var ethSymbols = ticker.Where(t => t.Key.Contains("ETH")).ToList();
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task GetBalancesTest()
        {
            await _client.Initialize();
            var ticker = await _client.GetAvailableBalances();
            var btcSymbols = ticker.Where(t => t.Key.Contains("BTC")).ToList();
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task OrderBookTest()
        {
            await _client.Initialize();
            var publicWebSocket = (CoinbasePublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTC-USDT";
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
            await Task.Delay(2000);
            await publicWebSocket.UnsubscribeOrderBookAsync(symbol);
            await publicWebSocket.DisconnectAsync();
            await Task.Delay(2000);
        }

        [TestMethod]
        public async Task CandlesTest()
        {
            await _client.Initialize();
            var publicWebSocket = (CoinbasePublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            var symbol = "BTC-USDT";
            publicWebSocket.CandlestickUpdate += (CECandlestick candle) =>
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
            };
            await publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(2000);
            await publicWebSocket.UnsubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(2000);
        }

        [TestMethod]
        public async Task WebSocketPublicTradesTest()
        {
            await _client.Initialize();
            var publicWebSocket = (CoinbasePublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            var symbol = "BTC-USD";
            publicWebSocket.TradeUpdate += (CETrade trade) =>
            {
                Trace.WriteLine($"{DateTime.UtcNow}: {trade.ToString()}");
            };
            // Act
            await publicWebSocket.SubscribeTradesAsync(symbol);
            await Task.Delay(2000);
            await publicWebSocket.UnsubscribeTradesAsync(symbol);
            await Task.Delay(2000);
        }
    }
}
