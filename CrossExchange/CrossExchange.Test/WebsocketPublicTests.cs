using System.Diagnostics;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using Microsoft.Extensions.Configuration;

namespace CrossExchange.Test
{
    [TestClass]
    public class WebsocketPublicTests
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private List<ICEPublicWebSocket> _websockets = new List<ICEPublicWebSocket>();
        private List<ICrossExchangeClient> _clients = new List<ICrossExchangeClient>();

        public WebsocketPublicTests()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            foreach (var exchange in _config.Exchanges)
            {
                switch (exchange.Name)
                {
                    case CEExchangeType.Kraken:
                        var kraken = new KrakenClient(exchange);
                        kraken.Initialize().Wait();
                        _clients.Add(kraken);
                        _websockets.Add(kraken.GetPublicWebsocket());
                        break;
                    case CEExchangeType.Gemini:
                        var gemini = new GeminiClient(exchange);
                        gemini.Initialize().Wait();
                        _clients.Add(gemini);
                        _websockets.Add(gemini.GetPublicWebsocket());
                        break;
                    case CEExchangeType.CryptoCom:
                        var cryptoCom = new CryptoComClient(exchange);
                        cryptoCom.Initialize().Wait();
                        _clients.Add(cryptoCom);
                        _websockets.Add(cryptoCom.GetPublicWebsocket());
                        break;
                    case CEExchangeType.BinanceUS:
                        var binanceUs = new BinanceClient(exchange);
                        binanceUs.Initialize().Wait();
                        _clients.Add(binanceUs);
                        _websockets.Add(binanceUs.GetPublicWebsocket());
                        break;
                    case CEExchangeType.Coinbase:
                        var coinbase = new CoinbaseClient(exchange);
                        coinbase.Initialize().Wait();
                        _clients.Add(coinbase);
                        _websockets.Add(coinbase.GetPublicWebsocket());
                        break;
                }
            }
        }

        [TestMethod]
        [DataRow(5)]
        public async Task SimpleConnectDisconnect(int iterations)
        {
            for (int i = 0; i < iterations; i++)
            {
                foreach (var websocket in _websockets)
                {
                    await websocket.ConnectAsync();
                    await websocket.StartAsync();
                    await Task.Delay(2000);
                    await websocket.DisconnectAsync();
                }
            }
        }

        [TestMethod]
        public async Task UnprocessedDataMessagesTests()
        {
            foreach (var websocket in _websockets)
            {
                websocket.ProcessDataEvents = false;
                websocket.OnMessageReceived += (ICEWebSocket ws, string message) =>
                {
                    Trace.WriteLine($"Raw message from {ws.Exchange}: {message}");
                    Assert.IsFalse(string.IsNullOrEmpty(message));
                };
                string exchangeSymbol = websocket.GetSymbolFromGlobal("BTC-USDT");
                await websocket.ConnectAsync();
                await websocket.StartAsync();
                await websocket.SubscribeOrderBookAsync(exchangeSymbol);
                await Task.Delay(2000);
                await websocket.DisconnectAsync();
            }
        }

        [TestMethod]
        public async Task CoinbaseOrderBookSimpleTest()
        {
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.Coinbase);
            if (websocket == null)
            {
                Assert.Fail("Coinbase websocket not found");
                return;
            }
            string exchangeSymbol = websocket.GetSymbolFromGlobal("BTC-USDT");
            await websocket.ConnectAsync();
            await websocket.StartAsync();
            await websocket.SubscribeOrderBookAsync(exchangeSymbol);
            await Task.Delay(2000);
            await websocket.DisconnectAsync();
        }

        [TestMethod]
        public async Task CoinbaseTradesSimpleTest()
        {
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.Coinbase);
            if (websocket == null)
            {
                Assert.Fail("Coinbase websocket not found");
                return;
            }
            string exchangeSymbol = websocket.GetSymbolFromGlobal("BTC-USDT");
            await websocket.ConnectAsync();
            await websocket.StartAsync();
            websocket.TradeUpdate += (CETrade trade) =>
            {
                Trace.WriteLine($"Trade: {trade.Symbol} - {trade.Price} @ {trade.Size}");
                Assert.IsTrue(trade.Price > 0);
                Assert.IsTrue(trade.Size > 0);
            };
            await websocket.SubscribeTradesAsync(exchangeSymbol);
            await Task.Delay(2000);
            await websocket.UnsubscribeTradesAsync(exchangeSymbol);
            await Task.Delay(2000);
            await websocket.DisconnectAsync();
        }

        [TestMethod]
        public async Task CoinbaseCandlesticksTest()
        {
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.Coinbase);
            if (websocket == null)
            {
                Assert.Fail("Coinbase websocket not found");
                return;
            }
            string exchangeSymbol = websocket.GetSymbolFromGlobal("BTC-USDT");
            await websocket.ConnectAsync();
            await websocket.StartAsync();
            websocket.CandlestickUpdate += OnCandleUpdate;
            await websocket.SubscribeCandlesticksAsync(exchangeSymbol, 60);
            await Task.Delay(300 * 1000);
            await websocket.DisconnectAsync();
        }

        [TestMethod]
        [DataRow("BTC-USDT")]
        public async Task CandlesTimestampTest(string symbol)
        {
            foreach (var websocket in _websockets)
            {
                Trace.WriteLine("----------------------------------------");
                Trace.WriteLine($"Exchange: {websocket.Exchange}");
                Trace.WriteLine($"Name: {websocket.Name}");
                Trace.WriteLine("----------------------------------------");
                string exchangeSymbol = websocket.GetSymbolFromGlobal(symbol);
                await websocket.ConnectAsync();
                await websocket.StartAsync();
                DateTimeOffset lastStart = DateTime.MinValue;
                DateTimeOffset lastEnd = DateTime.MinValue;
                websocket.CandlestickUpdate += (CECandlestick candle) =>
                {
                    DateTimeOffset localStart = candle.StartTime.ToLocalTime();
                    DateTimeOffset localEnd = candle.EndTime.ToLocalTime();
                    if (localStart > lastStart)
                    {
                        lastStart = localStart;
                    }
                    if (localEnd > lastEnd)
                    {
                        lastEnd = localEnd;
                    }
                };
                if (websocket.Exchange == CEExchangeType.Gemini)
                    await websocket.SubscribeLevel2Async(exchangeSymbol);
                await websocket.SubscribeCandlesticksAsync(exchangeSymbol, 300);
                await Task.Delay(5000);
                await websocket.UnsubscribeCandlesticksAsync(exchangeSymbol, 300);
                await websocket.DisconnectAsync();
                DateTime now = DateTime.Now;
                Assert.IsTrue(now >= lastStart);
                Assert.IsTrue(now <= lastEnd);
            }
        }

        [TestMethod]
        [DataRow("BTC-USDT", 300)]
        public async Task CandlesTest(string symbol, int period)
        {
            foreach (var websocket in _websockets)
            {
                string exchangeSymbol = websocket.GetSymbolFromGlobal(symbol);
                await websocket.ConnectAsync();
                await websocket.StartAsync();
                websocket.CandlestickUpdate += OnCandleUpdate;
                await websocket.SubscribeCandlesticksAsync(exchangeSymbol, period);
                await Task.Delay(5000);
            }
        }

        [TestMethod]
        [DataRow("BTC-USDT", 300)]
        public async Task CandlesUnsubsribeTest(string symbol, int period)
        {
            foreach (var websocket in _websockets)
            {
                string exchangeSymbol = websocket.GetSymbolFromGlobal(symbol);
                await websocket.ConnectAsync();
                await websocket.StartAsync();
                websocket.CandlestickUpdate += OnCandleUpdate;
                await websocket.SubscribeCandlesticksAsync(exchangeSymbol, period);
                await Task.Delay(5000);
                await websocket.UnsubscribeCandlesticksAsync(exchangeSymbol, period);
                await Task.Delay(5000);
            }
        }

        [TestMethod]
        [DataRow("BTC-USDT", 300, 900)]
        public async Task CandlesSwitchTimeframeTest(string symbol, int period, int period2)
        {
            foreach (var websocket in _websockets)
            {
                Trace.WriteLine("----------------------------------------");
                Trace.WriteLine($"Exchange: {websocket.Exchange}");
                Trace.WriteLine($"Name: {websocket.Name}");
                Trace.WriteLine("----------------------------------------");
                string exchangeSymbol = websocket.GetSymbolFromGlobal(symbol);
                await websocket.ConnectAsync();
                await websocket.StartAsync();
                websocket.CandlestickUpdate += OnCandleUpdate;
                await websocket.SubscribeCandlesticksAsync(exchangeSymbol, period);
                await Task.Delay(5000);
                websocket.CandlestickUpdate -= OnCandleUpdate;
                await websocket.UnsubscribeCandlesticksAsync(exchangeSymbol, period);
                await Task.Delay(5000);
                Trace.WriteLine($"Subscribing to {period2} seconds timeframe");
                websocket.CandlestickUpdate += OnCandleUpdate;
                await websocket.SubscribeCandlesticksAsync(exchangeSymbol, period2);
                await Task.Delay(5000);
                await websocket.UnsubscribeCandlesticksAsync(exchangeSymbol, period2);
            }
        }

        [TestMethod]
        [DataRow("BTC-USDT")]
        public async Task OrderBookTimestampTest(string symbol)
        {
            foreach (var websocket in _websockets)
            {
                if (websocket is GeminiPublicWebSocket)
                {
                    (
                        websocket as GeminiPublicWebSocket ?? throw new InvalidOperationException()
                    ).LiveBookCandlesticks = true;
                }
                Trace.WriteLine("----------------------------------------");
                Trace.WriteLine($"Exchange: {websocket.Exchange}");
                Trace.WriteLine($"Name: {websocket.Name}");
                Trace.WriteLine("----------------------------------------");
                string exchangeSymbol = websocket.GetSymbolFromGlobal(symbol);
                await websocket.ConnectAsync();
                await websocket.StartAsync();
                DateTime lastStart = DateTime.MinValue;
                DateTime lastEnd = DateTime.MinValue;
                websocket.OrderBookUpdate += (CEBook book) =>
                {
                    DateTime localEnd = book.LastUpdate.ToLocalTime();
                    if (localEnd > lastEnd)
                    {
                        lastEnd = localEnd;
                    }
                };
                if (websocket.Exchange == CEExchangeType.Gemini)
                    await websocket.SubscribeLevel2Async(exchangeSymbol);
                else
                    await websocket.SubscribeOrderBookAsync(exchangeSymbol);
                await Task.Delay(5000);
                if (websocket.Exchange == CEExchangeType.Gemini)
                    await websocket.UnsubscribeLevel2Async(exchangeSymbol);
                else
                    await websocket.UnsubscribeOrderBookAsync(exchangeSymbol);
                await websocket.DisconnectAsync();
                DateTime now = DateTime.Now;
                Assert.IsTrue(now >= lastEnd);
            }
        }

        [TestMethod]
        //[DataRow("BTC-USDT")]
        [DataRow("ETH-USD")]
        public async Task TimeSalesTimestampTest(string symbol)
        {
            foreach (var websocket in _websockets)
            {
                Trace.WriteLine("----------------------------------------");
                Trace.WriteLine($"Exchange: {websocket.Exchange}");
                Trace.WriteLine($"Name: {websocket.Name}");
                Trace.WriteLine("----------------------------------------");
                string exchangeSymbol = websocket.GetSymbolFromGlobal(symbol);
                await websocket.ConnectAsync();
                await websocket.StartAsync();
                DateTimeOffset lastStart = DateTimeOffset.MinValue;
                DateTimeOffset lastEnd = DateTimeOffset.MinValue;
                websocket.TradeUpdate += (CETrade trade) =>
                {
                    DateTimeOffset localEnd = trade.Timestamp.ToLocalTime();
                    if (localEnd > lastEnd)
                    {
                        lastEnd = localEnd;
                    }
                    Trace.WriteLine(
                        $"Trade: {trade.Symbol} - {trade.Price} @ {trade.Size} - {trade.Timestamp}"
                    );
                };
                if (websocket.Exchange == CEExchangeType.Gemini)
                    await websocket.UnsubscribeLevel2Async(exchangeSymbol);
                else
                    await websocket.UnsubscribeTradesAsync(exchangeSymbol);
                if (websocket.Exchange == CEExchangeType.Gemini)
                    await websocket.SubscribeLevel2Async(exchangeSymbol);
                else
                    await websocket.SubscribeTradesAsync(exchangeSymbol);
                await Task.Delay(5000);
                if (websocket.Exchange == CEExchangeType.Gemini)
                    await websocket.UnsubscribeLevel2Async(exchangeSymbol);
                else
                    await websocket.UnsubscribeTradesAsync(exchangeSymbol);
                await websocket.DisconnectAsync();
                DateTimeOffset now = DateTimeOffset.Now;
                Assert.IsTrue(now >= lastEnd);
            }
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

        [TestMethod]
        [DataRow(3)]
        public async Task OrderBookStressTest(int simultaneousSymbols)
        {
            string[] pairs = new string[10]
            {
                "BTC-USDT",
                "BTC-USD",
                "ETH-USDT",
                "ETH-USD",
                "LTC-USDT",
                "LTC-USD",
                "XRP-USDT",
                "XRP-USD",
                "DOGE-USDT",
                "SOL-USDT",
            };
            for (int i = 0; i < simultaneousSymbols; i++)
            {
                string symbol = pairs[i];
                foreach (var websocket in _websockets)
                {
                    if (websocket is GeminiPublicWebSocket)
                    {
                        (
                            websocket as GeminiPublicWebSocket
                            ?? throw new InvalidOperationException()
                        ).LiveBookCandlesticks = true;
                    }
                    Trace.WriteLine("----------------------------------------");
                    Trace.WriteLine($"Exchange: {websocket.Exchange}");
                    Trace.WriteLine($"Name: {websocket.Name}");
                    Trace.WriteLine("----------------------------------------");
                    string exchangeSymbol = websocket.GetSymbolFromGlobal(symbol);
                    if (i == 0)
                    {
                        await websocket.ConnectAsync();
                        await websocket.StartAsync();
                        DateTime lastStart = DateTime.MinValue;
                        DateTime lastEnd = DateTime.MinValue;
                        websocket.OrderBookUpdate += (CEBook book) =>
                        {
                            DateTime localEnd = book.LastUpdate.ToLocalTime();
                            if (localEnd > lastEnd)
                            {
                                lastEnd = localEnd;
                            }
                        };
                    }
                    if (websocket.Exchange == CEExchangeType.Gemini)
                        await websocket.SubscribeLevel2Async(exchangeSymbol);
                    else
                        await websocket.SubscribeOrderBookAsync(exchangeSymbol);
                }
            }
            await Task.Delay(120000);
        }
    }
}
