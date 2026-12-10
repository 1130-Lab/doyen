using CrossExchange.Models.Enums;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp;
using Drasil.VenueSharp.Utilities;

namespace VenueSharp.Tests
{
    /// <summary>
    /// Tests for message serialization and protocol compliance
    /// </summary>
    [TestClass]
    public class MessageProtocolTests
    {
        [TestMethod]
        public void MessageHeader_Serialization_RoundTrip()
        {
            // Arrange
            var header = new MessageHeader { MsgType = MessageType.OrderBook, MsgLength = 256 };

            // Act
            byte[] bytes = header.ToBytes();
            var deserialized = MessageHeader.FromBytes(bytes);

            // Assert
            Assert.AreEqual(header.MsgType, deserialized.MsgType);
            Assert.AreEqual(header.MsgLength, deserialized.MsgLength);
        }

        [TestMethod]
        public void MessageHeader_Size_IsCorrect()
        {
            // Arrange
            var header = new MessageHeader { MsgType = MessageType.Trade, MsgLength = 100 };

            // Act
            byte[] bytes = header.ToBytes();

            // Assert
            Assert.AreEqual(MessageHeader.Size, bytes.Length);
        }

        [TestMethod]
        public void BalanceUpdateMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new BalanceUpdateMsg
            {
                InstrumentId = 123,
                AvailableQuantity = 5000000000, // 50.0 units
                LockedQuantity = 1000000000, // 10.0 units
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = BalanceUpdateMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.InstrumentId, deserialized.InstrumentId);
            Assert.AreEqual(msg.AvailableQuantity, deserialized.AvailableQuantity);
            Assert.AreEqual(msg.LockedQuantity, deserialized.LockedQuantity);
            Assert.AreEqual(msg.Timestamp, deserialized.Timestamp);
        }

        [TestMethod]
        public void BalanceUpdateMsg_Size_IsCorrect()
        {
            // Arrange
            var msg = new BalanceUpdateMsg
            {
                InstrumentId = 1,
                AvailableQuantity = 100,
                LockedQuantity = 50,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            // Act
            byte[] bytes = msg.ToBytes();

            // Assert
            Assert.AreEqual(BalanceUpdateMsg.Size, bytes.Length);
        }

        [TestMethod]
        public void BalanceUpdateMsg_ZeroBalances_Serializes()
        {
            // Arrange
            var msg = new BalanceUpdateMsg
            {
                InstrumentId = 1,
                AvailableQuantity = 0,
                LockedQuantity = 0,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = BalanceUpdateMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(0UL, deserialized.AvailableQuantity);
            Assert.AreEqual(0UL, deserialized.LockedQuantity);
        }

        [TestMethod]
        public void DepthOfBookMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new DepthOfBookMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                InstrumentId = 123,
                SeqId = 456,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                BidCount = 5,
                AskCount = 5,
                BidPrice = new ulong[10]
                {
                    5000000000000,
                    4999000000000,
                    4998000000000,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                },
                BidQuantity = new ulong[10]
                {
                    100000000,
                    200000000,
                    150000000,
                    0,
                    0,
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
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                },
                AskQuantity = new ulong[10]
                {
                    100000000,
                    200000000,
                    150000000,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                },
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = DepthOfBookMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.Exchange, deserialized.Exchange);
            Assert.AreEqual(msg.InstrumentId, deserialized.InstrumentId);
            Assert.AreEqual(msg.SeqId, deserialized.SeqId);
            Assert.AreEqual(msg.Timestamp, deserialized.Timestamp);
            Assert.AreEqual(msg.BidCount, deserialized.BidCount);
            Assert.AreEqual(msg.AskCount, deserialized.AskCount);

            CollectionAssert.AreEqual(msg.BidPrice, deserialized.BidPrice);
            CollectionAssert.AreEqual(msg.BidQuantity, deserialized.BidQuantity);
            CollectionAssert.AreEqual(msg.AskPrice, deserialized.AskPrice);
            CollectionAssert.AreEqual(msg.AskQuantity, deserialized.AskQuantity);
        }

        [TestMethod]
        public void TradeMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new TradeMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.Coinbase],
                InstrumentId = 789,
                SeqId = 1011,
                Price = 5000000000000,
                Quantity = 100000000,
                Side = 0, // Buy
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = TradeMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.Exchange, deserialized.Exchange);
            Assert.AreEqual(msg.InstrumentId, deserialized.InstrumentId);
            Assert.AreEqual(msg.SeqId, deserialized.SeqId);
            Assert.AreEqual(msg.Price, deserialized.Price);
            Assert.AreEqual(msg.Quantity, deserialized.Quantity);
            Assert.AreEqual(msg.Side, deserialized.Side);
            Assert.AreEqual(msg.Timestamp, deserialized.Timestamp);
        }

        [TestMethod]
        public void StartSessionRequestMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new StartSessionRequestMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.Kraken],
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = StartSessionRequestMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.Exchange, deserialized.Exchange);
        }

        [TestMethod]
        public void StartSessionResponseMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new StartSessionResponseMsg { SessionId = 12345, Result = 0 };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = StartSessionResponseMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.SessionId, deserialized.SessionId);
            Assert.AreEqual(msg.Result, deserialized.Result);
        }

        [TestMethod]
        public void EndSessionRequestMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new EndSessionRequestMsg { SessionId = 54321 };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = EndSessionRequestMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.SessionId, deserialized.SessionId);
        }

        [TestMethod]
        public void EndSessionResponseMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new EndSessionResponseMsg { Result = 0 };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = EndSessionResponseMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.Result, deserialized.Result);
        }

        [TestMethod]
        public void SubscribeSymbolRequestMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new SubscribeSymbolRequestMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                Symbol = "BTC/USD",
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = SubscribeSymbolRequestMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.Exchange, deserialized.Exchange);
            Assert.AreEqual(msg.Symbol, deserialized.Symbol);
        }

        [TestMethod]
        public void SubscribeSymbolResponseMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new SubscribeSymbolResponseMsg
            {
                InstrumentId = 999,
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.Gemini],
                InstrumentType = InstrumentType.Cryptocurrency,
                SubscriptionCount = 2,
                SubscriptionResults = new byte[32] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = SubscribeSymbolResponseMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.InstrumentId, deserialized.InstrumentId);
            Assert.AreEqual(msg.Exchange, deserialized.Exchange);
            Assert.AreEqual(msg.SubscriptionCount, deserialized.SubscriptionCount);
            Assert.AreEqual(0, deserialized.SubscriptionResults[0]);
            Assert.AreEqual(0, deserialized.SubscriptionResults[1]);
        }

        [TestMethod]
        public void OrderUpdateMsg_Serialization_RoundTrip()
        {
            // Arrange
            var msg = new OrderMsg
            {
                SeqId = 888,
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                OrderId = 777,
                InstrumentId = 1,
                Side = OrderSideType.BuyOpen,
                Status = (OrderStatusType)CEOrderStatus.Open,
                OrderQuantity = 100000000,
                OrderPrice = 50000000000,
                RemainingQuantity = 50000000,
                FilledQuantity = 50000000,
                FilledPrice = 50000000000,
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = OrderMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(msg.OrderId, deserialized.OrderId);
            Assert.AreEqual(msg.Status, deserialized.Status);
            Assert.AreEqual(msg.FilledQuantity, deserialized.FilledQuantity);
            Assert.AreEqual(msg.Timestamp, deserialized.Timestamp);
            Assert.AreEqual(msg.SeqId, deserialized.SeqId);
        }

        [TestMethod]
        public void Scalar_PriceConversion_IsAccurate()
        {
            // Arrange
            decimal price = 50000.12345678m;

            // Act
            ulong scaledPrice = (ulong)(price * Globals.SCALAR);
            decimal reconstructedPrice = (decimal)scaledPrice / Globals.SCALAR;

            // Assert
            Assert.AreEqual(price, reconstructedPrice, "Price should round-trip accurately");
        }

        [TestMethod]
        public void Scalar_QuantityConversion_IsAccurate()
        {
            // Arrange
            decimal quantity = 1.23456789m;

            // Act
            ulong scaledQuantity = (ulong)(quantity * Globals.SCALAR);
            decimal reconstructedQuantity = (decimal)scaledQuantity / Globals.SCALAR;

            // Assert
            Assert.AreEqual(
                quantity,
                reconstructedQuantity,
                "Quantity should round-trip accurately"
            );
        }

        [TestMethod]
        public void MessageType_AllValuesAreDefined()
        {
            // Arrange
            var definedTypes = new[]
            {
                MessageType.Heartbeat,
                MessageType.OrderBook,
                MessageType.Trade,
                MessageType.StartSessionRequest,
                MessageType.StartSessionResponse,
                MessageType.EndSessionRequest,
                MessageType.EndSessionResponse,
                MessageType.SubscribeSymbolRequest,
                MessageType.SubscribeSymbolResponse,
                MessageType.UnsubscribeSymbolRequest,
                MessageType.UnsubscribeSymbolResponse,
                MessageType.OrderUpdate,
                MessageType.SendOrderRequest,
                MessageType.SendOrderResponse,
                MessageType.CancelOrderRequest,
                MessageType.CancelOrderResponse,
            };

            // Assert
            foreach (var type in definedTypes)
            {
                Assert.IsTrue(
                    Enum.IsDefined(typeof(MessageType), type),
                    $"MessageType.{type} should be defined"
                );
            }
        }

        [TestMethod]
        public void DepthOfBookMsg_EmptyBook_Serializes()
        {
            // Arrange
            var msg = new DepthOfBookMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                InstrumentId = 1,
                SeqId = 1,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                BidCount = 0,
                AskCount = 0,
                BidPrice = new ulong[10],
                BidQuantity = new ulong[10],
                AskPrice = new ulong[10],
                AskQuantity = new ulong[10],
            };

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = DepthOfBookMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(0, deserialized.BidCount);
            Assert.AreEqual(0, deserialized.AskCount);
        }

        [TestMethod]
        public void DepthOfBookMsg_MaxLevels_Serializes()
        {
            // Arrange
            var msg = new DepthOfBookMsg
            {
                Exchange = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS],
                InstrumentId = 1,
                SeqId = 1,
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

            // Act
            byte[] bytes = msg.ToBytes();
            var deserialized = DepthOfBookMsg.FromBytes(bytes);

            // Assert
            Assert.AreEqual(10, deserialized.BidCount);
            Assert.AreEqual(10, deserialized.AskCount);
            CollectionAssert.AreEqual(msg.BidPrice, deserialized.BidPrice);
            CollectionAssert.AreEqual(msg.AskPrice, deserialized.AskPrice);
        }
    }
}
