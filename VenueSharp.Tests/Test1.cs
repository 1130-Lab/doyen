using Drasil.VenueSharp;

namespace VenueSharp.Tests
{
    /// <summary>
    /// Sample smoke tests to verify basic functionality
    /// See other test files for comprehensive test coverage:
    /// - GlobalsTests.cs: Symbol/instrument ID mapping
    /// - SocketConfigTests.cs: Configuration validation
    /// - MessageProtocolTests.cs: Message serialization
    /// - IntegrationTests.cs: Protocol workflows
    /// - PerformanceTests.cs: Performance and stress tests
    /// </summary>
    [TestClass]
    public sealed class SmokeTests
    {
        [TestMethod]
        public void VenueSharp_BasicFunctionality_Works()
        {
            // Arrange
            string symbol = "BTC/USD";

            // Act
            uint instrumentId = Globals.GetInstrumentId(symbol);
            string retrievedSymbol = Globals.GetSymbol(instrumentId);

            // Assert
            Assert.AreEqual(symbol, retrievedSymbol);
            Assert.AreNotEqual(0u, instrumentId);
        }

        [TestMethod]
        public void VenueSharp_SocketConfig_CanBeCreated()
        {
            // Act
            var config = new SocketConfig
            {
                DataPublisherAddress = "127.0.0.1",
                DataPublisherPort = 5555,
            };

            // Assert
            Assert.IsNotNull(config);
            Assert.AreEqual("127.0.0.1", config.DataPublisherAddress);
            Assert.AreEqual(5555, config.DataPublisherPort);
        }
    }
}
