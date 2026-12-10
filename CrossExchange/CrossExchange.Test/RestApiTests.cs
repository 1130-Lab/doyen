using CrossExchange.Crypto.Exchange;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using Microsoft.Extensions.Configuration;

namespace CrossExchange.Test
{
    [TestClass]
    public class RestApiTests
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        private List<ICrossExchangeClient> _clients = new List<ICrossExchangeClient>();

        public RestApiTests()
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
                        break;
                    case CEExchangeType.Gemini:
                        var gemini = new GeminiClient(exchange);
                        gemini.Initialize().Wait();
                        _clients.Add(gemini);
                        break;
                    case CEExchangeType.CryptoCom:
                        var cryptoCom = new CryptoComClient(exchange);
                        cryptoCom.Initialize().Wait();
                        _clients.Add(cryptoCom);
                        break;
                    case CEExchangeType.BinanceUS:
                        var binanceUs = new BinanceClient(exchange);
                        binanceUs.Initialize().Wait();
                        _clients.Add(binanceUs);
                        break;
                    case CEExchangeType.Coinbase:
                        var coinbase = new CoinbaseClient(exchange);
                        coinbase.Initialize().Wait();
                        _clients.Add(coinbase);
                        break;
                }
            }
        }

        [TestMethod]
        [DataRow("BTC-USDT")]
        [DataRow("ETH-USD")]
        public async Task GetTimeAndSales(string symbol)
        {
            foreach (var client in _clients)
            {
                var exchangeSymbol = client.GetNormalizedSymbol(symbol);
                var trades = await client.GetTimeAndSales(exchangeSymbol);
                Assert.IsNotNull(trades);
                //Assert.IsTrue(trades.Count > 0, "No trades returned for " + symbol);
            }
        }

        [TestMethod]
        [DataRow("BTC-USDT", 300)]
        public async Task GetCandlesticks(string symbol, int period)
        {
            foreach (var client in _clients)
            {
                string exchangeSymbol = client.GetNormalizedSymbol(symbol);
                var candles = await client.GetCandlestickDataAsync(exchangeSymbol, period);
            }
        }

        [TestMethod]
        public async Task GetOpenOrders()
        {
            foreach (var client in _clients)
            {
                if (client.Exchange == CEExchangeType.CryptoCom) continue;
                var orders = await client.GetOpenOrdersAsync();
            }
        }

        [TestMethod]
        public async Task GetCompletedOrders()
        {
            foreach (var client in _clients)
            {
                if (client.Exchange == CEExchangeType.CryptoCom || client.Exchange == CEExchangeType.Gemini) continue;
                var orders = await client.GetHistoricalOrdersAndTradesAsync();
            }
        }
    }
}
