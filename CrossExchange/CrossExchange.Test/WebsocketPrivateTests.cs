using System.Diagnostics;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using Microsoft.Extensions.Configuration;

namespace CrossExchange.Test
{
    [TestClass]
    public class WebsocketPrivateTests
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private List<ICEAuthenticatedWebSocket> _websockets = new List<ICEAuthenticatedWebSocket>();
        private List<ICrossExchangeClient> _clients = new List<ICrossExchangeClient>();

        public WebsocketPrivateTests()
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
                        _websockets.Add(kraken.GetAuthenticatedWebsocket());
                        break;
                    case CEExchangeType.Gemini:
                        var gemini = new GeminiClient(exchange);
                        gemini.Initialize().Wait();
                        _clients.Add(gemini);
                        _websockets.Add(gemini.GetAuthenticatedWebsocket());
                        break;
                    case CEExchangeType.CryptoCom:
                        var cryptoCom = new CryptoComClient(exchange);
                        cryptoCom.Initialize().Wait();
                        _clients.Add(cryptoCom);
                        _websockets.Add(cryptoCom.GetAuthenticatedWebsocket());
                        break;
                    case CEExchangeType.BinanceUS:
                        var binanceUs = new BinanceClient(exchange);
                        binanceUs.Initialize().Wait();
                        _clients.Add(binanceUs);
                        _websockets.Add(binanceUs.GetAuthenticatedWebsocket());
                        break;
                    case CEExchangeType.Coinbase:
                        var coinbase = new CoinbaseClient(exchange);
                        coinbase.Initialize().Wait();
                        _clients.Add(coinbase);
                        _websockets.Add(coinbase.GetAuthenticatedWebsocket());
                        break;
                }
            }
        }

        [TestMethod]
        public async Task BinanceUSConnectDisconnect()
        {
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.BinanceUS);
            if (websocket == null)
            {
                Assert.Fail("BinanceUS websocket not found");
                return;
            }
            await websocket.RunAsync();
            await Task.Delay(30000);
            await websocket.DisconnectAsync();
        }

        [TestMethod]
        public async Task CryptoComConnectDisconnect()
        {
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.CryptoCom);
            if (websocket == null)
            {
                Assert.Fail("CryptoCom websocket not found");
                return;
            }
            await websocket.RunAsync();
            await Task.Delay(30000);
            await websocket.DisconnectAsync();
        }

        [TestMethod]
        public async Task CryptoComSendCancelMonitor()
        {
            var client = _clients.Find(t => t.Exchange == CEExchangeType.CryptoCom);
            if (client == null)
            {
                Assert.Fail("CryptoCom client not found");
                return;
            }
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.CryptoCom);
            if (websocket == null)
            {
                Assert.Fail("CryptoCom websocket not found");
                return;
            }
            await websocket.RunAsync();
            await client.CancelAllOrders();
            var order = await client.SendOrder("XRP_USD", CEOrderSide.BuyOpen, 1.50m, 1m);
            await Task.Delay(3000);
            await client.CancelOrder(order.OrderId);
            await Task.Delay(3000);
        }

        [TestMethod]
        public async Task CoinbaseConnectDisconnect()
        {
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.Coinbase);
            if (websocket == null)
            {
                Assert.Fail("Coinbase websocket not found");
                return;
            }
            await websocket.RunAsync();
            await Task.Delay(2000);
            await websocket.DisconnectAsync();
        }

        [TestMethod]
        public async Task GeminiConnectDisconnect()
        {
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.Gemini);
            if (websocket == null)
            {
                Assert.Fail("Gemini websocket not found");
                return;
            }
            await websocket.RunAsync();
            await Task.Delay(2000);
            await websocket.DisconnectAsync();
        }

        [TestMethod]
        public async Task CoinbaseSendCancelMonitor()
        {
            var client = _clients.Find(t => t.Exchange == CEExchangeType.Coinbase);
            if (client == null)
            {
                Assert.Fail("Coinbase client not found");
                return;
            }
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.Coinbase);
            if (websocket == null)
            {
                Assert.Fail("Coinbase websocket not found");
                return;
            }
            websocket.OrderUpdate += (order) =>
            {
                Trace.WriteLine(
                    $"Order Update: {order.OrderId} - {order.Status} - {order.Symbol} - {order.SizeFilled}/{order.Size} @ {order.Price}"
                );
            };
            await websocket.RunAsync();
            await client.CancelAllOrders();
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 100_000m, 0.0001m);
            await Task.Delay(3000);
            await client.CancelOrder(order.OrderId);
            await Task.Delay(3000);
        }

        [TestMethod]
        public async Task GeminiSendCancelMonitor()
        {
            var client = _clients.Find(t => t.Exchange == CEExchangeType.Gemini);
            if (client == null)
            {
                Assert.Fail("Gemini client not found");
                return;
            }
            var websocket = _websockets.Find(t => t.Exchange == CEExchangeType.Gemini);
            if (websocket == null)
            {
                Assert.Fail("Gemini websocket not found");
                return;
            }
            await websocket.RunAsync();
            await client.CancelAllOrders();
            var order = await client.SendOrder("BTCUSD", CEOrderSide.BuyOpen, 90_000m, 0.0001m);
            await Task.Delay(3000);
            await client.CancelOrder(order.OrderId);
            await Task.Delay(3000);
        }

        [TestMethod]
        public async Task SimpleConnectDisconnect()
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
}
