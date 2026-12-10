using System.Diagnostics;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using ExchangeSharp;
using Microsoft.Extensions.Configuration;

namespace CrossExchange.Test
{
    [TestClass]
    public class KrakenTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private readonly KrakenClient _client;

        public KrakenTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            _client = new KrakenClient(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Kraken)
            );
            _client.Initialize().Wait();
        }

        [TestMethod]
        public async Task GetSymbolsTest()
        {
            var ticker = await _client.GetSymbolsAsync();
            var btcSymbols = ticker.Where(t => t.Key.Contains("XMR")).ToList();
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task GetBookTest()
        {
            var ticker = await _client.GetOrderBook("XMRUSDT", 0.005m, 10);
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task GetOpenOrders()
        {
            var ticker = await _client.GetOpenOrdersAsync();
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task GetHistoricalOrdersAndTrades()
        {
            var historical = await _client.GetHistoricalOrdersAndTradesAsync();
            Assert.IsNotNull(historical);
        }

        [TestMethod]
        public async Task OrderBookTest()
        {
            await _client.Initialize();
            var publicWebSocket = (KrakenPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTC/USDT";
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
        public async Task CandlesTest()
        {
            await _client.Initialize();
            var publicWebSocket = (KrakenPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            var symbol = "BTC/USDT";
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
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task CandlesUnsubsribeTest()
        {
            await _client.Initialize();
            var publicWebSocket = (KrakenPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            var symbol = "BTC/USDT";
            publicWebSocket.CandlestickUpdate += (CECandlestick candle) =>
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
            await publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(10000);
            await publicWebSocket.UnsubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(10000);
        }

        [TestMethod]
        public async Task CandlesSwitchTimeframeTest()
        {
            await _client.Initialize();
            var publicWebSocket = (KrakenPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            var symbol = "BTC/USDT";
            publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await publicWebSocket.SubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
            publicWebSocket.CandlestickUpdate -= OnCandleUpdate;
            await publicWebSocket.UnsubscribeCandlesticksAsync(symbol, 300);
            await Task.Delay(5000);
            publicWebSocket.CandlestickUpdate += OnCandleUpdate;
            await publicWebSocket.SubscribeCandlesticksAsync(symbol, 900);
            await Task.Delay(5000);
        }

        [TestMethod]
        public async Task OrderBookUnsubscribeTest()
        {
            await _client.Initialize();
            var publicWebSocket = (KrakenPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTC/USDT";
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
            var publicWebSocket = (KrakenPublicWebSocket)_client.GetPublicWebsocket();
            await publicWebSocket.ConnectAsync();
            await publicWebSocket.StartAsync();
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            var symbol = "BTC/USD";
            publicWebSocket.TradeUpdate += (CETrade trade) =>
            {
                Trace.WriteLine($"{DateTime.UtcNow}: {trade.ToString()}");
            };
            // Act
            await publicWebSocket.SubscribeTradesAsync(symbol);
            while (stopwatch.ElapsedMilliseconds < 5000)
            {
                await Task.Delay(100);
            }
        }

        [TestMethod]
        public async Task GetBalancesAuthenticatedWebSocket()
        {
            KrakenAuthenticatedWebSocket websocket = new KrakenAuthenticatedWebSocket(
                _client.Configuration
            );
            await websocket.RunAsync();
            Stopwatch sw = new Stopwatch();
            while (sw.ElapsedMilliseconds < 60000)
                ;
        }

        [TestMethod]
        public async Task GetTimeAndSalesTest()
        {
            var ticker = await _client.GetTimeAndSales("XMR/BTC");
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public async Task GetWebsocketUrlTest()
        {
            string wsUrl = "wss://ws-auth.kraken.com/";
            string token = await GetWebSocketsToken();

            if (string.IsNullOrEmpty(token))
            {
                return;
            }

            using (
                System.Net.WebSockets.ClientWebSocket ws =
                    new System.Net.WebSockets.ClientWebSocket()
            )
            {
                await ws.ConnectAsync(new Uri(wsUrl), CancellationToken.None);

                // Subscribe to the openOrders feed
                await SubscribeToOpenOrders(ws, token);

                // Listen for messages
                await ReceiveMessages(ws);
            }
        }

        public async Task<string> GetWebSocketsToken()
        {
            string apiKey = _client.Configuration.PublicAPIKey;
            string apiSecret = _client.Configuration.PrivateAPIKey;
            string apiUrl = "https://api.kraken.com/0/private/GetWebSocketsToken";
            string nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
            string postData = "nonce=" + nonce;

            string apiSign = GenerateSignature(
                apiSecret,
                "/0/private/GetWebSocketsToken",
                nonce,
                postData
            );

            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("API-Key", apiKey);
                client.DefaultRequestHeaders.Add("API-Sign", apiSign);

                var content = new StringContent(
                    postData,
                    Encoding.UTF8,
                    "application/x-www-form-urlencoded"
                );
                HttpResponseMessage response = await client.PostAsync(apiUrl, content);

                string responseString = await response.Content.ReadAsStringAsync();
                Console.WriteLine("Token Response: " + responseString);

                using (JsonDocument doc = JsonDocument.Parse(responseString))
                {
                    if (
                        doc.RootElement.TryGetProperty("result", out JsonElement result)
                        && result.TryGetProperty("token", out JsonElement tokenElement)
                    )
                    {
                        return tokenElement.GetString();
                    }
                }
            }
            return null;
        }

        static string GenerateSignature(string secret, string path, string nonce, string postData)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                // Step 1: Compute SHA256 hash of nonce + postData
                byte[] noncePostDataBytes = Encoding.UTF8.GetBytes(nonce + postData);
                byte[] sha256Hash = sha256.ComputeHash(noncePostDataBytes);

                // Step 2: Base64 decode API secret
                byte[] secretBytes = Convert.FromBase64String(secret);

                // Step 3: Concatenate API path with hash from step 1
                byte[] pathBytes = Encoding.UTF8.GetBytes(path);
                byte[] hmacData = new byte[pathBytes.Length + sha256Hash.Length];
                Buffer.BlockCopy(pathBytes, 0, hmacData, 0, pathBytes.Length);
                Buffer.BlockCopy(sha256Hash, 0, hmacData, pathBytes.Length, sha256Hash.Length);

                // Step 4: Compute HMAC-SHA512 with the API secret
                using (HMACSHA512 hmac = new HMACSHA512(secretBytes))
                {
                    byte[] hmacSignature = hmac.ComputeHash(hmacData);
                    return Convert.ToBase64String(hmacSignature);
                }
            }
        }

        static async Task SubscribeToOpenOrders(
            System.Net.WebSockets.ClientWebSocket ws,
            string token
        )
        {
            var subscriptionMessage = new
            {
                @event = "subscribe",
                subscription = new { name = "openOrders", token = token },
            };

            string json = JsonSerializer.Serialize(subscriptionMessage);
            byte[] buffer = Encoding.UTF8.GetBytes(json);

            await ws.SendAsync(
                new ArraySegment<byte>(buffer),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None
            );
            Console.WriteLine("Subscribed to openOrders feed.");
        }

        static async Task ReceiveMessages(System.Net.WebSockets.ClientWebSocket ws)
        {
            byte[] buffer = new byte[8192];

            while (ws.State == WebSocketState.Open)
            {
                WebSocketReceiveResult result = await ws.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None
                );
                string message = Encoding.UTF8.GetString(buffer, 0, result.Count);

                Console.WriteLine("Received Message: " + message);
            }
        }

        [TestMethod]
        public async Task GetOrderBookWebSocket()
        {
            CEBook ceBook = null;
            var callback = new Action<ExchangeOrderBook>(
                async (book) =>
                {
                    ceBook = _client.GetOrCreateOrderBook(book);
                    await Task.Delay(1);
                }
            );
            var bookSocket = await _client.GetOrderBookWebSocketAsync("XMR/USDT", callback);
            long timeNow = Stopwatch.GetTimestamp();
            while (ceBook == null && Stopwatch.GetElapsedTime(timeNow) < TimeSpan.FromSeconds(1))
                ;
            Assert.IsNotNull(ceBook);
        }

        [TestMethod]
        public async Task GetBalance()
        {
            var ticker = await _client.GetAvailableBalances();
            Assert.IsNotNull(ticker);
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
