using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Exchange;
using CrossExchange.Websockets;
using IBApi;
using Serilog;
using System.Collections.Concurrent;

namespace CrossExchange.Stocks.Websockets
{
    /// <summary>
    /// IBKR Authenticated WebSocket adapter that uses TWS API account/order subscriptions
    /// </summary>
    public class IBKRAuthenticatedWebSocket : CEWebSocket, ICEAuthenticatedWebSocket
    {
        public Action<CEOrder>? OrderUpdate { get; set; }
        public Action<CETrade>? TradeUpdate { get; set; }
        public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

        private IBKRClient? _client;
        private bool _isSubscribed = false;
        private ConcurrentDictionary<string, CEAccountBalance> _accountBalances = new ConcurrentDictionary<string, CEAccountBalance>();

        public IBKRAuthenticatedWebSocket() : base()
        {
        }

        public void SetClient(IBKRClient client)
        {
            _client = client;
        }

        public async Task RunAsync()
        {
            if (_client == null)
                throw new InvalidOperationException("IBKRClient not set. Call SetClient() first.");

            // Subscribe to account updates
            if (_client.Client != null && _client.Client.IsConnected())
            {
                // Request account updates
                _client.Client.reqAccountUpdates(true, _client._account ?? "");

                // Request open orders
                _client.Client.reqOpenOrders();

                // Request positions
                _client.Client.reqPositions();

                _isSubscribed = true;
                Log.Information("IBKR: Subscribed to account updates for account: {Account}", _client._account);
            }
        }

        public override async Task ConnectAsync()
        {
            if (_client == null)
                throw new InvalidOperationException("IBKRClient not set. Call SetClient() first.");

            await Task.CompletedTask;
        }

        public override async Task DisconnectAsync()
        {
            if (_isSubscribed && _client?.Client != null && _client.Client.IsConnected())
            {
                _client.Client.reqAccountUpdates(false, _client._account ?? "");
                _isSubscribed = false;
            }
            await Task.CompletedTask;
        }

        public override string GetSymbolFromGlobal(string symbol)
        {
            return symbol.ToUpperInvariant();
        }

        public Task<string> GetAuthenticationKeyAsync()
        {
            // IBKR uses the TWS API connection which is already authenticated
            // No additional authentication key needed
            return Task.FromResult("ibkr-tws-authenticated");
        }

        // Internal dispatch methods called from IBKRClient EWrapper callbacks

        internal void DispatchOrderStatus(int orderId, string status, decimal filled, decimal remaining, double avgFillPrice, long permId, int parentId, double lastFillPrice, int clientId, string whyHeld, double mktCapPrice)
        {
            // Get order from client's table
            var order = _client?.OrdersTable.Values.FirstOrDefault(o => o.OrderId == orderId.ToString());
            if (order != null)
            {
                order.SizeFilled = filled;
                order.FillPrice = (decimal)avgFillPrice;
                order.Status = MapOrderStatus(status);

                Log.Information("IBKR Auth WS: Order {OrderId} status updated to {Status}, filled {Filled}/{Size}",
                    orderId, status, filled, order.Size);

                OrderUpdate?.Invoke(order);
            }
        }

        internal void DispatchOpenOrder(int orderId, Contract contract, Order order, OrderState orderState)
        {
            var ceOrder = new CEOrder
            {
                Exchange = CEExchangeType.IBKR,
                OrderId = orderId.ToString(),
                Symbol = contract.Symbol,
                Price = (decimal)order.LmtPrice,
                Size = order.TotalQuantity,
                Side = order.Action == "BUY" ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
                Status = MapOrderStatus(orderState.Status),
                TimeStamp = DateTime.UtcNow
            };

            // Update client's order table
            if (_client != null)
            {
                _client.OrdersTable[orderId.ToString()] = ceOrder;
            }

            Log.Information("IBKR Auth WS: Open order {OrderId} for {Symbol}: {Side} {Size}@{Price}",
                orderId, contract.Symbol, order.Action, order.TotalQuantity, order.LmtPrice);

            OrderUpdate?.Invoke(ceOrder);
        }

        internal void DispatchOpenOrderEnd()
        {
            Log.Debug("IBKR Auth WS: Open orders end");
        }

        internal void DispatchExecDetails(int reqId, Contract contract, Execution execution)
        {
            var trade = new CETrade
            {
                Exchange = CEExchangeType.IBKR,
                Symbol = contract.Symbol,
                Price = (decimal)execution.Price,
                Size = execution.Shares,
                Side = execution.Side == "BOT" ? CETradeSide.Buy : CETradeSide.Sell,
                Timestamp = DateTime.Parse(execution.Time),
                ReceivedTimestamp = DateTime.UtcNow,
                OrderId = execution.OrderId.ToString()
            };

            Log.Information("IBKR Auth WS: Execution {ExecId} for {Symbol}: {Shares}@{Price}",
                execution.ExecId, contract.Symbol, execution.Shares, execution.Price);

            TradeUpdate?.Invoke(trade);
        }

        internal void DispatchCompletedOrder(Contract contract, Order order, OrderState orderState)
        {
            Log.Information("IBKR Auth WS: Completed order for {Symbol}: {Action} {Quantity}",
                contract.Symbol, order.Action, order.TotalQuantity);

            // Could trigger final order update here if needed
        }

        internal void DispatchAccountValue(string key, string value, string currency, string accountName)
        {
            if (!_accountBalances.TryGetValue(accountName, out var balance))
            {
                balance = new CEAccountBalance
                {
                    Balances = new Dictionary<string, CEAssetBalance>()
                };
                _accountBalances[accountName] = balance;
            }

            // Parse account values
            if (decimal.TryParse(value, out var decimalValue))
            {
                switch (key)
                {
                    case "CashBalance":
                    case "TotalCashValue":
                        if (!balance.Balances.ContainsKey(currency))
                        {
                            balance.Balances[currency] = new CEAssetBalance();
                        }
                        balance.Balances[currency].Available = decimalValue;
                        break;
                }

                AccountBalanceUpdate?.Invoke(balance);
            }

            Log.Debug("IBKR Auth WS: Account value {Key}: {Value} {Currency}", key, value, currency);
        }

        internal void DispatchPortfolioUpdate(Contract contract, decimal position, double marketPrice, double marketValue, double averageCost, double unrealizedPNL, double realizedPNL, string accountName)
        {
            Log.Debug("IBKR Auth WS: Portfolio {Symbol}: position {Pos}, marketPrice {Price}, unrealizedPnL {UPnL}",
                contract.Symbol, position, marketPrice, unrealizedPNL);

            // Could create a position update event if needed
        }

        internal void DispatchPosition(string account, Contract contract, decimal pos, double avgCost)
        {
            Log.Information("IBKR Auth WS: Position {Symbol}: {Pos}@{AvgCost}", contract.Symbol, pos, avgCost);

            // Could create a position event if needed
        }

        private CEOrderStatus MapOrderStatus(string status)
        {
            return status.ToUpperInvariant() switch
            {
                "PENDINGSUBMIT" => CEOrderStatus.Opening,
                "PENDINGCANCEL" => CEOrderStatus.Cancelling,
                "PRESUBMITTED" => CEOrderStatus.Opening,
                "SUBMITTED" => CEOrderStatus.Open,
                "CANCELLED" => CEOrderStatus.Cancelled,
                "FILLED" => CEOrderStatus.Filled,
                "INACTIVE" => CEOrderStatus.Unknown,
                _ => CEOrderStatus.Unknown
            };
        }
    }
}
