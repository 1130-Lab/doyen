using CrossExchange.Models;
using CrossExchange.Models.BookCondensers;
using CrossExchange.Models.Enums;

namespace CrossExchange.Test
{
    [TestClass]
    public class CondensedBookTests
    {
        [TestMethod]
        public void AssetCondenser_CondenseAsksAndBids()
        {
            // Arrange
            decimal assetSize = 3.0m;
            var book = new CEBook(CEExchangeType.BinanceUS)
            {
                Asks = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 100,
                        Size = 1,
                        Side = CEBookLevelSide.Ask,
                    },
                    new CEBookLevel
                    {
                        Price = 100.2m,
                        Size = 1,
                        Side = CEBookLevelSide.Ask,
                    },
                    new CEBookLevel
                    {
                        Price = 100.4m,
                        Size = 1,
                        Side = CEBookLevelSide.Ask,
                    },
                    new CEBookLevel
                    {
                        Price = 100.6m,
                        Size = 1,
                        Side = CEBookLevelSide.Ask,
                    },
                    new CEBookLevel
                    {
                        Price = 101,
                        Size = 1,
                        Side = CEBookLevelSide.Ask,
                    },
                    new CEBookLevel
                    {
                        Price = 102,
                        Size = 1,
                        Side = CEBookLevelSide.Ask,
                    },
                },
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 99.6m,
                        Size = 1,
                        Side = CEBookLevelSide.Bid,
                    },
                    new CEBookLevel
                    {
                        Price = 99.2m,
                        Size = 1,
                        Side = CEBookLevelSide.Bid,
                    },
                    new CEBookLevel
                    {
                        Price = 99.1m,
                        Size = 1,
                        Side = CEBookLevelSide.Bid,
                    },
                    new CEBookLevel
                    {
                        Price = 99,
                        Size = 1,
                        Side = CEBookLevelSide.Bid,
                    },
                    new CEBookLevel
                    {
                        Price = 98,
                        Size = 1,
                        Side = CEBookLevelSide.Bid,
                    },
                    new CEBookLevel
                    {
                        Price = 97,
                        Size = 1,
                        Side = CEBookLevelSide.Bid,
                    },
                },
            };
            CEAssetSizeCondenser condenser = new CEAssetSizeCondenser(book.Asks.Count, assetSize);
            // Act
            condenser.CondenseBooks(book.Bids, book.Asks);

            // Assert
            Assert.IsNotNull(condenser);
            foreach (var level in condenser.AskLevels)
            {
                Assert.AreEqual(assetSize, level.Size);
            }
            foreach (var level in condenser.BidLevels)
            {
                Assert.AreEqual(assetSize, level.Size);
            }
        }

        [TestMethod]
        public void AssetCondenser_HandlesEmptyBidsAndAsks()
        {
            // Arrange
            decimal assetSize = 3.0m;
            var book = new CEBook(CEExchangeType.BinanceUS)
            {
                Asks = new List<CEBookLevel>(),
                Bids = new List<CEBookLevel>(),
            };
            CEAssetSizeCondenser condenser = new CEAssetSizeCondenser(book.Asks.Count, assetSize);

            // Act
            condenser.CondenseBooks(book.Bids, book.Asks);

            // Assert
            Assert.IsNotNull(condenser);
            Assert.AreEqual(0, condenser.AskLevels.Count);
            Assert.AreEqual(0, condenser.BidLevels.Count);
        }

        [TestMethod]
        public void AssetCondenser_HandlesSingleBidAndAsk()
        {
            // Arrange
            decimal assetSize = 3.0m;
            var book = new CEBook(CEExchangeType.BinanceUS)
            {
                Asks = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 100,
                        Size = 1,
                        Side = CEBookLevelSide.Ask,
                    },
                },
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 99,
                        Size = 1,
                        Side = CEBookLevelSide.Bid,
                    },
                },
            };
            CEAssetSizeCondenser condenser = new CEAssetSizeCondenser(book.Asks.Count, assetSize);

            // Act
            condenser.CondenseBooks(book.Bids, book.Asks);

            // Assert
            Assert.IsNotNull(condenser);
            Assert.AreEqual(1, condenser.AskLevels.Count);
            Assert.AreEqual(1, condenser.BidLevels.Count);
            Assert.AreEqual(1, condenser.AskLevels.First().Size);
            Assert.AreEqual(1, condenser.BidLevels.First().Size);
        }

        [TestMethod]
        public void AssetCondenser_HandlesExceedingAssetSize()
        {
            // Arrange
            decimal assetSize = 3.0m;
            var book = new CEBook(CEExchangeType.BinanceUS)
            {
                Asks = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 100,
                        Size = 2,
                        Side = CEBookLevelSide.Ask,
                    },
                    new CEBookLevel
                    {
                        Price = 101,
                        Size = 2,
                        Side = CEBookLevelSide.Ask,
                    },
                },
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 99,
                        Size = 2,
                        Side = CEBookLevelSide.Bid,
                    },
                    new CEBookLevel
                    {
                        Price = 98,
                        Size = 2,
                        Side = CEBookLevelSide.Bid,
                    },
                },
            };
            CEAssetSizeCondenser condenser = new CEAssetSizeCondenser(book.Asks.Count, assetSize);

            // Act
            condenser.CondenseBooks(book.Bids, book.Asks);

            // Assert
            Assert.IsNotNull(condenser);
            Assert.AreEqual(2, condenser.AskLevels.Count);
            Assert.AreEqual(2, condenser.BidLevels.Count);
            Assert.AreEqual(assetSize, condenser.AskLevels.First().Size);
            Assert.AreEqual(assetSize, condenser.BidLevels.First().Size);
        }

        [TestMethod]
        public void AssetCondenser_HandlesPartialAssetSize()
        {
            // Arrange
            decimal assetSize = 5.0m;
            var book = new CEBook(CEExchangeType.BinanceUS)
            {
                Asks = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 100,
                        Size = 2,
                        Side = CEBookLevelSide.Ask,
                    },
                },
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 99,
                        Size = 2,
                        Side = CEBookLevelSide.Bid,
                    },
                },
            };
            CEAssetSizeCondenser condenser = new CEAssetSizeCondenser(book.Asks.Count, assetSize);

            // Act
            condenser.CondenseBooks(book.Bids, book.Asks);

            // Assert
            Assert.IsNotNull(condenser);
            Assert.AreEqual(1, condenser.AskLevels.Count);
            Assert.AreEqual(1, condenser.BidLevels.Count);
            Assert.AreEqual(2, condenser.AskLevels.First().Size);
            Assert.AreEqual(2, condenser.BidLevels.First().Size);
        }

        [TestMethod]
        public void AssetCondenser_HandlesNullInputs()
        {
            // Arrange
            decimal assetSize = 3.0m;
            CEAssetSizeCondenser condenser = new CEAssetSizeCondenser(10, assetSize);

            // Act & Assert
        }

        [TestMethod]
        public void PriceIncrement_CondenseAsksAndBids()
        {
            // Arrange
            decimal increment = 1;
            decimal minimumNotionalLimit = 0;
            CECondensedBook condensedBook = new CECondensedBook(
                CEExchangeType.BinanceUS,
                CondensedBookType.PriceIncrement,
                increment
            );
            var book = new CEBook(CEExchangeType.BinanceUS);
            var asks = new List<CEBookLevel>
            {
                new CEBookLevel
                {
                    Price = 100,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.2m,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.4m,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.6m,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 101,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 102,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
            };
            var bids = new List<CEBookLevel>
            {
                new CEBookLevel
                {
                    Price = 99.6m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99.2m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99.1m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 98,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 97,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
            };

            foreach (var ask in asks)
            {
                book.AddOrUpdateAsk(ask.Exchange, ask.Symbol, ask.Price, ask.Size);
            }
            foreach (var bid in bids)
            {
                book.AddOrUpdateBid(bid.Exchange, bid.Symbol, bid.Price, bid.Size);
            }

            // Act
            condensedBook.CondenseBooks(book);

            // Assert
            Assert.IsNotNull(condensedBook);
            Assert.AreEqual(3, condensedBook.AskLevels.Count);
            Assert.AreEqual(3, condensedBook.BidLevels.Count);
        }

        [TestMethod]
        public void PriceIncrement_CondenseAsksAndBidsAndAppend()
        {
            // Arrange
            decimal increment = 1;
            decimal minimumNotionalLimit = 0;
            CECondensedBook condensedBook = new CECondensedBook(
                CEExchangeType.BinanceUS,
                CondensedBookType.PriceIncrement,
                increment
            );
            var book = new CEBook(CEExchangeType.BinanceUS);
            var asks = new List<CEBookLevel>
            {
                new CEBookLevel
                {
                    Price = 100,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.2m,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.4m,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.6m,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 101,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 102,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
            };
            var bids = new List<CEBookLevel>
            {
                new CEBookLevel
                {
                    Price = 99.6m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99.2m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99.1m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 98,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 97,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
            };

            foreach (var ask in asks)
            {
                book.AddOrUpdateAsk(ask.Exchange, ask.Symbol, ask.Price, ask.Size);
            }
            foreach (var bid in bids)
            {
                book.AddOrUpdateBid(bid.Exchange, bid.Symbol, bid.Price, bid.Size);
            }

            // Act
            condensedBook.CondenseBooks(book);

            // Assert
            Assert.IsNotNull(condensedBook);
            Assert.AreEqual(3, condensedBook.AskLevels.Count);
            Assert.AreEqual(3, condensedBook.BidLevels.Count);

            book.AddOrUpdateAsk(book.Exchange, book.Symbol, 101.5m, 1);
            book.AddOrUpdateBid(book.Exchange, book.Symbol, 90.1m, 1);

            condensedBook.CondenseBooks(book);

            Assert.IsNotNull(condensedBook);
            Assert.AreEqual(3, condensedBook.AskLevels.Count);
            Assert.AreEqual(4, condensedBook.BidLevels.Count);
        }

        [TestMethod]
        public void RespectMinimumNotionalLimit()
        {
            // Arrange
            decimal increment = 1;
            decimal minimumNotionalLimit = 100;
            CECondensedBook condensedBook = new CECondensedBook(
                CEExchangeType.BinanceUS,
                CondensedBookType.PriceIncrement,
                increment
            );
            var book = new CEBook(CEExchangeType.BinanceUS);
            var asks = new List<CEBookLevel>
            {
                new CEBookLevel
                {
                    Price = 100,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.2m,
                    Size = 0.5m,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.4m,
                    Size = 0.3m,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 100.6m,
                    Size = 0.01m,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 101,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
                new CEBookLevel
                {
                    Price = 102,
                    Size = 1,
                    Side = CEBookLevelSide.Ask,
                },
            };
            var bids = new List<CEBookLevel>
            {
                new CEBookLevel
                {
                    Price = 99.6m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99.2m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99.1m,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 99,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 98,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
                new CEBookLevel
                {
                    Price = 97,
                    Size = 1,
                    Side = CEBookLevelSide.Bid,
                },
            };

            foreach (var ask in asks)
            {
                book.AddOrUpdateAsk(ask.Exchange, ask.Symbol, ask.Price, ask.Size);
            }
            foreach (var bid in bids)
            {
                book.AddOrUpdateBid(bid.Exchange, bid.Symbol, bid.Price, bid.Size);
            }

            // Act
            condensedBook.CondenseBooks(book);

            // Assert
            Assert.IsNotNull(condensedBook);
            Assert.AreEqual(3, condensedBook.AskLevels.Count);
            Assert.AreEqual(1, condensedBook.BidLevels.Count);
        }

        [TestMethod]
        public void CondenseBooksByNotional_ShouldCondenseBidsAndAsksCorrectly()
        {
            // Arrange
            var book = new CEBook(CEExchangeType.BinanceUS)
            {
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel { Price = 3, Size = 12 },
                    new CEBookLevel { Price = 2, Size = 6 },
                    new CEBookLevel { Price = 1, Size = 2 },
                },
                Asks = new List<CEBookLevel>
                {
                    new CEBookLevel { Price = 4, Size = 6 },
                    new CEBookLevel { Price = 6, Size = 4 },
                    new CEBookLevel { Price = 8, Size = 3 },
                },
            };

            var condensedBook = new CECondensedBook(
                CEExchangeType.BinanceUS,
                CondensedBookType.Notional,
                24
            );

            // Act
            condensedBook.CondenseBooks(book);

            // Assert
            Assert.AreEqual(3, condensedBook.BidLevels.Count);
            Assert.AreEqual(3, condensedBook.AskLevels.Count);

            var bidLevel = condensedBook.BidLevels.First();
            var askLevel = condensedBook.AskLevels.First();

            Assert.AreEqual(24, bidLevel.Notional);
            Assert.AreEqual(24, askLevel.Notional);
        }
    }
}
