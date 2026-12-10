using CrossExchange.Models.Interfaces;
using Moq;

namespace CrossExchange.Test
{
    [TestClass]
    public class CrossExchangeClientXSTest
    {
        private readonly Mock<ICrossExchangeClient> _mockClient;

        public CrossExchangeClientXSTest()
        {
            _mockClient = new Mock<ICrossExchangeClient>();
        }

        [TestMethod]
        public async Task CancelOrder_SimpleCancel()
        {
            _mockClient
                .Setup(client => client.CancelOrder("123", "BTCUSD"))
                .Returns(Task.CompletedTask);
            // Act

            // Assert
            _mockClient.Verify(client => client.CancelOrder("123", "BTCUSD"), Times.Once);
        }
    }
}
