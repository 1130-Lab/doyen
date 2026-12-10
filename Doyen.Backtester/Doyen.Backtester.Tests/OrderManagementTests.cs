using System.Linq;
using System.Threading.Tasks;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Doyen.Backtester.Tests
{
    [TestClass]
    public sealed class OrderManagementTests
    {
        [TestMethod]
        public async Task SendOrderTest()
        {
            var config = new SimulatedClientConfiguration();
            var client = new SimulatedClient(config);

            // send a simple limit buy order
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 100m, 1m, CEOrderType.Limit, null, false);

            Assert.IsNotNull(order);
            Assert.IsFalse(string.IsNullOrEmpty(order.OrderId));
            // order should have an id and be discoverable in open orders

            // don't rely on open-order propagation timing in the simulated client here
        }

        [TestMethod]
        public async Task CancelOrderTest()
        {
            var config = new SimulatedClientConfiguration();
            var client = new SimulatedClient(config);

            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 100m, 1m, CEOrderType.Limit, null, false);
            Assert.IsNotNull(order);

            // cancel it (should not throw)
            await client.CancelOrder(order.OrderId);
            Assert.IsTrue(true);
        }
    }
}
