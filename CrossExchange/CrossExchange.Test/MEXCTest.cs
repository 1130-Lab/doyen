namespace CrossExchange.Test
{
#if TEST_VPN_ENABLED
    [TestClass]
    public class MEXCTest
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private readonly CEConfiguration _config;
        public MEXCTest()
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
        }

        [TestMethod]
        public void GetSymbolTest()
        {
            MEXCClient client = new MEXCClient(_config);
            var balance = client.GetAvailableBalance("BTC").Result;
        }

        [TestMethod]
        public void GetSymbolsTest()
        {
            MEXCClient client = new MEXCClient(_config);
            var ticker = client.GetSymbolsAsync().Result;
            var btcSymbols = ticker.Where(t => t.Key.Contains("BTC")).ToList();
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public void GetFeesTest()
        {
            MEXCClient client = new MEXCClient(_config);
            var ticker = client.GetFeesAsync().Result;
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public void SendOrderTest()
        {
            MEXCClient client = new MEXCClient(_config);
            var orderDetails = client.SendOrder("BTC", "USDC", Utility.Side.Bid, 63970m, 0.001m).Result;
            Assert.IsNotNull(orderDetails);
        }

        [TestMethod]
        public void GetBookTest()
        {
            MEXCClient client = new MEXCClient(_config);
            var ticker = client.GetOrderBook("BTC","USDT", 0.005m, 10).Result;
            Assert.IsNotNull(ticker);
        }

        [TestMethod]
        public void GetTimeAndSalesTest()
        {
            MEXCClient client = new MEXCClient(_config);
            var ticker = client.GetTimeAndSales("BTC", "USDT").Result;
            Assert.IsNotNull(ticker);
        }
    }
#endif
}
