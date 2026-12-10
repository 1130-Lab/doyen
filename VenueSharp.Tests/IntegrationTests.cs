using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp;
using Drasil.VenueSharp.Utilities;

namespace VenueSharp.Tests
{
    /// <summary>
    /// Integration tests for session management and order routing
    /// These tests verify the protocol flow without actual network connections
    /// </summary>
    [TestClass]
    public class SessionManagementTests
    {
        [TestMethod]
        public void StartSessionRequest_ValidExchange_ReturnsSessionId()
        {
            // Arrange
            var request = new StartSessionRequestMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
            };

            // Act
            byte[] requestBytes = request.ToBytes();
            var deserializedRequest = StartSessionRequestMsg.FromBytes(requestBytes);

            // Assert
            Assert.AreEqual(request.Exchange, deserializedRequest.Exchange);
        }

        [TestMethod]
        public void EndSessionRequest_ValidSessionId_SendsCorrectRequest()
        {
            // Arrange
            ulong sessionId = 12345;
            var request = new EndSessionRequestMsg { SessionId = sessionId };

            // Act
            byte[] requestBytes = request.ToBytes();
            var deserializedRequest = EndSessionRequestMsg.FromBytes(requestBytes);

            // Assert
            Assert.AreEqual(sessionId, deserializedRequest.SessionId);
        }

        [TestMethod]
        public void SubscribeSymbolRequest_ValidSymbol_CreatesCorrectMessage()
        {
            // Arrange
            string symbol = "BTCUSD";
            var request = new SubscribeSymbolRequestMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                Symbol = symbol,
            };

            // Act
            byte[] requestBytes = request.ToBytes();
            var deserializedRequest = SubscribeSymbolRequestMsg.FromBytes(requestBytes);

            // Assert
            Assert.AreEqual(symbol, deserializedRequest.Symbol);
            Assert.AreEqual(request.Exchange, deserializedRequest.Exchange);
        }

        [TestMethod]
        public void UnsubscribeSymbolRequest_ValidInstrumentId_CreatesCorrectMessage()
        {
            // Arrange
            uint instrumentId = 123;
            var request = new UnsubscribeSymbolRequestMsg
            {
                InstrumentId = instrumentId,
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
            };

            // Act
            byte[] requestBytes = request.ToBytes();
            var deserializedRequest = UnsubscribeSymbolRequestMsg.FromBytes(requestBytes);

            // Assert
            Assert.AreEqual(instrumentId, deserializedRequest.InstrumentId);
            Assert.AreEqual(request.Exchange, deserializedRequest.Exchange);
        }

        [TestMethod]
        public void SessionResponse_Success_HasZeroResult()
        {
            // Arrange
            var response = new StartSessionResponseMsg
            {
                SessionId = 789,
                Result = 0, // Success
            };

            // Act
            byte[] responseBytes = response.ToBytes();
            var deserializedResponse = StartSessionResponseMsg.FromBytes(responseBytes);

            // Assert
            Assert.AreEqual(0, deserializedResponse.Result);
            Assert.AreEqual(789UL, deserializedResponse.SessionId);
        }

        [TestMethod]
        public void SessionResponse_Failure_HasNonZeroResult()
        {
            // Arrange
            var response = new StartSessionResponseMsg
            {
                SessionId = 0,
                Result = 1, // Failure
            };

            // Act
            byte[] responseBytes = response.ToBytes();
            var deserializedResponse = StartSessionResponseMsg.FromBytes(responseBytes);

            // Assert
            Assert.AreEqual(1, deserializedResponse.Result);
            Assert.AreEqual(0UL, deserializedResponse.SessionId);
        }

        [TestMethod]
        public void BalanceUpdate_ValidBalance_CreatesCorrectMessage()
        {
            // Arrange
            var msg = new BalanceUpdateMsg
            {
                InstrumentId = 1,
                AvailableQuantity = 10000000000, // 100.0 units
                LockedQuantity = 2000000000, // 20.0 units
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            // Act
            byte[] msgBytes = msg.ToBytes();
            var deserializedMsg = BalanceUpdateMsg.FromBytes(msgBytes);

            // Assert
            Assert.AreEqual(msg.InstrumentId, deserializedMsg.InstrumentId);
            Assert.AreEqual(msg.AvailableQuantity, deserializedMsg.AvailableQuantity);
            Assert.AreEqual(msg.LockedQuantity, deserializedMsg.LockedQuantity);
            Assert.AreEqual(msg.Timestamp, deserializedMsg.Timestamp);
        }

        [TestMethod]
        public void BalanceUpdate_CalculateTotalBalance_IsCorrect()
        {
            // Arrange
            var msg = new BalanceUpdateMsg
            {
                InstrumentId = 1,
                AvailableQuantity = 10000000000, // 100.0 units
                LockedQuantity = 2000000000, // 20.0 units
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            // Act
            decimal available = Globals.UnscaleValue(msg.AvailableQuantity);
            decimal locked = Globals.UnscaleValue(msg.LockedQuantity);
            decimal total = available + locked;

            // Assert
            Assert.AreEqual(100.0m, available);
            Assert.AreEqual(20.0m, locked);
            Assert.AreEqual(120.0m, total);
        }
    }

    /// <summary>
    /// Tests for order message protocol
    /// </summary>
    [TestClass]
    public class OrderProtocolTests
    {
        [TestMethod]
        public void SendOrderRequest_ValidOrder_CreatesCorrectMessage()
        {
            // Arrange
            var request = new SendOrderRequestMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                BaseQuantity = Globals.ScaleValue(1.0m), // 1.0 BTC
                QuoteQuantity = Globals.ScaleValue(100_000m), // $100,000
                OrderType = OrderType.Market,
                OrderSide = Drasil.VenueSharp.Messages.OrderSideType.BuyOpen,
                InstrumentCount = 1,
                InstrumentIds = new uint[] { 1, 0, 0, 0, 0, 0, 0, 0 }, // Fixed array of 8
            };

            // Act
            byte[] requestBytes = request.ToBytes();
            var deserializedRequest = SendOrderRequestMsg.FromBytes(requestBytes);

            // Assert
            Assert.IsNotNull(deserializedRequest);
            Assert.AreEqual(request.InstrumentCount, deserializedRequest.InstrumentCount);
            Assert.AreEqual(request.BaseQuantity, deserializedRequest.BaseQuantity);
            Assert.AreEqual(request.OrderType, deserializedRequest.OrderType);
            Assert.AreEqual(request.OrderSide, deserializedRequest.OrderSide);
        }

        [TestMethod]
        public void SendOrderResponse_Success_HasCorrectResult()
        {
            // Arrange
            var response = new SendOrderResponseMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                OrderId = 123,
                Result = 0, // Success
            };

            // Act
            byte[] responseBytes = response.ToBytes();
            var deserializedResponse = SendOrderResponseMsg.FromBytes(responseBytes);

            // Assert
            Assert.AreEqual(0, deserializedResponse.Result);
            Assert.AreEqual(123UL, deserializedResponse.OrderId);
        }

        [TestMethod]
        public void CancelOrderRequest_ValidOrderId_CreatesCorrectMessage()
        {
            // Arrange
            var request = new CancelOrderRequestMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                OrderId = 789,
            };

            // Act
            byte[] requestBytes = request.ToBytes();
            var deserializedRequest = CancelOrderRequestMsg.FromBytes(requestBytes);

            // Assert
            Assert.AreEqual(789UL, deserializedRequest.OrderId);
        }

        [TestMethod]
        public void CancelOrderResponse_Success_HasZeroResult()
        {
            // Arrange
            var response = new CancelOrderResponseMsg
            {
                OrderId = 789,
                Result = 0, // Success
            };

            // Act
            byte[] responseBytes = response.ToBytes();
            var deserializedResponse = CancelOrderResponseMsg.FromBytes(responseBytes);

            // Assert
            Assert.AreEqual(0, deserializedResponse.Result);
            Assert.AreEqual(789UL, deserializedResponse.OrderId);
        }

        [TestMethod]
        public void OrderUpdate_AllStatuses_Serialize()
        {
            // Arrange
            var statuses = new[]
            {
                CEOrderStatus.Opening,
                CEOrderStatus.Open,
                CEOrderStatus.PartiallyFilled,
                CEOrderStatus.Filled,
                CEOrderStatus.Cancelling,
                CEOrderStatus.Cancelled,
                CEOrderStatus.Rejected,
                CEOrderStatus.Expired,
            };

            foreach (var status in statuses)
            {
                var msg = new OrderMsg
                {
                    SeqId = 456,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    OrderId = 123,
                    Status = (OrderStatusType)status,
                    RemainingQuantity = 50000000,
                    FilledQuantity = 50000000,
                    FilledPrice = 50000000000,
                    Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                    InstrumentId = 1,
                    Side = OrderSideType.BuyOpen,
                    OrderQuantity = 100000000,
                    OrderPrice = 50000000000,
                };

                // Act
                byte[] bytes = msg.ToBytes();
                var deserialized = OrderMsg.FromBytes(bytes);

                // Assert
                Assert.AreEqual(
                    (OrderStatusType)status,
                    deserialized.Status,
                    $"Status {status} should serialize correctly"
                );
            }
        }

        [TestMethod]
        public void OrderUpdate_PartialFill_HasCorrectQuantity()
        {
            // Arrange
            ulong totalQuantity = 100000000; // 1.0 BTC
            ulong filledQuantity = 50000000; // 0.5 BTC
            ulong remainingQuantity = 50000000; // 0.5 BTC

            var msg = new OrderMsg
            {
                SeqId = 111,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                OrderId = 999,
                Status = (OrderStatusType)CEOrderStatus.PartiallyFilled,
                RemainingQuantity = remainingQuantity,
                FilledQuantity = filledQuantity,
                FilledPrice = 0,
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                InstrumentId = 1,
                Side = OrderSideType.BuyOpen,
                OrderQuantity = totalQuantity,
                OrderPrice = 50000000000,
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = OrderMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(filledQuantity, deserialized.FilledQuantity);
            Assert.AreEqual(remainingQuantity, deserialized.RemainingQuantity);
            Assert.AreEqual((OrderStatusType)CEOrderStatus.PartiallyFilled, deserialized.Status);
        }

        [TestMethod]
        public void OrderUpdate_SequenceIds_AreUnique()
        {
            // Arrange
            var seqIds = new HashSet<ulong>();
            int messageCount = 100;

            for (ulong i = 1; i <= (ulong)messageCount; i++)
            {
                var msg = new OrderMsg
                {
                    SeqId = i,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    OrderId = 1,
                    Status = (OrderStatusType)CEOrderStatus.Open,
                    RemainingQuantity = 100000000,
                    FilledQuantity = 0,
                    FilledPrice = 0,
                    Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                    InstrumentId = 1,
                    Side = OrderSideType.BuyOpen,
                    OrderQuantity = 100000000,
                    OrderPrice = 50000000000,
                };

                seqIds.Add(msg.SeqId);
            }

            // Assert
            Assert.AreEqual(messageCount, seqIds.Count, "All sequence IDs should be unique");
        }
    }

    /// <summary>
    /// Tests for market data message handling
    /// </summary>
    [TestClass]
    public class MarketDataTests
    {
        [TestMethod]
        public void DepthOfBook_BidAskSpread_IsPositive()
        {
            // Arrange
            ulong bestBid = Globals.ScaleValue(49990m); // $49,990
            ulong bestAsk = Globals.ScaleValue(50000m); // $50,000

            var msg = new DepthOfBookMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                InstrumentId = 1,
                SeqId = 1,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                BidCount = 1,
                AskCount = 1,
                BidPrice = new ulong[10] { bestBid, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                BidQuantity = new ulong[10] { Globals.ScaleValue(1.0m), 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                AskPrice = new ulong[10] { bestAsk, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                AskQuantity = new ulong[10] { Globals.ScaleValue(1.0m), 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            };

            // Act
            decimal spread = Globals.UnscaleValue(msg.AskPrice[0]) - Globals.UnscaleValue(msg.BidPrice[0]);

            // Assert
            Assert.IsTrue(spread > 0, "Spread should be positive");
            Assert.AreEqual(10m, spread, "Spread should be $10");
        }

        [TestMethod]
        public void Trade_BuyAndSell_HaveDifferentSides()
        {
            // Arrange
            var buyTrade = new TradeMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.Coinbase],
                InstrumentId = 1,
                SeqId = 1,
                Price = Globals.ScaleValue(50000m),
                Quantity = Globals.ScaleValue(1.0m),
                Side = OrderSideType.BuyOpen,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            var sellTrade = new TradeMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.Coinbase],
                InstrumentId = 1,
                SeqId = 2,
                Price = Globals.ScaleValue(50000m),
                Quantity = Globals.ScaleValue(1.0m),
                Side = OrderSideType.SellClose,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            // Assert
            Assert.AreNotEqual(buyTrade.Side, sellTrade.Side);
            Assert.AreEqual(OrderSideType.BuyOpen, buyTrade.Side);
            Assert.AreEqual(OrderSideType.SellClose, sellTrade.Side);
        }

        [TestMethod]
        public void Trade_Timestamp_IsReasonable()
        {
            // Arrange
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var msg = new TradeMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.Kraken],
                InstrumentId = 1,
                SeqId = 1,
                Price = Globals.ScaleValue(50000m),
                Quantity = Globals.ScaleValue(1.0m),
                Side = OrderSideType.BuyOpen,
                Timestamp = now,
            };

            // Assert
            Assert.IsTrue(msg.Timestamp > 0, "Timestamp should be positive");
            Assert.IsTrue(
                msg.Timestamp <= now + 1000,
                "Timestamp should be reasonably close to now"
            );
        }

        [TestMethod]
        public void DepthOfBook_Levels_AreSorted()
        {
            // Arrange - Bids should be descending, Asks should be ascending
            var msg = new DepthOfBookMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                InstrumentId = 1,
                SeqId = 1,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                BidCount = 5,
                AskCount = 5,
                BidPrice = new ulong[10]
                {
                    Globals.ScaleValue(5000m),
                    Globals.ScaleValue(4999m),
                    Globals.ScaleValue(4998m),
                    Globals.ScaleValue(4997m),
                    Globals.ScaleValue(4996m),
                    0,
                    0,
                    0,
                    0,
                    0,
                },
                BidQuantity = new ulong[10]
                {
                    Globals.ScaleValue(1.0m),
                    Globals.ScaleValue(1.0m),
                    Globals.ScaleValue(1.0m),
                    Globals.ScaleValue(1.0m),
                    Globals.ScaleValue(1.0m),
                    0,
                    0,
                    0,
                    0,
                    0,
                },
                AskPrice = new ulong[10]
                {
                    Globals.ScaleValue(5001m),
                    Globals.ScaleValue(5002m),
                    Globals.ScaleValue(5003m),
                    Globals.ScaleValue(5004m),
                    Globals.ScaleValue(5005m),
                    0,
                    0,
                    0,
                    0,
                    0,
                },
                AskQuantity = new ulong[10]
                {
                    Globals.ScaleValue(1.0m),
                    Globals.ScaleValue(1.0m),
                    Globals.ScaleValue(1.0m),
                    Globals.ScaleValue(1.0m),
                    Globals.ScaleValue(1.0m),
                    0,
                    0,
                    0,
                    0,
                    0,
                },
            };

            // Act & Assert - Verify bids are descending
            for (int i = 0; i < msg.BidCount - 1; i++)
            {
                Assert.IsTrue(
                    msg.BidPrice[i] > msg.BidPrice[i + 1],
                    $"Bid level {i} should be higher than {i + 1}"
                );
            }

            // Verify asks are ascending
            for (int i = 0; i < msg.AskCount - 1; i++)
            {
                Assert.IsTrue(
                    msg.AskPrice[i] < msg.AskPrice[i + 1],
                    $"Ask level {i} should be lower than {i + 1}"
                );
            }
        }

        [TestMethod]
        public void DepthOfBook_SequenceIds_Increment()
        {
            // Simulate sequence of book updates
            ulong currentSeqId = 0;

            for (int i = 0; i < 10; i++)
            {
                currentSeqId++;

                var msg = new DepthOfBookMsg
                {
                    Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                    InstrumentId = 1,
                    SeqId = currentSeqId,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    BidCount = 1,
                    AskCount = 1,
                    BidPrice = new ulong[10] { Globals.ScaleValue(5000m), 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                    BidQuantity = new ulong[10] { Globals.ScaleValue(1.0m), 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                    AskPrice = new ulong[10] { Globals.ScaleValue(5001m), 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                    AskQuantity = new ulong[10] { Globals.ScaleValue(1.0m), 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                };

                Assert.AreEqual((ulong)(i + 1), msg.SeqId);
            }
        }
    }

    /// <summary>
    /// Tests for OrderBookUtilities UpdateLevel function
    /// </summary>
    [TestClass]
    public class OrderBookUtilitiesTests
    {
        [TestMethod]
        public void UpdateLevel_InsertFirstBid_Works()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;

            // Act
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 100, isBid: true);

            // Assert
            Assert.AreEqual(1, count);
            Assert.AreEqual(5000UL, prices[0]);
            Assert.AreEqual(100UL, qtys[0]);
        }

        [TestMethod]
        public void UpdateLevel_InsertFirstAsk_Works()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;

            // Act
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 100, isBid: false);

            // Assert
            Assert.AreEqual(1, count);
            Assert.AreEqual(5000UL, prices[0]);
            Assert.AreEqual(100UL, qtys[0]);
        }

        [TestMethod]
        public void UpdateLevel_BidsDescending_Works()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;

            // Act - insert in non-sorted order
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 100, isBid: true);
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5010, 200, isBid: true);
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 4990, 150, isBid: true);

            // Assert - should be sorted descending
            Assert.AreEqual(3, count);
            Assert.AreEqual(5010UL, prices[0]);
            Assert.AreEqual(5000UL, prices[1]);
            Assert.AreEqual(4990UL, prices[2]);
        }

        [TestMethod]
        public void UpdateLevel_AsksAscending_Works()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;

            // Act - insert in non-sorted order
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 100, isBid: false);
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 4990, 200, isBid: false);
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5010, 150, isBid: false);

            // Assert - should be sorted ascending
            Assert.AreEqual(3, count);
            Assert.AreEqual(4990UL, prices[0]);
            Assert.AreEqual(5000UL, prices[1]);
            Assert.AreEqual(5010UL, prices[2]);
        }

        [TestMethod]
        public void UpdateLevel_UpdateExisting_Works()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 100, isBid: true);

            // Act
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 200, isBid: true);

            // Assert
            Assert.AreEqual(1, count);
            Assert.AreEqual(5000UL, prices[0]);
            Assert.AreEqual(200UL, qtys[0], "Quantity should be updated");
        }

        [TestMethod]
        public void UpdateLevel_DeleteLevel_Works()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5010, 100, isBid: true);
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 200, isBid: true);
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 4990, 150, isBid: true);

            // Act - delete middle level
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 0, isBid: true);

            // Assert
            Assert.AreEqual(2, count);
            Assert.AreEqual(5010UL, prices[0]);
            Assert.AreEqual(4990UL, prices[1]);
            Assert.AreEqual(0UL, prices[2], "Deleted entry should be cleared");
        }

        [TestMethod]
        public void UpdateLevel_MaxCapacity_DropsWorst()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;

            // Fill to capacity
            for (int i = 0; i < 10; i++)
            {
                OrderBookUtilities.UpdateLevel(
                    prices,
                    qtys,
                    ref count,
                    (ulong)(5000 + i * 10),
                    100,
                    isBid: false
                );
            }

            // Act - insert better price (should push out worst)
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 4990, 100, isBid: false);

            // Assert
            Assert.AreEqual(10, count);
            Assert.AreEqual(4990UL, prices[0], "New best should be first");
            Assert.AreEqual(5080UL, prices[9], "Last level should be 5080, 5090 pushed out");
        }

        [TestMethod]
        public void UpdateLevel_MaxCapacity_IgnoresWorse()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;

            // Fill to capacity (bids descending)
            for (int i = 0; i < 10; i++)
            {
                OrderBookUtilities.UpdateLevel(
                    prices,
                    qtys,
                    ref count,
                    (ulong)(5000 - i * 10),
                    100,
                    isBid: true
                );
            }

            // Act - try to insert worse price (should be ignored)
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 4800, 100, isBid: true);

            // Assert
            Assert.AreEqual(10, count);
            Assert.AreEqual(5000UL, prices[0]);
            Assert.AreEqual(4910UL, prices[9]);
        }

        [TestMethod]
        public void UpdateLevel_DeleteNonExistent_NoEffect()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 100, isBid: true);

            // Act
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5010, 0, isBid: true);

            // Assert
            Assert.AreEqual(1, count, "Count should not change");
            Assert.AreEqual(5000UL, prices[0]);
        }

        [TestMethod]
        public void UpdateLevel_EmptyBook_DeleteIsNoOp()
        {
            // Arrange
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;

            // Act
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 0, isBid: true);

            // Assert
            Assert.AreEqual(0, count);
        }

        [TestMethod]
        public void UpdateLevel_NullArrays_NoThrow()
        {
            // Arrange
            byte count = 0;

            // Act & Assert - should not throw
            OrderBookUtilities.UpdateLevel(null, null, ref count, 5000, 100, isBid: true);
            Assert.AreEqual(0, count);
        }

        [TestMethod]
        public void UpdateLevel_ComplexScenario_Works()
        {
            // Arrange - simulate real order book operations
            ulong[] prices = new ulong[10];
            ulong[] qtys = new ulong[10];
            byte count = 0;

            // Act - build book
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 100, isBid: true);
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5010, 200, isBid: true);
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 4990, 150, isBid: true);

            // Update existing
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5000, 300, isBid: true);

            // Delete one
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 4990, 0, isBid: true);

            // Add new
            OrderBookUtilities.UpdateLevel(prices, qtys, ref count, 5020, 250, isBid: true);

            // Assert
            Assert.AreEqual(3, count);
            Assert.AreEqual(5020UL, prices[0]);
            Assert.AreEqual(250UL, qtys[0]);
            Assert.AreEqual(5010UL, prices[1]);
            Assert.AreEqual(200UL, qtys[1]);
            Assert.AreEqual(5000UL, prices[2]);
            Assert.AreEqual(300UL, qtys[2], "Should have updated quantity");
        }
    }
}
