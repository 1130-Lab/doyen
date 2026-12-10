using System.Diagnostics;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp;

namespace VenueSharp.Tests
{
    /// <summary>
    /// Performance and stress tests for VenueSharp components
    /// </summary>
    [TestClass]
    public class PerformanceTests
    {
        [TestMethod]
        public void Globals_GetInstrumentId_Performance_1000Symbols()
        {
            // Arrange
            var symbols = Enumerable.Range(0, 1000).Select(i => $"SYMBOL{i}/USD").ToList();

            var stopwatch = Stopwatch.StartNew();

            // Act
            foreach (var symbol in symbols)
            {
                _ = Globals.GetInstrumentId(symbol);
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 100,
                $"1000 symbol registrations should complete in under 100ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void Globals_GetInstrumentId_Concurrent_Performance()
        {
            // Arrange
            var symbol = "CONCURRENT_TEST/USD";
            int threadCount = 100;
            var stopwatch = Stopwatch.StartNew();

            // Act
            Parallel.For(
                0,
                threadCount,
                i =>
                {
                    _ = Globals.GetInstrumentId(symbol);
                }
            );

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 1000,
                $"100 concurrent accesses should complete in under 1000ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void Globals_GetSymbol_Performance_1000Lookups()
        {
            // Arrange
            var symbols = Enumerable.Range(0, 1000).Select(i => $"LOOKUP{i}/USD").ToList();

            var instrumentIds = symbols.Select(s => Globals.GetInstrumentId(s)).ToList();

            var stopwatch = Stopwatch.StartNew();

            // Act
            foreach (var id in instrumentIds)
            {
                _ = Globals.GetSymbol(id);
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 50,
                $"1000 symbol lookups should complete in under 50ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void MessageSerialization_DepthOfBook_Performance_1000Messages()
        {
            // Arrange
            var msg = new DepthOfBookMsg
            {
                Exchange = 1,
                InstrumentId = 123,
                SeqId = 456,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                BidCount = 10,
                AskCount = 10,
                BidPrice = Enumerable
                    .Range(0, 10)
                    .Select(i => (ulong)(5000000000000 - i * 1000000000))
                    .ToArray(),
                BidQuantity = Enumerable
                    .Range(0, 10)
                    .Select(i => (ulong)(100000000 + i * 10000000))
                    .ToArray(),
                AskPrice = Enumerable
                    .Range(0, 10)
                    .Select(i => (ulong)(5001000000000 + i * 1000000000))
                    .ToArray(),
                AskQuantity = Enumerable
                    .Range(0, 10)
                    .Select(i => (ulong)(100000000 + i * 10000000))
                    .ToArray(),
            };

            var stopwatch = Stopwatch.StartNew();

            // Act
            for (int i = 0; i < 1000; i++)
            {
                byte[] bytes = msg.ToBytes();
                _ = DepthOfBookMsg.FromBytes(bytes);
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 100,
                $"1000 depth of book serialization/deserialization should complete in under 100ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void MessageSerialization_Trade_Performance_10000Messages()
        {
            // Arrange
            var msg = new TradeMsg
            {
                Exchange = 1,
                InstrumentId = 789,
                SeqId = 1011,
                Price = 5000000000000,
                Quantity = 100000000,
                Side = 0,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            var stopwatch = Stopwatch.StartNew();

            // Act
            for (int i = 0; i < 10000; i++)
            {
                byte[] bytes = msg.ToBytes();
                _ = TradeMsg.FromBytes(bytes);
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 500,
                $"10000 trade serialization/deserialization should complete in under 500ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void MessageHeader_Serialization_Performance_100000Messages()
        {
            // Arrange
            var header = new MessageHeader { MsgType = MessageType.OrderBook, MsgLength = 256 };

            var stopwatch = Stopwatch.StartNew();

            // Act
            for (int i = 0; i < 100000; i++)
            {
                byte[] bytes = header.ToBytes();
                _ = MessageHeader.FromBytes(bytes);
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 1000,
                $"100000 header serialization/deserialization should complete in under 1000ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void Scalar_Conversion_Performance_100000Conversions()
        {
            // Arrange
            decimal[] prices = Enumerable
                .Range(0, 1000)
                .Select(i => (decimal)(50000 + i * 0.01))
                .ToArray();

            var stopwatch = Stopwatch.StartNew();

            // Act
            for (int iteration = 0; iteration < 100; iteration++)
            {
                foreach (var price in prices)
                {
                    ulong scaled = (ulong)(price * Globals.SCALAR);
                    decimal reconstructed = (decimal)scaled / Globals.SCALAR;
                }
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 500,
                $"100000 price conversions should complete in under 500ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void DepthOfBook_LargeSpreads_Performance()
        {
            // Arrange
            var messages = Enumerable
                .Range(0, 1000)
                .Select(i => new DepthOfBookMsg
                {
                    Exchange = 1,
                    InstrumentId = (uint)i,
                    SeqId = (ulong)i,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    BidCount = 10,
                    AskCount = 10,
                    BidPrice = Enumerable
                        .Range(0, 10)
                        .Select(j => (ulong)(5000000000000 - j * 1000000000))
                        .ToArray(),
                    BidQuantity = Enumerable
                        .Range(0, 10)
                        .Select(j => (ulong)(100000000 + j * 10000000))
                        .ToArray(),
                    AskPrice = Enumerable
                        .Range(0, 10)
                        .Select(j => (ulong)(5001000000000 + j * 1000000000))
                        .ToArray(),
                    AskQuantity = Enumerable
                        .Range(0, 10)
                        .Select(j => (ulong)(100000000 + j * 10000000))
                        .ToArray(),
                })
                .ToList();

            var stopwatch = Stopwatch.StartNew();

            // Act
            foreach (var msg in messages)
            {
                byte[] bytes = msg.ToBytes();
                var deserialized = DepthOfBookMsg.FromBytes(bytes);

                // Calculate spread
                decimal spread =
                    ((decimal)deserialized.AskPrice[0] - (decimal)deserialized.BidPrice[0])
                    / Globals.SCALAR;
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 200,
                $"1000 book updates with spread calculation should complete in under 200ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void InstrumentId_ByteConversion_Performance_10000Conversions()
        {
            // Arrange
            var ids = Enumerable.Range(1, 1000).Select(i => (uint)i).ToArray();

            var stopwatch = Stopwatch.StartNew();

            // Act
            for (int iteration = 0; iteration < 10; iteration++)
            {
                foreach (var id in ids)
                {
                    byte[] bytes = Globals.GetInstrumentIdBytes(id);
                    uint reconstructed = BitConverter.ToUInt32(bytes, 0);
                }
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 100,
                $"10000 instrument ID byte conversions should complete in under 100ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }

        [TestMethod]
        public void MessageSerialization_AllTypes_Performance()
        {
            // Arrange
            var stopwatch = Stopwatch.StartNew();
            int iterationsPerType = 1000;

            // Act
            // Test all message types
            for (int i = 0; i < iterationsPerType; i++)
            {
                // Header
                var header = new MessageHeader { MsgType = MessageType.OrderBook, MsgLength = 256 };
                _ = MessageHeader.FromBytes(header.ToBytes());

                // StartSessionRequest
                var sessionReq = new StartSessionRequestMsg { Exchange = 1 };
                _ = StartSessionRequestMsg.FromBytes(sessionReq.ToBytes());

                // StartSessionResponse
                var sessionResp = new StartSessionResponseMsg { SessionId = 123, Result = 0 };
                _ = StartSessionResponseMsg.FromBytes(sessionResp.ToBytes());

                // SubscribeSymbolRequest
                var subReq = new SubscribeSymbolRequestMsg { Exchange = 1, Symbol = "BTC/USD" };
                _ = SubscribeSymbolRequestMsg.FromBytes(subReq.ToBytes());

                // SubscribeSymbolResponse
                var subResp = new SubscribeSymbolResponseMsg
                {
                    InstrumentId = 1,
                    Exchange = 1,
                    InstrumentType = InstrumentType.Cryptocurrency,
                    SubscriptionCount = 1,
                    SubscriptionResults = new byte[32],
                };
                _ = SubscribeSymbolResponseMsg.FromBytes(subResp.ToBytes());

                // BalanceUpdate
                var balanceUpdate = new BalanceUpdateMsg
                {
                    InstrumentId = 1,
                    AvailableQuantity = 10000000000,
                    LockedQuantity = 2000000000,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };
                _ = BalanceUpdateMsg.FromBytes(balanceUpdate.ToBytes());
            }

            stopwatch.Stop();

            // Assert
            Assert.IsTrue(
                stopwatch.ElapsedMilliseconds < 1000,
                $"6000 mixed message serializations should complete in under 1000ms (took {stopwatch.ElapsedMilliseconds}ms)"
            );
        }
    }

    /// <summary>
    /// Stress tests to verify system behavior under load
    /// </summary>
    [TestClass]
    public class StressTests
    {
        [TestMethod]
        public void Globals_ManySymbols_NoMemoryLeak()
        {
            // Arrange
            int symbolCount = 10000;
            long initialMemory = GC.GetTotalMemory(true);

            // Act
            for (int i = 0; i < symbolCount; i++)
            {
                string symbol = $"STRESS{i}/USD";
                uint id = Globals.GetInstrumentId(symbol);
                string retrieved = Globals.GetSymbol(id);
            }

            long finalMemory = GC.GetTotalMemory(true);
            long memoryIncrease = finalMemory - initialMemory;

            // Assert
            // Memory increase should be reasonable (less than 10MB for 10k symbols)
            Assert.IsTrue(
                memoryIncrease < 10_000_000,
                $"Memory increase should be reasonable (was {memoryIncrease / 1_000_000.0:F2}MB)"
            );
        }

        [TestMethod]
        [DoNotParallelize]
        public void Globals_ConcurrentAccess_NoDeadlock()
        {
            // Arrange
            var symbol = "DEADLOCK_TEST/USD";
            int threadCount = 30;
            int operationsPerThread = 30;
            var barrier = new Barrier(threadCount);
            var tasks = new Task[threadCount];

            // Act
            for (int i = 0; i < threadCount; i++)
            {
                tasks[i] = Task.Run(() =>
                {
                    barrier.SignalAndWait(); // Synchronize start

                    for (int i = 0; i < operationsPerThread; i++)
                    {
                        uint id = Globals.GetInstrumentId(symbol);
                        string retrieved = Globals.GetSymbol(id);
                        byte[] bytes = Globals.GetInstrumentIdBytes(id);
                    }
                });
            }

            bool completed = Task.WaitAll(tasks, TimeSpan.FromSeconds(10));

            // Assert
            Assert.IsTrue(completed, "All threads should complete without deadlock");
        }

        [TestMethod]
        public void MessageSerialization_RapidFire_NoErrors()
        {
            // Arrange
            int messageCount = 100000;
            int errors = 0;

            // Act
            Parallel.For(
                0,
                messageCount,
                i =>
                {
                    try
                    {
                        var msg = new TradeMsg
                        {
                            Exchange = 1,
                            InstrumentId = (uint)(i % 100),
                            SeqId = (ulong)i,
                            Price = 50000 * Globals.SCALAR,
                            Quantity = 1 * Globals.SCALAR,
                            Side = (i % 2 == 0) ? OrderSideType.BuyOpen : OrderSideType.SellClose,
                            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        };

                        byte[] bytes = msg.ToBytes();
                        var deserialized = TradeMsg.FromBytes(bytes);
                    }
                    catch
                    {
                        Interlocked.Increment(ref errors);
                    }
                }
            );

            // Assert
            Assert.AreEqual(0, errors, "No serialization errors should occur");
        }

        [TestMethod]
        [DoNotParallelize]
        public void Globals_SymbolLookup_NeverFails()
        {
            // Arrange
            var symbols = Enumerable.Range(0, 1000).Select(i => $"SYMBOL{i}/USD").ToList();

            var ids = symbols.Select(s => Globals.GetInstrumentId(s)).ToList();

            int lookupCount = 10000;
            int failures = 0;

            // Act
            Parallel.For(
                0,
                lookupCount,
                i =>
                {
                    try
                    {
                        var randomId = ids[i % ids.Count];
                        string symbol = Globals.GetSymbol(randomId);

                        if (string.IsNullOrEmpty(symbol))
                        {
                            Interlocked.Increment(ref failures);
                        }
                    }
                    catch
                    {
                        Interlocked.Increment(ref failures);
                    }
                }
            );

            // Assert
            Assert.AreEqual(0, failures, "All lookups should succeed");
        }

        [TestMethod]
        public void DepthOfBook_HighFrequency_NoCorruption()
        {
            // Arrange
            int updateCount = 10000;
            var updates = new DepthOfBookMsg[updateCount];

            // Act
            Parallel.For(
                0,
                updateCount,
                i =>
                {
                    updates[i] = new DepthOfBookMsg
                    {
                        Exchange = 1,
                        InstrumentId = 1,
                        SeqId = (ulong)i,
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        BidCount = 5,
                        AskCount = 5,
                        BidPrice = new ulong[10]
                        {
                            5000000000000,
                            4999000000000,
                            4998000000000,
                            4997000000000,
                            4996000000000,
                            0,
                            0,
                            0,
                            0,
                            0,
                        },
                        BidQuantity = new ulong[10]
                        {
                            100000000,
                            100000000,
                            100000000,
                            100000000,
                            100000000,
                            0,
                            0,
                            0,
                            0,
                            0,
                        },
                        AskPrice = new ulong[10]
                        {
                            5001000000000,
                            5002000000000,
                            5003000000000,
                            5004000000000,
                            5005000000000,
                            0,
                            0,
                            0,
                            0,
                            0,
                        },
                        AskQuantity = new ulong[10]
                        {
                            100000000,
                            100000000,
                            100000000,
                            100000000,
                            100000000,
                            0,
                            0,
                            0,
                            0,
                            0,
                        },
                    };

                    byte[] bytes = updates[i].ToBytes();
                    var deserialized = DepthOfBookMsg.FromBytes(bytes);
                }
            );

            // Assert - verify sequence IDs are correct
            for (int i = 0; i < updateCount; i++)
            {
                Assert.AreEqual(
                    (ulong)i,
                    updates[i].SeqId,
                    $"Sequence ID at index {i} should be {i}"
                );
            }
        }
    }
}
