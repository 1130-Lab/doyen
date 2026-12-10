using Drasil.VenueSharp;

namespace VenueSharp.Tests
{
    /// <summary>
    /// Tests for the Globals static class which manages symbol/instrument ID mappings
    /// </summary>
    [TestClass]
    public class GlobalsTests
    {
        [TestInitialize]
        public void Setup()
        {
            // Note: Since Globals is static, we can't easily reset state between tests
            // In a real scenario, you might want to add a ClearAll() method for testing
        }

        [TestMethod]
        public void GetInstrumentId_NewSymbol_ReturnsUniqueId()
        {
            // Arrange
            string symbol = $"TEST/USD_{Guid.NewGuid()}";

            // Act
            uint instrumentId = Globals.GetInstrumentId(symbol);

            // Assert
            Assert.AreNotEqual(0u, instrumentId, "Instrument ID should not be zero");
        }

        [TestMethod]
        public void GetInstrumentId_SameSymbol_ReturnsSameId()
        {
            // Arrange
            string symbol = $"BTC/USD_{Guid.NewGuid()}";

            // Act
            uint id1 = Globals.GetInstrumentId(symbol);
            uint id2 = Globals.GetInstrumentId(symbol);

            // Assert
            Assert.AreEqual(id1, id2, "Same symbol should return same instrument ID");
        }

        [TestMethod]
        public void GetInstrumentId_DifferentSymbols_ReturnsDifferentIds()
        {
            // Arrange
            string symbol1 = $"BTC/USD_{Guid.NewGuid()}";
            string symbol2 = $"ETH/USD_{Guid.NewGuid()}";

            // Act
            uint id1 = Globals.GetInstrumentId(symbol1);
            uint id2 = Globals.GetInstrumentId(symbol2);

            // Assert
            Assert.AreNotEqual(
                id1,
                id2,
                "Different symbols should return different instrument IDs"
            );
        }

        [TestMethod]
        public void GetSymbol_ValidInstrumentId_ReturnsSymbol()
        {
            // Arrange
            string originalSymbol = $"ETH/USD_{Guid.NewGuid()}";
            uint instrumentId = Globals.GetInstrumentId(originalSymbol);

            // Act
            string retrievedSymbol = Globals.GetSymbol(instrumentId);

            // Assert
            Assert.AreEqual(originalSymbol, retrievedSymbol, "Should retrieve the same symbol");
        }

        [TestMethod]
        public void GetSymbol_InvalidInstrumentId_ThrowsException()
        {
            // Arrange
            uint invalidId = uint.MaxValue;

            // Act & Assert
            Assert.Throws<KeyNotFoundException>(() => Globals.GetSymbol(invalidId));
        }

        [TestMethod]
        public void GetInstrumentIdBytes_ValidId_ReturnsBytes()
        {
            // Arrange
            string symbol = $"BTC/USD_{Guid.NewGuid()}";
            uint instrumentId = Globals.GetInstrumentId(symbol);

            // Act
            byte[] bytes = Globals.GetInstrumentIdBytes(instrumentId);

            // Assert
            Assert.IsNotNull(bytes, "Bytes should not be null");
            Assert.AreEqual(4, bytes.Length, "Should return 4 bytes for uint");

            // Convert back and verify
            uint reconstructedId = BitConverter.ToUInt32(bytes, 0);
            Assert.AreEqual(instrumentId, reconstructedId, "Bytes should represent the same ID");
        }

        [TestMethod]
        public void GetInstrumentIdBytes_SameId_ReturnsSameBytes()
        {
            // Arrange
            string symbol = $"BTC/USD_{Guid.NewGuid()}";
            uint instrumentId = Globals.GetInstrumentId(symbol);

            // Act
            byte[] bytes1 = Globals.GetInstrumentIdBytes(instrumentId);
            byte[] bytes2 = Globals.GetInstrumentIdBytes(instrumentId);

            // Assert
            CollectionAssert.AreEqual(bytes1, bytes2, "Same ID should return same byte array");
        }

        [TestMethod]
        public void GetInstrumentId_ThreadSafety_MultipleThreads()
        {
            // Arrange
            string symbol = $"THREAD_TEST_{Guid.NewGuid()}";
            int threadCount = 10;
            var ids = new uint[threadCount];
            var tasks = new Task[threadCount];

            // Act
            for (int i = 0; i < threadCount; i++)
            {
                int index = i;
                tasks[i] = Task.Run(() =>
                {
                    ids[index] = Globals.GetInstrumentId(symbol);
                });
            }
            Task.WaitAll(tasks);

            // Assert
            uint firstId = ids[0];
            foreach (var id in ids)
            {
                Assert.AreEqual(
                    firstId,
                    id,
                    "All threads should get the same ID for the same symbol"
                );
            }
        }

        [TestMethod]
        public void GetInstrumentId_RoundTrip_PreservesSymbol()
        {
            // Arrange
            var testSymbols = new[] { "BTC/USD", "ETH/BTC", "XRP/EUR", "DOT/USD", "ALGO/USDT" };

            foreach (var symbol in testSymbols)
            {
                string uniqueSymbol = $"{symbol}_{Guid.NewGuid()}";

                // Act
                uint instrumentId = Globals.GetInstrumentId(uniqueSymbol);
                string retrievedSymbol = Globals.GetSymbol(instrumentId);

                // Assert
                Assert.AreEqual(
                    uniqueSymbol,
                    retrievedSymbol,
                    $"Round-trip failed for {uniqueSymbol}"
                );
            }
        }
    }
}
