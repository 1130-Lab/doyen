using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Websockets;
using SchwabApiCS;
using static SchwabApiCS.Order;

namespace CrossExchange.Stocks.Exchange
{
    public class SchwabClient : ICrossExchangeClient
    {
        public CEExchangeType Exchange => CEExchangeType.Schwab;

        public CEExchange Configuration { get; set; }
        public bool OrderIdIsClientOrderId { get; protected set; } = false;
        public string? Account => _account;
        public SchwabApi.UserPreferences? Preferences => _preferences;
        public SchwabApi Api => _client!;

        internal Dictionary<string, CEOrder> OrdersTable = new Dictionary<string, CEOrder>();
        internal SemaphoreSlim OrdersLock = new SemaphoreSlim(1, 1);

        private SchwabApi? _client;
        private string? _account;
        private SchwabTokens? _tokens;

        private SchwabApi.UserPreferences? _preferences;

        private SchwabPublicWebSocket? _publicWebSocket;
        private SchwabAuthenticatedWebSocket? _authenticatedWebSocket;

        public SchwabClient()
        {
            Configuration = GetDefaultConfiguration();
        }

        public SchwabClient(CEExchange configuration)
        {
            Configuration = GetDefaultConfiguration();
            Configuration.Merge(configuration);
        }

        private CEExchange GetDefaultConfiguration()
        {
            return new CEExchange()
            {
                Name = CEExchangeType.Schwab,
                AssetType = CEAssetType.Stock,
                PairFormat = "{base}"
            };
        }

        public async Task<(List<CEOrder> orders, List<CETrade> trades)> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null) 
        {
            var orders = await GetSchwabOpenOrdersAsync();
            var ceOrders = orders.Select(t =>
                new CEOrder()
                {
                    OrderId = t.orderId.ToString(),
                    ClientOrderId = t.orderId.ToString(),
                    Price = t.price ?? 0,
                    FillPrice = t.price ?? 0,
                    Side = t.quantity > 0 ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
                    Size = t.quantity ?? 0,
                    SizeFilled = t.filledQuantity ?? 0,
                    Exchange = CEExchangeType.Schwab,
                    CompleteTimeStamp = t.closeTime,
                    Symbol = t.orderLegCollection.First().instrument.symbol,
                    Status = GetCEStatusFromSchwabStatus(Enum.Parse<Status>(t.status)),
                    TimeStamp = t.enteredTime ?? DateTime.Now,
                    Type = GetCEOrderTypeFromSchwabOrderType(Enum.Parse<OrderType>(t.orderType ?? "LIMIT"))
                }).ToList();
            if(afterDate == null)
            {
                afterDate = DateTime.Now.AddYears(-1);
            }
            var trades = _client.GetAccountTransactions(Account, afterDate.Value, DateTime.Now, SchwabApi.TransactionTypes.TRADE);
            var ceTrades = trades.Select(t =>
                new CETrade()
                {
                    Timestamp = t.time,
                    Exchange = CEExchangeType.Schwab,
                    OrderId = t.orderId.ToString(),
                    Price = t.transferItems.First().price ?? 0m,
                    Size = t.transferItems.First().amount,
                    Side = t.transferItems.First().amount > 0 ? CETradeSide.Buy : CETradeSide.Sell,
                    Symbol = t.transferItems.First().instrument.symbol
                }).ToList();
            return (ceOrders, ceTrades);
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync()
        {
            if (_client == null) throw new Exception("Client is not initialized");
            var allOrders = await GetSchwabOpenOrdersAsync();
            return allOrders.Where(t => t.status == "Open").Select(t =>
                new CEOrder()
                {
                    OrderId = t.orderId.ToString(),
                    ClientOrderId = t.orderId.ToString(),
                    Price = t.price ?? 0,
                    FillPrice = t.price ?? 0,
                    Side = t.quantity > 0 ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
                    Size = t.quantity ?? 0,
                    SizeFilled = t.filledQuantity ?? 0,
                    Exchange = CEExchangeType.Schwab,
                    CompleteTimeStamp = t.closeTime,
                    Symbol = t.orderLegCollection.First().instrument.symbol,
                    Status = GetCEStatusFromSchwabStatus(Enum.Parse<Status>(t.status)),
                    TimeStamp = t.enteredTime ?? DateTime.Now,
                    Type = GetCEOrderTypeFromSchwabOrderType(Enum.Parse<OrderType>(t.orderType ?? "LIMIT"))
                }).ToList();
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol)
        {
            var allOrders = await GetOpenOrdersAsync();
            return allOrders.Where(t => t.Symbol == symbol).ToList();
        }

        public async Task<Dictionary<string, CEQuote>> GetSymbolsAsync()
        {
            var instruments = _client.GetInstrumentsBySymbol("AAPL", SchwabApi.SearchBy.symbol_search);
            return instruments.ToDictionary(k => k.symbol, q => new CEQuote()
            {
                Exchange = CEExchangeType.Schwab,
                Ask = q.fundamental?.high52 ?? 0,
                Bid = q.fundamental?.low52 ?? 0,
                Last = q.fundamental?.marketCap ?? 0,
                Symbol = q.symbol
            });
        }

        public void LoadSchwabTokens(SchwabTokens tokens)
        {
            if(tokens == null)
            {
                throw new InvalidOperationException("Schwab tokens cannot be null.");
            }
            _tokens = tokens;
        }

        public async Task<List<string>> GetSchwabAccounts()
        {
            if (_client == null)
            {
                throw new InvalidOperationException("Schwab client is not initialized. Call Initialize() first.");
            }
            var accounts = (await _client.GetAccountsAsync(false)).Data;
            return accounts.Select(a => a.securitiesAccount.accountNumber).ToList();
        }

        /// <summary>
        /// Defaults to the first account found.
        /// </summary>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="ArgumentException"></exception>
        public async Task SetAccount()
        {
            List<string> accounts = await GetSchwabAccounts();
            if (accounts == null || accounts.Count == 0)
            {
                throw new InvalidOperationException("No Schwab accounts found. Please ensure you have valid accounts.");
            }
            _account = accounts.First();
        }

        public async Task SetAccount(string account)
        {
            List<string> accounts = await GetSchwabAccounts();
            if(accounts == null || accounts.Count == 0)
            {
                throw new InvalidOperationException("No Schwab accounts found. Please ensure you have valid accounts.");
            }
            else if(!accounts.Contains(account))
            {
                throw new ArgumentException($"Account {account} is not valid for this client. Valid accounts: {string.Join(", ", accounts)}");
            }
            _account = account;
        }

        public async Task<bool> Initialize()
        {
            try
            {
                if(_tokens == null)
                {
                    throw new InvalidOperationException("Schwab tokens must be loaded before initializing the client.");
                }
                _client = new SchwabApi(_tokens);
                var preferencesResponse =await _client.GetUserPreferencesAsync();
                if(preferencesResponse == null || preferencesResponse.Data == null)
                {
                    throw new InvalidOperationException("Failed to retrieve user preferences. Ensure your tokens are valid.");
                }
                _preferences = preferencesResponse.Data;
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<Dictionary<string, decimal>> GetAvailableBalances()
        {
            if(Account == null)
            {
                throw new InvalidOperationException("Account is not set. Please call SetAccount() first.");
            }
            if(_client == null)
            {
                throw new InvalidOperationException("Schwab client is not initialized. Call Initialize() first.");
            }
            var info = _client.GetAccount(Account, true);
            Dictionary<string, decimal> balances = new Dictionary<string, decimal>();
            if (info.securitiesAccount != null)
            {
                if (info.securitiesAccount.positions != null)
                {
                    foreach (var asset in info.securitiesAccount.positions)
                    {
                        if (asset.longQuantity > 0)
                        {
                            balances.Add(asset.instrument.symbol, asset.longQuantity);
                        }
                    }
                }
            }
            return balances;
        }


        public async Task<CEOrder> SendOrder(string symbol, CEOrderSide side, decimal price, decimal amount, CEOrderType orderType = CEOrderType.Limit, decimal? stopPrice = null, bool postOnly = false)
        {
            await OrdersLock.WaitAsync();
            try
            {
                if (Account == null)
                {
                    throw new InvalidOperationException("Account is not set. Please call SetAccount() first.");
                }
                Order.Position orderSide = Order.Position.TO_OPEN;
                if(side == CEOrderSide.BuyOpen)
                {
                    orderSide = Order.Position.TO_OPEN;
                }
                else if(side == CEOrderSide.SellClose)
                {
                    orderSide = Order.Position.TO_CLOSE;
                }
                else if(side == CEOrderSide.BuyClose)
                {
                    orderSide = Order.Position.TO_CLOSE;
                }
                else if(side == CEOrderSide.SellOpen)
                {
                    orderSide = Order.Position.TO_OPEN;
                }
                else
                {
                    throw new InvalidOperationException($"Unsupported order side: {side}");
                }
                var result = await _client.OrderSingleAsync(Account, symbol, AssetType.EQUITY, Order.OrderType.LIMIT, Order.Session.NORMAL, Order.Duration.DAY, orderSide, amount, price);
                if (result.HasError)
                {
                    throw new InvalidOperationException($"Failed to send order: {side} {symbol} {amount} @ {price}");
                }
                long? orderId = result.Data;
                var order = new CEOrder()
                {
                    Exchange = Exchange,
                    OrderId = orderId.ToString(),
                    ClientOrderId = orderId.ToString(),
                    Symbol = symbol,
                    TimeStamp = DateTime.UtcNow,
                    Status = CEOrderStatus.Opening,
                    Price = price,
                    Side = side,
                    Size = amount
                };
                OrdersTable.Add(order.OrderId!, order);
                return order;
            }
            finally
            {
                OrdersLock.Release();
            }
        }

        public async Task CancelOrder(string orderId, string baseSymbol, string quoteSymbol)
        {
            if (Account == null)
            {
                throw new InvalidOperationException("Account is not set. Please call SetAccount() first.");
            }
            await _client.OrderExecuteDeleteAsync(Account, long.Parse(orderId));
        }

        public async Task CancelOrder(string orderId, string marketSymbol)
        {
            if (Account == null)
            {
                throw new InvalidOperationException("Account is not set. Please call SetAccount() first.");
            }
            await _client.OrderExecuteDeleteAsync(Account, long.Parse(orderId));
        }

        public async Task CancelOrder(string orderId)
        {
            if (Account == null)
            {
                throw new InvalidOperationException("Account is not set. Please call SetAccount() first.");
            }
            await _client.OrderExecuteDeleteAsync(Account, long.Parse(orderId));
        }

        public async Task<List<Order>> GetSchwabOpenOrdersAsync()
        {
            var openOrders = await _client.GetOrdersAsync(DateTime.Now.AddYears(-1), DateTime.Now, Order.Status.NEW);
            return openOrders.Data.ToList();
        }

        public async Task CancelAllOrders()
        {
            var data = await GetSchwabOpenOrdersAsync();
            foreach (var order in data)
            {
                await CancelOrder(order.orderId.ToString());
            }
        }

        public ICEPublicWebSocket GetPublicWebsocket() 
        {
            if(_publicWebSocket == null)
            {
                _publicWebSocket = new SchwabPublicWebSocket(Configuration, this);
            }
            return _publicWebSocket;
        }

        public ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
        {
            if(_authenticatedWebSocket == null)
            {
                if(_publicWebSocket == null) throw new InvalidOperationException("Public websocket must be initialized before authenticated websocket.");
                _authenticatedWebSocket = new SchwabAuthenticatedWebSocket(Configuration, this, _publicWebSocket.Streamer);
            }
            return _authenticatedWebSocket;
        }

        private CEOrderType GetCEOrderTypeFromSchwabOrderType(OrderType type)
        {
            switch (type)
            {
                case OrderType.LIMIT:
                    return CEOrderType.Limit;
                case OrderType.STOP:
                    return CEOrderType.Stop;
                case OrderType.STOP_LIMIT:
                    return CEOrderType.StopLimit;
                case OrderType.MARKET:
                    return CEOrderType.Market;
                default:
                    return CEOrderType.Unknown;
            }
        }

        private CEOrderStatus GetCEStatusFromSchwabStatus(Status status)
        {
            switch (status)
            {
                case Status.PENDING_ACKNOWLEDGEMENT:
                case Status.PENDING_ACTIVATION:
                case Status.QUEUED:
                case Status.ACCEPTED:
                    return CEOrderStatus.Opening;
                case Status.WORKING:
                case Status.NEW:
                    return CEOrderStatus.Open;
                case Status.FILLED:
                    return CEOrderStatus.Filled;
                case Status.PENDING_CANCEL:
                    return CEOrderStatus.Cancelling;
                case Status.CANCELED:
                    return CEOrderStatus.Cancelled;
                case Status.REJECTED:
                    return CEOrderStatus.Rejected;
                case Status.EXPIRED:
                    return CEOrderStatus.Expired;
                default:
                    return CEOrderStatus.Unknown;
            }
        }
    }
}
