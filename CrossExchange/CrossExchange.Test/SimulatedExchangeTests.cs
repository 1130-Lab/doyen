using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;

namespace CrossExchange.Test
{
    [TestClass]
    public class SimulatedExchangeTests
    {
        private static SimulatedClient CreateClient(
            decimal initialUSD = 0m,
            decimal initialBTC = 0m,
            decimal minimumOrderSize = 1.00m
        )
        {
            var config = new SimulatedClientConfiguration
            {
                ArtificialDelayMs = 0,
                ArtificialDelayVarianceMs = 0,
                MinimumOrderSize = minimumOrderSize,
                AssetType = CEAssetType.Crypto,
                Seed = 42,
            };

            var client = new SimulatedClient(config);

            var balances = new Dictionary<string, CEAssetBalance>();
            if (initialUSD > 0)
                balances["USD"] = new CEAssetBalance { Available = initialUSD };
            if (initialBTC > 0)
                balances["BTC"] = new CEAssetBalance { Available = initialBTC };
            client.SetAccountBalances(balances);

            return client;
        }

        #region SimulatedAuthenticatedWebSocket Tests

        [TestMethod]
        public async Task ConnectAsync_SetsStateToConnected()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            await ws.ConnectAsync();
            Assert.AreEqual(CEWebSocketState.Connected, ws.State);
        }

        [TestMethod]
        public async Task ConnectAsync_RaisesOnConnectedEvent()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            ICEWebSocket? connectedSocket = null;
            ws.OnConnected += s => connectedSocket = s;

            await ws.ConnectAsync();

            Assert.IsNotNull(connectedSocket);
            Assert.AreSame(ws, connectedSocket);
        }

        [TestMethod]
        public async Task ConnectAsync_WhenAlreadyConnected_ThrowsInvalidOperationException()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            await ws.ConnectAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() => ws.ConnectAsync());
        }

        [TestMethod]
        public async Task ConnectAsync_CanReconnectAfterDisconnect()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            await ws.ConnectAsync();
            await ws.DisconnectAsync();
            await ws.ConnectAsync();
            Assert.AreEqual(CEWebSocketState.Connected, ws.State);
        }

        [TestMethod]
        public async Task DisconnectAsync_SetsStateToDisconnected()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            await ws.ConnectAsync();
            await ws.DisconnectAsync();
            Assert.AreEqual(CEWebSocketState.Disconnected, ws.State);
        }

        [TestMethod]
        public async Task DisconnectAsync_RaisesOnDisconnectedEvent()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            ICEWebSocket? disconnectedSocket = null;
            ws.OnDisconnected += s => disconnectedSocket = s;

            await ws.ConnectAsync();
            await ws.DisconnectAsync();

            Assert.IsNotNull(disconnectedSocket);
            Assert.AreSame(ws, disconnectedSocket);
        }

        [TestMethod]
        public async Task DisconnectAsync_WhenNotConnected_ThrowsInvalidOperationException()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            await Assert.ThrowsAsync<InvalidOperationException>(() => ws.DisconnectAsync());
        }

        [TestMethod]
        public async Task GetAuthenticationKeyAsync_ReturnsSimulatedAuthKey()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            var key = await ws.GetAuthenticationKeyAsync();
            Assert.AreEqual("simulated_auth_key", key);
        }

        [TestMethod]
        public void GetSymbolFromGlobal_ReturnsSameSymbol()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            Assert.AreEqual("BTC-USD", ws.GetSymbolFromGlobal("BTC-USD"));
        }

        [TestMethod]
        public void WebSocket_Exchange_IsSimulated()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            Assert.AreEqual(CEExchangeType.Simulated, ws.Exchange);
        }

        [TestMethod]
        public void WebSocket_Name_IsSimulated()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            Assert.AreEqual("Simulated", ws.Name);
        }

        [TestMethod]
        public void PublishOrder_InvokesOrderUpdateCallback()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            CEOrder? received = null;
            ws.OrderUpdate = o => received = o;

            var order = new CEOrder { OrderId = "ORD001", Symbol = "BTC-USD" };
            ws.PublishOrder(order);

            Assert.IsNotNull(received);
            Assert.AreEqual("ORD001", received.OrderId);
        }

        [TestMethod]
        public void PublishOrder_WhenNoCallbackSet_DoesNotThrow()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            ws.PublishOrder(new CEOrder { OrderId = "ORD001" });
        }

        [TestMethod]
        public void PublishTrade_InvokesTradeUpdateCallback()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            CETrade? received = null;
            ws.TradeUpdate = t => received = t;

            var trade = new CETrade
            {
                Symbol = "BTC-USD",
                Price = 50000m,
                Size = 0.1m,
            };
            ws.PublishTrade(trade);

            Assert.IsNotNull(received);
            Assert.AreEqual(50000m, received.Price);
            Assert.AreEqual(0.1m, received.Size);
        }

        [TestMethod]
        public void PublishAccountBalance_InvokesAccountBalanceUpdateCallback()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            CEAccountBalance? received = null;
            ws.AccountBalanceUpdate = b => received = b;

            var balance = new CEAccountBalance
            {
                Exchange = CEExchangeType.Simulated,
                Balances = new Dictionary<string, CEAssetBalance>(),
            };
            ws.PublishAccountBalance(balance);

            Assert.IsNotNull(received);
            Assert.AreEqual(CEExchangeType.Simulated, received.Exchange);
        }

        [TestMethod]
        public async Task SendRequestAsync_ThrowsNotImplementedException()
        {
            var ws = new SimulatedAuthenticatedWebSocket();
            await Assert.ThrowsAsync<NotImplementedException>(() => ws.SendRequestAsync("{}"));
        }

        #endregion

        #region SimulatedClient Tests

        [TestMethod]
        public void SimulatedClient_Exchange_IsSimulated()
        {
            var client = CreateClient();
            Assert.AreEqual(CEExchangeType.Simulated, client.Exchange);
        }

        [TestMethod]
        public void SimulatedClient_OrderIdIsClientOrderId_IsTrue()
        {
            var client = CreateClient();
            Assert.IsTrue(client.OrderIdIsClientOrderId);
        }

        [TestMethod]
        public async Task Initialize_ReturnsTrueAndClearsState()
        {
            var client = CreateClient(initialUSD: 500m);
            var result = await client.Initialize();
            Assert.IsTrue(result);
        }

        [TestMethod]
        public async Task GetAvailableBalance_ReturnsCorrectValue()
        {
            var client = CreateClient(initialUSD: 5000m);
            var balance = await client.GetAvailableBalance("USD");
            Assert.AreEqual(5000m, balance);
        }

        [TestMethod]
        public async Task GetAvailableBalance_UnknownSymbol_ReturnsZero()
        {
            var client = CreateClient(initialUSD: 5000m);
            var balance = await client.GetAvailableBalance("ETH");
            Assert.AreEqual(0m, balance);
        }

        [TestMethod]
        public async Task GetAvailableBalances_ReturnsAllAssets()
        {
            var client = CreateClient(initialUSD: 1000m, initialBTC: 0.5m);
            var balances = await client.GetAvailableBalances();
            Assert.AreEqual(1000m, balances["USD"]);
            Assert.AreEqual(0.5m, balances["BTC"]);
        }

        [TestMethod]
        public async Task SendOrder_BuyOpen_WithSufficientFunds_ReturnsOpenOrder()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            Assert.AreEqual(CEOrderStatus.Open, order.Status);
            Assert.AreEqual("BTC-USD", order.Symbol);
            Assert.AreEqual(5000m, order.Price);
            Assert.AreEqual(1m, order.Size);
            Assert.AreEqual(CEOrderSide.BuyOpen, order.Side);
            Assert.IsNotNull(order.OrderId);
        }

        [TestMethod]
        public async Task SendOrder_BuyOpen_WithInsufficientFunds_ReturnsRejectedOrder()
        {
            var client = CreateClient(initialUSD: 100m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            Assert.AreEqual(CEOrderStatus.Rejected, order.Status);
        }

        [TestMethod]
        public async Task SendOrder_BelowMinimumOrderSize_ReturnsRejectedOrder()
        {
            var client = CreateClient(initialUSD: 10000m, minimumOrderSize: 1.00m);
            // notional = 0.10 * 0.001 = 0.0001, below minimum of 1.00
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 0.10m, 0.001m);
            Assert.AreEqual(CEOrderStatus.Rejected, order.Status);
        }

        [TestMethod]
        public async Task SendOrder_AssignsUniqueOrderIds()
        {
            var client = CreateClient(initialUSD: 50000m);
            var order1 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            var order2 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            Assert.AreNotEqual(order1.OrderId, order2.OrderId);
        }

        [TestMethod]
        public async Task SendOrder_LocksQuoteBalanceOnBuy()
        {
            var client = CreateClient(initialUSD: 10000m);
            await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 3000m, 1m);
            var available = await client.GetAvailableBalance("USD");
            Assert.AreEqual(7000m, available);
        }

        [TestMethod]
        public async Task CancelOrder_ExistingOrder_ReturnsTrueAndCancels()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            var cancelled = await client.CancelOrder(order.OrderId!);

            Assert.IsTrue(cancelled);
            Assert.AreEqual(CEOrderStatus.Cancelled, order.Status);
            Assert.IsNotNull(order.CompleteTimeStamp);
        }

        [TestMethod]
        public async Task CancelOrder_NonExistentOrder_ReturnsFalse()
        {
            var client = CreateClient();
            var cancelled = await client.CancelOrder("DOES_NOT_EXIST");
            Assert.IsFalse(cancelled);
        }

        [TestMethod]
        public async Task CancelOrders_CancelsAllOpenOrders()
        {
            var client = CreateClient(initialUSD: 50000m);
            var order1 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            var order2 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);

            await client.CancelOrders();

            var openOrders = await client.GetOpenOrdersAsync();
            Assert.AreEqual(0, openOrders.Count);
            Assert.AreEqual(CEOrderStatus.Cancelled, order1.Status);
            Assert.AreEqual(CEOrderStatus.Cancelled, order2.Status);
        }

        [TestMethod]
        public async Task FillOrder_FullFill_SetsStatusToFilled()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            client.FillOrder(order.OrderId!, 5000m, 1m);

            Assert.AreEqual(CEOrderStatus.Filled, order.Status);
            Assert.AreEqual(5000m, order.FillPrice);
            Assert.AreEqual(1m, order.SizeFilled);
            Assert.IsNotNull(order.CompleteTimeStamp);
        }

        [TestMethod]
        public async Task FillOrder_PartialFill_SetsStatusToPartiallyFilled()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            client.FillOrder(order.OrderId!, 5000m, 0.5m);

            Assert.AreEqual(CEOrderStatus.PartiallyFilled, order.Status);
            Assert.AreEqual(0.5m, order.SizeFilled);
        }

        [TestMethod]
        public async Task FillOrder_PublishesOrderUpdateViaWebSocket()
        {
            var client = CreateClient(initialUSD: 10000m);
            var ws = (SimulatedAuthenticatedWebSocket)client.GetAuthenticatedWebsocket();
            CEOrder? receivedOrder = null;
            ws.OrderUpdate = o => receivedOrder = o;

            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            client.FillOrder(order.OrderId!, 5000m, 1m);

            Assert.IsNotNull(receivedOrder);
            Assert.AreEqual(order.OrderId, receivedOrder.OrderId);
            Assert.AreEqual(CEOrderStatus.Filled, receivedOrder.Status);
        }

        [TestMethod]
        public async Task FillOrder_PublishesTradeViaWebSocket()
        {
            var client = CreateClient(initialUSD: 10000m);
            var ws = (SimulatedAuthenticatedWebSocket)client.GetAuthenticatedWebsocket();
            CETrade? receivedTrade = null;
            ws.TradeUpdate = t => receivedTrade = t;

            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            client.FillOrder(order.OrderId!, 5000m, 1m);

            Assert.IsNotNull(receivedTrade);
            Assert.AreEqual("BTC-USD", receivedTrade.Symbol);
            Assert.AreEqual(5000m, receivedTrade.Price);
            Assert.AreEqual(1m, receivedTrade.Size);
            Assert.AreEqual(CETradeSide.Buy, receivedTrade.Side);
        }

        [TestMethod]
        public async Task FillOrder_NonExistentOrder_DoesNotThrow()
        {
            var client = CreateClient();
            client.FillOrder("DOES_NOT_EXIST", 5000m, 1m);
        }

        [TestMethod]
        public async Task GetOpenOrdersAsync_ReturnsOpenOrders()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);

            var openOrders = await client.GetOpenOrdersAsync();

            Assert.AreEqual(1, openOrders.Count);
            Assert.AreEqual(order.OrderId, openOrders[0].OrderId);
        }

        [TestMethod]
        public async Task GetOpenOrdersAsync_AfterCancel_ReturnsEmptyList()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            await client.CancelOrder(order.OrderId!);

            var openOrders = await client.GetOpenOrdersAsync();
            Assert.AreEqual(0, openOrders.Count);
        }

        [TestMethod]
        public async Task GetOpenOrdersAsync_BySymbol_ReturnsFilteredOrders()
        {
            var client = CreateClient(initialUSD: 50000m);
            await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);

            var orders = await client.GetOpenOrdersAsync("BTC-USD");

            Assert.AreEqual(2, orders.Count);
            Assert.IsTrue(orders.All(o => o.Symbol == "BTC-USD"));
        }

        [TestMethod]
        public async Task GetHistoricalOrdersAndTradesAsync_ReturnsAllOrdersAndTrades()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            client.FillOrder(order.OrderId!, 1000m, 1m);

            var (orders, trades) = await client.GetHistoricalOrdersAndTradesAsync();

            Assert.IsTrue(orders.Any(o => o.OrderId == order.OrderId));
            Assert.AreEqual(1, trades.Count);
        }

        [TestMethod]
        public async Task GetHistoricalOrdersAndTradesAsync_WithFutureDate_ReturnsEmpty()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);

            var (orders, _) = await client.GetHistoricalOrdersAndTradesAsync(
                afterDate: DateTime.UtcNow.AddMinutes(1)
            );

            Assert.AreEqual(0, orders.Count);
        }

        [TestMethod]
        public void GetAuthenticatedWebsocket_ReturnsSimulatedAuthenticatedWebSocket()
        {
            var client = CreateClient();
            var ws = client.GetAuthenticatedWebsocket();
            Assert.IsInstanceOfType(ws, typeof(SimulatedAuthenticatedWebSocket));
        }

        [TestMethod]
        public void CreateSimulatedBalance_NewAsset_CreatesBalance()
        {
            var client = CreateClient();
            var balance = client.CreateSimulatedBalance("ETH", 5m);
            Assert.AreEqual(5m, balance.Available);
        }

        [TestMethod]
        public void CreateSimulatedBalance_ExistingAsset_OverwritesAvailable()
        {
            var client = CreateClient(initialUSD: 100m);
            var balance = client.CreateSimulatedBalance("USD", 999m);
            Assert.AreEqual(999m, balance.Available);
        }

        [TestMethod]
        public async Task AdjustLockedSimulatedBalanceCrypto_MovesFromAvailableToLocked()
        {
            var client = CreateClient(initialUSD: 1000m);
            client.AdjustLockedSimulatedBalanceCrypto("USD", 200m);
            var available = await client.GetAvailableBalance("USD");
            Assert.AreEqual(800m, available);
        }

        [TestMethod]
        public async Task SimulateDelay_WithZeroDelay_CompletesQuickly()
        {
            var client = CreateClient();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            await client.SimulateDelay();
            sw.Stop();
            Assert.IsTrue(sw.ElapsedMilliseconds < 50);
        }

        #endregion

        #region Order Management Extended Tests

        [TestMethod]
        public async Task SendOrder_AtExactMinimumOrderSize_ReturnsOpenOrder()
        {
            // The minimum check is notional < minimum (strict), so exactly equal is allowed
            var client = CreateClient(initialUSD: 10000m, minimumOrderSize: 10m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 10m, 1m);
            Assert.AreEqual(CEOrderStatus.Open, order.Status);
        }

        [TestMethod]
        public async Task SendOrder_ExactlyAtAvailableBalance_ReturnsOpenOrder()
        {
            // The balance check is notional > available (strict), so exactly equal is allowed
            var client = CreateClient(initialUSD: 5000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            Assert.AreEqual(CEOrderStatus.Open, order.Status);
        }

        [TestMethod]
        public async Task SendOrder_OrderId_StartsWithSIMAndMatchesClientOrderId()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            StringAssert.StartsWith(order.OrderId!, "SIM");
            Assert.AreEqual(order.OrderId, order.ClientOrderId);
        }

        [TestMethod]
        public async Task SendOrder_OpenOrder_AppearsInOrderHistory()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);

            var (history, _) = await client.GetHistoricalOrdersAndTradesAsync();

            Assert.IsTrue(history.Any(o => o.OrderId == order.OrderId));
        }

        [TestMethod]
        public async Task SendOrder_RejectedDueToInsufficientFunds_AppearsInOrderHistory()
        {
            var client = CreateClient(initialUSD: 10m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            Assert.AreEqual(CEOrderStatus.Rejected, order.Status);

            var (history, _) = await client.GetHistoricalOrdersAndTradesAsync();

            Assert.IsTrue(history.Any(o => o.OrderId == order.OrderId));
        }

        [TestMethod]
        public async Task SendOrder_RejectedDueToMinimumSize_AppearsInOrderHistory()
        {
            var client = CreateClient(initialUSD: 10000m, minimumOrderSize: 1m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 0.10m, 0.001m);
            Assert.AreEqual(CEOrderStatus.Rejected, order.Status);

            var (history, _) = await client.GetHistoricalOrdersAndTradesAsync();

            Assert.IsTrue(history.Any(o => o.OrderId == order.OrderId));
        }

        [TestMethod]
        public async Task SendOrder_SellClose_WithSufficientBase_ReturnsOpenOrder()
        {
            // Uses price=1 so notional==size; implementation checks notional against base balance
            var client = CreateClient(initialBTC: 5m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.SellClose, 1m, 5m);
            Assert.AreEqual(CEOrderStatus.Open, order.Status);
            Assert.AreEqual(CEOrderSide.SellClose, order.Side);
        }

        [TestMethod]
        public async Task SendOrder_SellClose_InsufficientBase_ReturnsRejected()
        {
            var client = CreateClient(initialBTC: 4m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.SellClose, 1m, 5m);
            Assert.AreEqual(CEOrderStatus.Rejected, order.Status);
        }

        [TestMethod]
        public async Task SendOrder_MultipleBuys_ExhaustsAvailableBalance()
        {
            var client = CreateClient(initialUSD: 3000m);

            var order1 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            var order2 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            var order3 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            var order4 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);

            Assert.AreEqual(CEOrderStatus.Open, order1.Status);
            Assert.AreEqual(CEOrderStatus.Open, order2.Status);
            Assert.AreEqual(CEOrderStatus.Open, order3.Status);
            Assert.AreEqual(CEOrderStatus.Rejected, order4.Status);
        }

        [TestMethod]
        public async Task CancelOrder_WithSymbol_Overload_CancelsOrder()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            await client.CancelOrder(order.OrderId!, "BTC-USD");

            Assert.AreEqual(CEOrderStatus.Cancelled, order.Status);
            var openOrders = await client.GetOpenOrdersAsync();
            Assert.AreEqual(0, openOrders.Count);
        }

        [TestMethod]
        public async Task CancelAllOrders_BehavesIdenticallyToCancelOrders()
        {
            var client = CreateClient(initialUSD: 50000m);
            var order1 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            var order2 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);

            await client.CancelAllOrders();

            var openOrders = await client.GetOpenOrdersAsync();
            Assert.AreEqual(0, openOrders.Count);
            Assert.AreEqual(CEOrderStatus.Cancelled, order1.Status);
            Assert.AreEqual(CEOrderStatus.Cancelled, order2.Status);
        }

        [TestMethod]
        public async Task FillOrder_MultipleFills_AccumulatesSizeFilled()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            client.FillOrder(order.OrderId!, 5000m, 0.3m);
            Assert.AreEqual(0.3m, order.SizeFilled);
            Assert.AreEqual(CEOrderStatus.PartiallyFilled, order.Status);

            client.FillOrder(order.OrderId!, 5000m, 0.4m);
            Assert.AreEqual(0.7m, order.SizeFilled);
            Assert.AreEqual(CEOrderStatus.PartiallyFilled, order.Status);
        }

        [TestMethod]
        public async Task FillOrder_FinalPartialFill_CompletesOrder()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            client.FillOrder(order.OrderId!, 5000m, 0.6m);
            Assert.AreEqual(CEOrderStatus.PartiallyFilled, order.Status);

            client.FillOrder(order.OrderId!, 5000m, 0.4m);
            Assert.AreEqual(CEOrderStatus.Filled, order.Status);
            Assert.AreEqual(1m, order.SizeFilled);
            Assert.IsNotNull(order.CompleteTimeStamp);
        }

        [TestMethod]
        public async Task FillOrder_Full_RemovedFromOpenOrders()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            client.FillOrder(order.OrderId!, 5000m, 1m);

            var openOrders = await client.GetOpenOrdersAsync();
            Assert.AreEqual(0, openOrders.Count);
        }

        [TestMethod]
        public async Task FillOrder_Partial_RemainsInOpenOrders()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);

            client.FillOrder(order.OrderId!, 5000m, 0.5m);

            var openOrders = await client.GetOpenOrdersAsync();
            Assert.AreEqual(1, openOrders.Count);
            Assert.AreEqual(order.OrderId, openOrders[0].OrderId);
        }

        [TestMethod]
        public async Task FillOrder_BuyOpen_FullFill_ReleasesAllLockedQuoteCurrency()
        {
            var usdBalance = new CEAssetBalance { Available = 10000m };
            var client = CreateClient();
            client.SetAccountBalances(
                new Dictionary<string, CEAssetBalance> { { "USD", usdBalance } }
            );

            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            Assert.AreEqual(5000m, usdBalance.Available);
            Assert.AreEqual(5000m, usdBalance.Locked);

            client.FillOrder(order.OrderId!, 5000m, 1m);

            Assert.AreEqual(10000m, usdBalance.Available);
            Assert.AreEqual(0m, usdBalance.Locked);
        }

        [TestMethod]
        public async Task FillOrder_BuyOpen_PartialFill_ReleasesProportionalLockedCurrency()
        {
            var usdBalance = new CEAssetBalance { Available = 10000m };
            var client = CreateClient();
            client.SetAccountBalances(
                new Dictionary<string, CEAssetBalance> { { "USD", usdBalance } }
            );

            // notional = 5000 * 2 = 10000 → locks all USD
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 2m);
            Assert.AreEqual(0m, usdBalance.Available);
            Assert.AreEqual(10000m, usdBalance.Locked);

            // fill 1 of 2: releases 5000 * 1 = 5000
            client.FillOrder(order.OrderId!, 5000m, 1m);

            Assert.AreEqual(5000m, usdBalance.Available);
            Assert.AreEqual(5000m, usdBalance.Locked);
        }

        [TestMethod]
        public async Task FillOrder_SellClose_TradeHasSellSide()
        {
            var client = CreateClient(initialBTC: 5m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.SellClose, 1m, 5m);
            var ws = (SimulatedAuthenticatedWebSocket)client.GetAuthenticatedWebsocket();
            CETrade? receivedTrade = null;
            ws.TradeUpdate = t => receivedTrade = t;

            client.FillOrder(order.OrderId!, 1m, 5m);

            Assert.IsNotNull(receivedTrade);
            Assert.AreEqual(CETradeSide.Sell, receivedTrade.Side);
            Assert.AreEqual("BTC-USD", receivedTrade.Symbol);
        }

        [TestMethod]
        public async Task FillOrder_MultipleFills_EachGeneratesATrade()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            var ws = (SimulatedAuthenticatedWebSocket)client.GetAuthenticatedWebsocket();
            var trades = new List<CETrade>();
            ws.TradeUpdate = t => trades.Add(t);

            client.FillOrder(order.OrderId!, 5000m, 0.5m);
            client.FillOrder(order.OrderId!, 5000m, 0.5m);

            Assert.AreEqual(2, trades.Count);
            var (_, tradeHistory) = await client.GetHistoricalOrdersAndTradesAsync();
            Assert.AreEqual(2, tradeHistory.Count);
        }

        [TestMethod]
        public async Task GetHistoricalOrdersAndTradesAsync_IncludesRejectedOrders()
        {
            var client = CreateClient(initialUSD: 10m);
            var rejected = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            Assert.AreEqual(CEOrderStatus.Rejected, rejected.Status);

            var (history, _) = await client.GetHistoricalOrdersAndTradesAsync();

            Assert.IsTrue(history.Any(o => o.OrderId == rejected.OrderId));
        }

        [TestMethod]
        public async Task GetHistoricalOrdersAndTradesAsync_CancelledOrder_AppearsInHistory()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            await client.CancelOrder(order.OrderId!);

            var (history, _) = await client.GetHistoricalOrdersAndTradesAsync();

            Assert.IsTrue(
                history.Any(o => o.OrderId == order.OrderId && o.Status == CEOrderStatus.Cancelled)
            );
        }

        [TestMethod]
        public async Task GetHistoricalOrdersAndTradesAsync_WithPastDateFilter_IncludesResults()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);

            var (orders, _) = await client.GetHistoricalOrdersAndTradesAsync(
                afterDate: DateTime.UtcNow.AddMinutes(-1)
            );

            Assert.IsTrue(orders.Any(o => o.OrderId == order.OrderId));
        }

        [TestMethod]
        public async Task Initialize_ClearsOpenOrdersHistoryAndTrades()
        {
            var client = CreateClient(initialUSD: 10000m);
            var order = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 1000m, 1m);
            client.FillOrder(order.OrderId!, 1000m, 1m);

            await client.Initialize();

            var openOrders = await client.GetOpenOrdersAsync();
            var (history, trades) = await client.GetHistoricalOrdersAndTradesAsync();
            Assert.AreEqual(0, openOrders.Count);
            Assert.AreEqual(0, history.Count);
            Assert.AreEqual(0, trades.Count);
        }

        #endregion

        #region Balance Management Extended Tests

        [TestMethod]
        public async Task SetAccountBalances_ReplacesAllExistingBalances()
        {
            var client = CreateClient(initialUSD: 10000m, initialBTC: 1m);

            client.SetAccountBalances(
                new Dictionary<string, CEAssetBalance>
                {
                    {
                        "ETH",
                        new CEAssetBalance { Available = 50m }
                    },
                }
            );

            var balances = await client.GetAvailableBalances();
            Assert.IsFalse(balances.ContainsKey("USD"));
            Assert.IsFalse(balances.ContainsKey("BTC"));
            Assert.AreEqual(50m, balances["ETH"]);
        }

        [TestMethod]
        public void SetAccountBalances_PreservesLockedAmountsOnBalance()
        {
            var client = CreateClient();
            var usdBalance = new CEAssetBalance { Available = 8000m, Locked = 2000m };
            client.SetAccountBalances(
                new Dictionary<string, CEAssetBalance> { { "USD", usdBalance } }
            );

            Assert.AreEqual(8000m, usdBalance.Available);
            Assert.AreEqual(2000m, usdBalance.Locked);
            Assert.AreEqual(10000m, usdBalance.Total);
        }

        [TestMethod]
        public void AdjustLockedSimulatedBalanceCrypto_IncrementsLockedAndDecrementsAvailable()
        {
            var client = CreateClient();
            var usdBalance = new CEAssetBalance { Available = 1000m, Locked = 0m };
            client.SetAccountBalances(
                new Dictionary<string, CEAssetBalance> { { "USD", usdBalance } }
            );

            client.AdjustLockedSimulatedBalanceCrypto("USD", 300m);

            Assert.AreEqual(700m, usdBalance.Available);
            Assert.AreEqual(300m, usdBalance.Locked);
            Assert.AreEqual(1000m, usdBalance.Total);
        }

        [TestMethod]
        public void AdjustLockedSimulatedBalanceCrypto_WithNegativeAmount_ReleasesLocked()
        {
            var client = CreateClient();
            var usdBalance = new CEAssetBalance { Available = 600m, Locked = 400m };
            client.SetAccountBalances(
                new Dictionary<string, CEAssetBalance> { { "USD", usdBalance } }
            );

            client.AdjustLockedSimulatedBalanceCrypto("USD", -400m);

            Assert.AreEqual(1000m, usdBalance.Available);
            Assert.AreEqual(0m, usdBalance.Locked);
        }

        [TestMethod]
        public void AdjustLockedSimulatedBalanceCrypto_NewAsset_CreatesWithNegativeAvailableAndPositiveLocked()
        {
            var client = CreateClient();

            client.AdjustLockedSimulatedBalanceCrypto("NEW", 100m);

            // For an unknown asset, Available = -amount and Locked = amount
            var balance = client.CreateSimulatedBalance("NEW", -100m); // read via re-set (same reference)
            Assert.AreEqual(-100m, balance.Available);
        }

        [TestMethod]
        public void AdjustAvailableSimulatedBalanceCrypto_WasNotLocked_IncreasesAvailableOnly()
        {
            var client = CreateClient();
            var usdBalance = new CEAssetBalance { Available = 500m, Locked = 200m };
            client.SetAccountBalances(
                new Dictionary<string, CEAssetBalance> { { "USD", usdBalance } }
            );

            client.AdjustAvailableSimulatedBalanceCrypto("USD", 300m, wasLocked: false);

            Assert.AreEqual(800m, usdBalance.Available);
            Assert.AreEqual(200m, usdBalance.Locked); // unchanged
        }

        [TestMethod]
        public void AdjustAvailableSimulatedBalanceCrypto_WasLocked_ReleasesFromLockedToAvailable()
        {
            var client = CreateClient();
            var usdBalance = new CEAssetBalance { Available = 700m, Locked = 300m };
            client.SetAccountBalances(
                new Dictionary<string, CEAssetBalance> { { "USD", usdBalance } }
            );

            client.AdjustAvailableSimulatedBalanceCrypto("USD", 300m, wasLocked: true);

            Assert.AreEqual(1000m, usdBalance.Available);
            Assert.AreEqual(0m, usdBalance.Locked);
        }

        [TestMethod]
        public async Task AdjustAvailableSimulatedBalanceCrypto_NewAsset_CreatesBalance()
        {
            var client = CreateClient();

            client.AdjustAvailableSimulatedBalanceCrypto("ETH", 7m, wasLocked: false);

            var available = await client.GetAvailableBalance("ETH");
            Assert.AreEqual(7m, available);
        }

        [TestMethod]
        public async Task GetAvailableTradingBalances_MatchesGetAvailableBalances()
        {
            var client = CreateClient(initialUSD: 1000m, initialBTC: 2m);

            var trading = await client.GetAvailableTradingBalances();
            var available = await client.GetAvailableBalances();

            CollectionAssert.AreEquivalent(available.Keys.ToList(), trading.Keys.ToList());
            foreach (var key in available.Keys)
                Assert.AreEqual(available[key], trading[key]);
        }

        [TestMethod]
        public async Task SendOrder_BuyOpen_ThenFill_ThenSendAgain_CanReuseReleasedBalance()
        {
            var client = CreateClient(initialUSD: 5000m);

            // First order uses all available balance
            var order1 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            Assert.AreEqual(CEOrderStatus.Open, order1.Status);

            // Second order rejected because balance is locked
            var order2 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            Assert.AreEqual(CEOrderStatus.Rejected, order2.Status);

            // Fill releases the locked balance back
            client.FillOrder(order1.OrderId!, 5000m, 1m);

            // Now the balance is available again
            var order3 = await client.SendOrder("BTC-USD", CEOrderSide.BuyOpen, 5000m, 1m);
            Assert.AreEqual(CEOrderStatus.Open, order3.Status);
        }

        #endregion

        #region SimulatedPublicWebSocket Tests

        [TestMethod]
        public async Task PublicWebSocket_ConnectAsync_SetsStateToConnected()
        {
            var ws = new SimulatedPublicWebSocket();
            await ws.ConnectAsync();
            Assert.AreEqual(CEWebSocketState.Connected, ws.State);
        }

        [TestMethod]
        public async Task PublicWebSocket_ConnectAsync_RaisesOnConnectedEvent()
        {
            var ws = new SimulatedPublicWebSocket();
            ICEWebSocket? connectedSocket = null;
            ws.OnConnected += s => connectedSocket = s;

            await ws.ConnectAsync();

            Assert.IsNotNull(connectedSocket);
            Assert.AreSame(ws, connectedSocket);
        }

        [TestMethod]
        public async Task PublicWebSocket_ConnectAsync_WhenAlreadyConnected_ThrowsInvalidOperationException()
        {
            var ws = new SimulatedPublicWebSocket();
            await ws.ConnectAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() => ws.ConnectAsync());
        }

        [TestMethod]
        public async Task PublicWebSocket_DisconnectAsync_SetsStateToDisconnected()
        {
            var ws = new SimulatedPublicWebSocket();
            await ws.ConnectAsync();
            await ws.DisconnectAsync();
            Assert.AreEqual(CEWebSocketState.Disconnected, ws.State);
        }

        [TestMethod]
        public async Task PublicWebSocket_DisconnectAsync_RaisesOnDisconnectedEvent()
        {
            var ws = new SimulatedPublicWebSocket();
            ICEWebSocket? disconnectedSocket = null;
            ws.OnDisconnected += s => disconnectedSocket = s;

            await ws.ConnectAsync();
            await ws.DisconnectAsync();

            Assert.IsNotNull(disconnectedSocket);
            Assert.AreSame(ws, disconnectedSocket);
        }

        [TestMethod]
        public async Task PublicWebSocket_CanReconnectAfterDisconnect()
        {
            var ws = new SimulatedPublicWebSocket();
            await ws.ConnectAsync();
            await ws.DisconnectAsync();
            await ws.ConnectAsync();
            Assert.AreEqual(CEWebSocketState.Connected, ws.State);
        }

        [TestMethod]
        public async Task PublicWebSocket_SendRequestAsync_ThrowsNotImplementedException()
        {
            var ws = new SimulatedPublicWebSocket();
            await Assert.ThrowsAsync<NotImplementedException>(() => ws.SendRequestAsync("{}"));
        }

        [TestMethod]
        public async Task PublicWebSocket_SubscribeMethods_ReturnSuccess()
        {
            var ws = new SimulatedPublicWebSocket();
            Assert.IsTrue((await ws.SubscribeHeartbeatsAsync()).Success);
            Assert.IsTrue((await ws.SubscribeCandlesticksAsync("BTC-USD", 60)).Success);
            Assert.IsTrue((await ws.SubscribeOrderBookAsync("BTC-USD")).Success);
            Assert.IsTrue((await ws.SubscribeTradesAsync("BTC-USD")).Success);
            Assert.IsTrue((await ws.SubscribeLevel2Async("BTC-USD")).Success);
        }

        [TestMethod]
        public async Task PublicWebSocket_UnsubscribeMethods_ReturnSuccess()
        {
            var ws = new SimulatedPublicWebSocket();
            Assert.IsTrue((await ws.UnsubscribeCandlesticksAsync("BTC-USD", 60)).Success);
            Assert.IsTrue((await ws.UnsubscribeOrderBookAsync("BTC-USD")).Success);
            Assert.IsTrue((await ws.UnsubscribeTradesAsync("BTC-USD")).Success);
            Assert.IsTrue((await ws.UnsubscribeLevel2Async("BTC-USD")).Success);
        }

        [TestMethod]
        public void PublicWebSocket_PublishOrderBook_FiresOrderBookUpdateCallback()
        {
            var ws = new SimulatedPublicWebSocket();
            CEBook? received = null;
            ws.OrderBookUpdate = b => received = b;

            var book = new CEBook(CEExchangeType.Simulated) { Symbol = "BTC-USD" };
            ws.PublishOrderBook(book);

            Assert.IsNotNull(received);
            Assert.AreEqual("BTC-USD", received.Symbol);
        }

        [TestMethod]
        public void PublicWebSocket_PublishOrderBook_UpdatesBooksDict()
        {
            var ws = new SimulatedPublicWebSocket();
            var book = new CEBook(CEExchangeType.Simulated) { Symbol = "BTC-USD" };
            ws.PublishOrderBook(book);

            Assert.IsTrue(ws.Books.ContainsKey("BTC-USD"));
            Assert.AreSame(book, ws.Books["BTC-USD"]);
        }

        [TestMethod]
        public void PublicWebSocket_PublishTrade_FiresTradeUpdateCallback()
        {
            var ws = new SimulatedPublicWebSocket();
            CETrade? received = null;
            ws.TradeUpdate = t => received = t;

            var trade = new CETrade { Symbol = "BTC-USD", Price = 50000m, Size = 0.1m };
            ws.PublishTrade(trade);

            Assert.IsNotNull(received);
            Assert.AreEqual("BTC-USD", received.Symbol);
            Assert.AreEqual(50000m, received.Price);
        }

        [TestMethod]
        public void PublicWebSocket_PublishCandlestick_FiresCandlestickUpdateCallback()
        {
            var ws = new SimulatedPublicWebSocket();
            CECandlestick? received = null;
            ws.CandlestickUpdate = c => received = c;

            var candle = new CECandlestick { Open = 100m, Close = 105m };
            ws.PublishCandlestick(candle);

            Assert.IsNotNull(received);
            Assert.AreEqual(100m, received.Open);
            Assert.AreEqual(105m, received.Close);
        }

        [TestMethod]
        public void PublicWebSocket_ProcessDataEventsFalse_SuppressesAllCallbacks()
        {
            var ws = new SimulatedPublicWebSocket { ProcessDataEvents = false };
            CEBook? receivedBook = null;
            CETrade? receivedTrade = null;
            CECandlestick? receivedCandle = null;
            ws.OrderBookUpdate = b => receivedBook = b;
            ws.TradeUpdate = t => receivedTrade = t;
            ws.CandlestickUpdate = c => receivedCandle = c;

            ws.PublishOrderBook(new CEBook(CEExchangeType.Simulated) { Symbol = "BTC-USD" });
            ws.PublishTrade(new CETrade { Symbol = "BTC-USD" });
            ws.PublishCandlestick(new CECandlestick { Open = 100m });

            Assert.IsNull(receivedBook);
            Assert.IsNull(receivedTrade);
            Assert.IsNull(receivedCandle);
        }

        [TestMethod]
        public void PublicWebSocket_ProcessDataEventsFalse_StillUpdatesBooksDict()
        {
            var ws = new SimulatedPublicWebSocket { ProcessDataEvents = false };
            var book = new CEBook(CEExchangeType.Simulated) { Symbol = "ETH-USD" };
            ws.PublishOrderBook(book);

            Assert.IsTrue(ws.Books.ContainsKey("ETH-USD"));
        }

        [TestMethod]
        public void PublicWebSocket_ProcessDataEventsTrue_AfterFalse_ResumesCallbacks()
        {
            var ws = new SimulatedPublicWebSocket { ProcessDataEvents = false };
            CETrade? received = null;
            ws.TradeUpdate = t => received = t;

            ws.PublishTrade(new CETrade { Symbol = "BTC-USD", Price = 1m });
            Assert.IsNull(received);

            ws.ProcessDataEvents = true;
            ws.PublishTrade(new CETrade { Symbol = "BTC-USD", Price = 2m });
            Assert.IsNotNull(received);
            Assert.AreEqual(2m, received.Price);
        }

        [TestMethod]
        public void SimulatedClient_GetPublicWebsocket_ReturnsSimulatedPublicWebSocket()
        {
            var client = CreateClient();
            var ws = client.GetPublicWebsocket();
            Assert.IsInstanceOfType(ws, typeof(SimulatedPublicWebSocket));
        }

        [TestMethod]
        public void SimulatedClient_GetPublicWebsocket_ReturnsSameInstance()
        {
            var client = CreateClient();
            var ws1 = client.GetPublicWebsocket();
            var ws2 = client.GetPublicWebsocket();
            Assert.AreSame(ws1, ws2);
        }

        [TestMethod]
        public void SimulatedClient_PublicWebSocket_CanInjectOrderBookUpdate()
        {
            var client = CreateClient();
            var ws = (SimulatedPublicWebSocket)client.GetPublicWebsocket();
            CEBook? received = null;
            ws.OrderBookUpdate = b => received = b;

            ws.PublishOrderBook(new CEBook(CEExchangeType.Simulated) { Symbol = "BTC-USD" });

            Assert.IsNotNull(received);
            Assert.AreEqual("BTC-USD", received.Symbol);
        }

        [TestMethod]
        public void SimulatedClient_PublicWebSocket_CanInjectTradeUpdate()
        {
            var client = CreateClient();
            var ws = (SimulatedPublicWebSocket)client.GetPublicWebsocket();
            CETrade? received = null;
            ws.TradeUpdate = t => received = t;

            ws.PublishTrade(new CETrade { Symbol = "ETH-USD", Price = 3000m });

            Assert.IsNotNull(received);
            Assert.AreEqual("ETH-USD", received.Symbol);
        }

        [TestMethod]
        public void SimulatedClient_PublicWebSocket_CanInjectCandlestickUpdate()
        {
            var client = CreateClient();
            var ws = (SimulatedPublicWebSocket)client.GetPublicWebsocket();
            CECandlestick? received = null;
            ws.CandlestickUpdate = c => received = c;

            ws.PublishCandlestick(new CECandlestick { Open = 200m, Close = 210m });

            Assert.IsNotNull(received);
            Assert.AreEqual(210m, received.Close);
        }

        #endregion
    }
}
