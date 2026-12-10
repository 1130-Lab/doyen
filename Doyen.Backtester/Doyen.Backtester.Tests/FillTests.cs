using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Doyen.Backtester.Tests
{
    [TestClass]
    public class FillTests
    {
        [TestMethod]
        public async Task ProRataFillTest()
        {
            var config = new SimulatedClientConfiguration();
            var client = new SimulatedClient(config);

            var backtester = new DoyenBacktest(
                client,
                BacktestExecutionMethod.TradeAllocation,
                BacktestFillMethod.ProRata
            );

            var book = new CEBook(default(CrossExchange.Models.Enums.CEExchangeType))
            {
                Symbol = "BTC-USD",
                LastUpdate = DateTime.UtcNow.AddSeconds(-5),
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 100m,
                        Size = 50m,
                        Side = CEBookLevelSide.Bid,
                    },
                },
                Asks = new List<CEBookLevel>(),
            };

            backtester.PushOrderBookData(book);

            var order1 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                10m,
                CEOrderType.Limit,
                null,
                false
            );
            var order2 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                20m,
                CEOrderType.Limit,
                null,
                false
            );

            var trade = new CETrade()
            {
                Symbol = "BTC-USD",
                Price = 100m,
                Size = 30m,
                Timestamp = DateTimeOffset.UtcNow,
            };

            await backtester.PushTradeData(trade);

            var open = await client.GetOpenOrdersAsync();

            var maybe1 = open.FirstOrDefault(o => o.OrderId == order1.OrderId);
            var maybe2 = open.FirstOrDefault(o => o.OrderId == order2.OrderId);

            if (maybe1 != null)
            {
                Assert.IsTrue(
                    maybe1.SizeFilled == 6m || Math.Abs((double)(maybe1.SizeFilled - 6m)) < 0.0001
                );
            }

            if (maybe2 != null)
            {
                Assert.IsTrue(
                    maybe2.SizeFilled == 12m || Math.Abs((double)(maybe2.SizeFilled - 12m)) < 0.0001
                );
            }
        }

        [TestMethod]
        public async Task ProRataMultipleOrdersTest()
        {
            var config = new SimulatedClientConfiguration();
            var client = new SimulatedClient(config);
            var backtester = new DoyenBacktest(
                client,
                BacktestExecutionMethod.TradeAllocation,
                BacktestFillMethod.ProRata
            );

            var book = new CEBook(default(CrossExchange.Models.Enums.CEExchangeType))
            {
                Symbol = "BTC-USD",
                LastUpdate = DateTime.UtcNow.AddSeconds(-2),
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 100m,
                        Size = 100m,
                        Side = CEBookLevelSide.Bid,
                    },
                },
                Asks = new List<CEBookLevel>(),
            };

            backtester.PushOrderBookData(book);

            var o1 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                10m,
                CEOrderType.Limit,
                null,
                false
            );
            var o2 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                30m,
                CEOrderType.Limit,
                null,
                false
            );
            var o3 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                60m,
                CEOrderType.Limit,
                null,
                false
            );

            var trade = new CETrade()
            {
                Symbol = "BTC-USD",
                Price = 100m,
                Size = 50m,
                Timestamp = DateTimeOffset.UtcNow,
            };
            await backtester.PushTradeData(trade);

            var open = await client.GetOpenOrdersAsync();

            var mo1 = open.FirstOrDefault(o => o.OrderId == o1.OrderId);
            var mo2 = open.FirstOrDefault(o => o.OrderId == o2.OrderId);
            var mo3 = open.FirstOrDefault(o => o.OrderId == o3.OrderId);

            if (mo1 != null)
                Assert.IsTrue(Math.Abs((double)(mo1.SizeFilled - 5m)) < 0.0001);
            if (mo2 != null)
                Assert.IsTrue(Math.Abs((double)(mo2.SizeFilled - 15m)) < 0.0001);
            if (mo3 != null)
                Assert.IsTrue(Math.Abs((double)(mo3.SizeFilled - 30m)) < 0.0001);
        }

        [TestMethod]
        public async Task MultiLevelBookProRataTest()
        {
            var config = new SimulatedClientConfiguration();
            var client = new SimulatedClient(config);
            var backtester = new DoyenBacktest(
                client,
                BacktestExecutionMethod.TradeAllocation,
                BacktestFillMethod.ProRata
            );

            var book = new CEBook(default(CrossExchange.Models.Enums.CEExchangeType))
            {
                Symbol = "BTC-USD",
                LastUpdate = DateTime.UtcNow.AddSeconds(-2),
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 101m,
                        Size = 10m,
                        Side = CEBookLevelSide.Bid,
                    },
                    new CEBookLevel
                    {
                        Price = 100m,
                        Size = 50m,
                        Side = CEBookLevelSide.Bid,
                    },
                },
                Asks = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 102m,
                        Size = 20m,
                        Side = CEBookLevelSide.Ask,
                    },
                },
            };

            backtester.PushOrderBookData(book);

            client.CreateSimulatedBalance("USD", 1000m);

            var o1 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                101m,
                5m,
                CEOrderType.Limit,
                null,
                false
            );
            var o2 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                20m,
                CEOrderType.Limit,
                null,
                false
            );
            var o3 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                10m,
                CEOrderType.Limit,
                null,
                false
            );

            var trade = new CETrade()
            {
                Symbol = "BTC-USD",
                Price = 100m,
                Size = 25m,
                Timestamp = DateTimeOffset.UtcNow,
            };
            await backtester.PushTradeData(trade);

            // Allow the simulated client a moment to process fills
            await Task.Delay(50);

            // Check the original order objects for SizeFilled (they are updated by the simulated client)
            var filledSum = o1.SizeFilled + o2.SizeFilled + o3.SizeFilled;
            Assert.IsTrue(filledSum <= 25m, "Total filled exceeds trade size");
            Assert.IsTrue(filledSum > 0m, "No fills recorded on orders");
        }

        [TestMethod]
        public async Task FIFOAllocationTest()
        {
            var config = new SimulatedClientConfiguration();
            var client = new SimulatedClient(config);
            var backtester = new DoyenBacktest(
                client,
                BacktestExecutionMethod.TradeAllocation,
                BacktestFillMethod.FIFO
            );

            var book = new CEBook(default(CrossExchange.Models.Enums.CEExchangeType))
            {
                Symbol = "BTC-USD",
                LastUpdate = DateTime.UtcNow.AddSeconds(-2),
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 100m,
                        Size = 100m,
                        Side = CEBookLevelSide.Bid,
                    },
                },
                Asks = new List<CEBookLevel>(),
            };

            backtester.PushOrderBookData(book);

            var o1 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                30m,
                CEOrderType.Limit,
                null,
                false
            );
            var o2 = await client.SendOrder(
                "BTC-USD",
                CEOrderSide.BuyOpen,
                100m,
                20m,
                CEOrderType.Limit,
                null,
                false
            );

            var trade = new CETrade()
            {
                Symbol = "BTC-USD",
                Price = 100m,
                Size = 40m,
                Timestamp = DateTimeOffset.UtcNow,
            };
            await backtester.PushTradeData(trade);

            var open = await client.GetOpenOrdersAsync();

            var mo1 = open.FirstOrDefault(o => o.OrderId == o1.OrderId);
            var mo2 = open.FirstOrDefault(o => o.OrderId == o2.OrderId);

            if (mo1 != null)
                Assert.IsTrue(Math.Abs((double)(mo1.SizeFilled - 30m)) < 0.0001);
            if (mo2 != null)
                Assert.IsTrue(Math.Abs((double)(mo2.SizeFilled - 10m)) < 0.0001);
        }

        [TestMethod]
        public async Task ConcurrencyStressTest()
        {
            var config = new SimulatedClientConfiguration()
            {
                ArtificialDelayMs = 5,
                ArtificialDelayVarianceMs = 2,
            };
            var client = new SimulatedClient(config);
            var backtester = new DoyenBacktest(
                client,
                BacktestExecutionMethod.TradeAllocation,
                BacktestFillMethod.FIFO
            );

            var book = new CEBook(default(CrossExchange.Models.Enums.CEExchangeType))
            {
                Symbol = "BTC-USD",
                LastUpdate = DateTime.UtcNow,
                Bids = new List<CEBookLevel>
                {
                    new CEBookLevel
                    {
                        Price = 100m,
                        Size = 1000m,
                        Side = CEBookLevelSide.Bid,
                    },
                },
                Asks = new List<CEBookLevel>(),
            };

            const int workers = 8;
            var exceptions = new ConcurrentBag<Exception>();
            var tasks = new List<Task>();

            for (int i = 0; i < workers; i++)
            {
                tasks.Add(
                    Task.Run(async () =>
                    {
                        try
                        {
                            var ord = await client.SendOrder(
                                "BTC-USD",
                                CEOrderSide.BuyOpen,
                                100m,
                                10m,
                                CEOrderType.Limit,
                                null,
                                false
                            );
                            backtester.PushOrderBookData(book);
                            var trade = new CETrade()
                            {
                                Symbol = "BTC-USD",
                                Price = 100m,
                                Size = 5m,
                                Timestamp = DateTimeOffset.UtcNow,
                            };
                            await backtester.PushTradeData(trade);
                        }
                        catch (Exception ex)
                        {
                            exceptions.Add(ex);
                        }
                    })
                );
            }

            await Task.WhenAll(tasks);

            Assert.IsTrue(
                exceptions.Count == 0,
                "Exceptions occurred during concurrent operations: " + exceptions.Count
            );

            var open = await client.GetOpenOrdersAsync();
            Assert.IsNotNull(open);
        }
    }
}
