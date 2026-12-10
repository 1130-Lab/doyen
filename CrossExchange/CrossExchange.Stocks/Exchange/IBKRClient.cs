using System.Collections.Concurrent;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Websockets;
using ExchangeSharp;
using IBApi;
using Serilog;

namespace CrossExchange.Stocks.Exchange
{
    public class IBKRClient : ICrossExchangeClient, EWrapper
    {
        public CEExchangeType Exchange => CEExchangeType.IBKR;

        public CEExchange Configuration { get; set; }
        public bool OrderIdIsClientOrderId { get; protected set; } = false;

        internal EClientSocket? Client;
        private EReaderSignal? _signal;
        private EReader? _reader;
        internal string? _account;
        private int _nextOrderId = -1;
        private int _clientId = 1;

        private SemaphoreSlim OrdersLock = new SemaphoreSlim(1, 1);
        internal Dictionary<string, CEOrder> OrdersTable = new Dictionary<string, CEOrder>();

        // Request ID management
        private int _nextRequestId = 1000;
        internal ConcurrentDictionary<int, string> _tickerIdToSymbol =
            new ConcurrentDictionary<int, string>();

        // Websocket dispatchers (for future use)
        private IBKRAuthenticatedWebSocket? _authenticatedWebSocket;
        private IBKRPublicWebSocket? _publicWebSocket;

        // Market data caches
        private ConcurrentDictionary<string, CEQuote> _quotes =
            new ConcurrentDictionary<string, CEQuote>();
        private ConcurrentDictionary<string, CEBook> _books =
            new ConcurrentDictionary<string, CEBook>();

        private string _ip = "localhost";
        private int _port = 7496;

        public IBKRClient()
        {
            Configuration = GetDefaultConfiguration();
        }

        public IBKRClient(string ip, int port, int clientId = 1)
        {
            Configuration = GetDefaultConfiguration();
            _ip = ip;
            _port = port;
            _clientId = clientId;
        }

        public IBKRClient(CEExchange configuration)
        {
            Configuration = GetDefaultConfiguration();
            Configuration.Merge(configuration);
        }

        private CEExchange GetDefaultConfiguration()
        {
            return new CEExchange()
            {
                Name = CEExchangeType.IBKR,
                AssetType = CEAssetType.Stock,
                PairFormat = "{base}",
            };
        }

        public async Task<bool> Initialize()
        {
            return await Initialize(_ip, _port, _clientId);
        }

        public async Task<bool> Initialize(string host, int port, int clientId)
        {
            try
            {
                _signal = new EReaderMonitorSignal();
                Client = new EClientSocket(this, _signal);
                _clientId = clientId;

                Client.eConnect(host, port, clientId);

                if (!Client.IsConnected())
                {
                    Log.Error("IBKR: Failed to connect to TWS/Gateway");
                    return false;
                }

                _reader = new EReader(Client, _signal);
                _reader.Start();

                // Process messages
                Task.Run(() =>
                {
                    while (Client.IsConnected())
                    {
                        _signal.waitForSignal();
                        _reader.processMsgs();
                    }
                });

                // Wait for nextValidId callback
                int timeout = 5000;
                int elapsed = 0;
                while (_nextOrderId == -1 && elapsed < timeout)
                {
                    await Task.Delay(100);
                    elapsed += 100;
                }

                if (_nextOrderId == -1)
                {
                    Log.Error("IBKR: Failed to receive next valid order ID");
                    return false;
                }

                Log.Information(
                    "IBKR: Connected successfully, next order ID: {OrderId}",
                    _nextOrderId
                );
                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "IBKR: Failed to initialize");
                return false;
            }
        }

        public string GetNormalizedSymbol(string symbol)
        {
            return symbol.ToUpperInvariant();
        }

        public Task<string> GetExchangeSymbolFromGlobalSymbol(string symbol)
        {
            return Task.FromResult(symbol.ToUpperInvariant());
        }

        public Task<string> GetGlobalSymbolFromExchangeSymbol(string symbol)
        {
            return Task.FromResult(symbol.ToUpperInvariant());
        }

        public (string, string) GetDeformattedSymbol(string symbol)
        {
            // For stocks, symbol is just the ticker
            return (symbol, "USD");
        }

        public ICEPublicWebSocket GetPublicWebsocket()
        {
            if (_publicWebSocket == null)
            {
                _publicWebSocket = new IBKRPublicWebSocket(Configuration);
                _publicWebSocket.SetClient(this);
            }
            return _publicWebSocket;
        }

        public ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
        {
            if (_authenticatedWebSocket == null)
            {
                _authenticatedWebSocket = new IBKRAuthenticatedWebSocket();
                _authenticatedWebSocket.SetClient(this);
            }
            return _authenticatedWebSocket;
        }

        internal int GetNextRequestId()
        {
            return System.Threading.Interlocked.Increment(ref _nextRequestId);
        }

        public Contract CreateStockContract(
            string symbol,
            string secType = "STK",
            string exchange = "SMART",
            string currency = "USD"
        )
        {
            return new Contract
            {
                Symbol = symbol,
                SecType = secType,
                Exchange = exchange,
                Currency = currency,
            };
        }

        //
        // EWrapper implementation - Connection and Error Handling
        //

        public void error(Exception e)
        {
            Log.Error(e, "IBKR Error");
        }

        public void error(string str)
        {
            Log.Warning("IBKR: {Message}", str);
        }

        public void error(
            int id,
            long errorTime,
            int errorCode,
            string errorMsg,
            string advancedOrderRejectJson
        )
        {
            Log.Error("IBKR Error [{Id}] Code {Code}: {Message}", id, errorCode, errorMsg);

            if (!string.IsNullOrEmpty(advancedOrderRejectJson))
            {
                Log.Debug("Advanced Order Reject: {Json}", advancedOrderRejectJson);
            }
        }

        public void connectionClosed()
        {
            Log.Information("IBKR: Connection closed");
        }

        public void connectAck()
        {
            Log.Information("IBKR: Connection acknowledged");
        }

        public void nextValidId(int orderId)
        {
            _nextOrderId = orderId;
            Log.Information("IBKR: Next valid order ID: {OrderId}", orderId);
        }

        public void managedAccounts(string accountsList)
        {
            Log.Information("IBKR: Managed accounts: {Accounts}", accountsList);
            if (string.IsNullOrEmpty(_account) && !string.IsNullOrEmpty(accountsList))
            {
                _account = accountsList.Split(',')[0];
            }
        }

        //
        // Market Data - Store for later retrieval or dispatch to websockets
        //

        public void tickPrice(int tickerId, int field, double price, TickAttrib attribs)
        {
            if (!_tickerIdToSymbol.TryGetValue(tickerId, out var symbol))
                return;

            var quote = _quotes.GetOrAdd(
                symbol,
                _ => new CEQuote { Exchange = Exchange, Symbol = symbol }
            );

            // TickType: 1=bid, 2=ask, 4=last, 6=high, 7=low, 9=close
            switch (field)
            {
                case 1: // Bid
                    quote.Bid = (decimal)price;
                    break;
                case 2: // Ask
                    quote.Ask = (decimal)price;
                    break;
                case 4: // Last
                    quote.Last = (decimal)price;
                    break;
            }

            Log.Debug("IBKR: Tick price for {Symbol} field {Field}: {Price}", symbol, field, price);

            // Dispatch to public websocket if available
            _publicWebSocket?.DispatchTickPrice(tickerId, symbol, field, price, attribs);
        }

        public void tickSize(int tickerId, int field, decimal size)
        {
            if (!_tickerIdToSymbol.TryGetValue(tickerId, out var symbol))
                return;

            Log.Debug("IBKR: Tick size for {Symbol} field {Field}: {Size}", symbol, field, size);

            _publicWebSocket?.DispatchTickSize(tickerId, symbol, field, size);
        }

        public void tickString(int tickerId, int field, string value)
        {
            if (!_tickerIdToSymbol.TryGetValue(tickerId, out var symbol))
                return;

            Log.Debug(
                "IBKR: Tick string for {Symbol} field {Field}: {Value}",
                symbol,
                field,
                value
            );

            _publicWebSocket?.DispatchTickString(tickerId, symbol, field, value);
        }

        public void RequestMarketData(int tickerId, Contract contract, List<TagValue> options)
        {
            if (Client == null || !Client.IsConnected())
                throw new InvalidOperationException("IBKR client not connected");
            Client.reqMktData(tickerId, contract, string.Empty, false, false, options);
        }

        public void RequestMarketDepth(
            int tickerId,
            Contract contract,
            int depth,
            bool isSmartDepth,
            List<TagValue> options
        )
        {
            if (Client == null || !Client.IsConnected())
                throw new InvalidOperationException("IBKR client not connected");
            Client.reqMarketDepth(tickerId, contract, depth, isSmartDepth, options);
        }

        public void updateMktDepth(
            int tickerId,
            int position,
            int operation,
            int side,
            double price,
            decimal size
        )
        {
            if (!_tickerIdToSymbol.TryGetValue(tickerId, out var symbol))
                return;

            var book = _books.GetOrAdd(symbol, _ => new CEBook(Exchange) { Symbol = symbol });

            // operation: 0=insert, 1=update, 2=delete
            // side: 0=ask, 1=bid
            if (side == 1) // Bid
            {
                if (operation == 2) // Delete
                    book.AddOrUpdateBid(Exchange, symbol, (decimal)price, 0);
                else
                    book.AddOrUpdateBid(Exchange, symbol, (decimal)price, size);
            }
            else // Ask
            {
                if (operation == 2) // Delete
                    book.AddOrUpdateAsk(Exchange, symbol, (decimal)price, 0);
                else
                    book.AddOrUpdateAsk(Exchange, symbol, (decimal)price, size);
            }

            Log.Debug(
                "IBKR: Market depth for {Symbol} position {Pos} op {Op} side {Side}: {Price}@{Size}",
                symbol,
                position,
                operation,
                side,
                price,
                size
            );

            _publicWebSocket?.DispatchMarketDepth(
                tickerId,
                symbol,
                position,
                operation,
                side,
                price,
                size,
                null,
                false
            );
        }

        public void updateMktDepthL2(
            int tickerId,
            int position,
            string marketMaker,
            int operation,
            int side,
            double price,
            decimal size,
            bool isSmartDepth
        )
        {
            updateMktDepth(tickerId, position, operation, side, price, size);
            _publicWebSocket?.DispatchMarketDepth(
                tickerId,
                _tickerIdToSymbol[tickerId],
                position,
                operation,
                side,
                price,
                size,
                marketMaker,
                isSmartDepth
            );
        }

        public void tickByTickAllLast(
            int reqId,
            int tickType,
            long time,
            double price,
            decimal size,
            TickAttribLast tickAttribLast,
            string exchange,
            string specialConditions
        )
        {
            if (!_tickerIdToSymbol.TryGetValue(reqId, out var symbol))
                return;

            Log.Debug("IBKR: Trade for {Symbol}: {Price}@{Size}", symbol, price, size);

            _publicWebSocket?.DispatchTickByTickTrade(
                reqId,
                symbol,
                time,
                price,
                size,
                tickType,
                tickAttribLast,
                exchange,
                specialConditions
            );
        }

        public void tickByTickBidAsk(
            int reqId,
            long time,
            double bidPrice,
            double askPrice,
            decimal bidSize,
            decimal askSize,
            TickAttribBidAsk tickAttribBidAsk
        )
        {
            if (!_tickerIdToSymbol.TryGetValue(reqId, out var symbol))
                return;

            var quote = _quotes.GetOrAdd(
                symbol,
                _ => new CEQuote { Exchange = Exchange, Symbol = symbol }
            );
            quote.Bid = (decimal)bidPrice;
            quote.Ask = (decimal)askPrice;

            Log.Debug("IBKR: BidAsk for {Symbol}: {Bid}/{Ask}", symbol, bidPrice, askPrice);

            _publicWebSocket?.DispatchTickByTickBidAsk(
                reqId,
                symbol,
                time,
                bidPrice,
                askPrice,
                bidSize,
                askSize,
                tickAttribBidAsk
            );
        }

        //
        // Order Management
        //

        public void orderStatus(
            int orderId,
            string status,
            decimal filled,
            decimal remaining,
            double avgFillPrice,
            long permId,
            int parentId,
            double lastFillPrice,
            int clientId,
            string whyHeld,
            double mktCapPrice
        )
        {
            Log.Information(
                "IBKR: Order {OrderId} status: {Status}, filled: {Filled}, remaining: {Remaining}, avgPrice: {AvgPrice}",
                orderId,
                status,
                filled,
                remaining,
                avgFillPrice
            );

            // Update orders table
            var order = OrdersTable.Values.FirstOrDefault(o => o.OrderId == orderId.ToString());
            if (order != null)
            {
                order.SizeFilled = filled;
                order.FillPrice = (decimal)avgFillPrice;
                order.Status = MapOrderStatus(status);
            }

            _authenticatedWebSocket?.DispatchOrderStatus(
                orderId,
                status,
                filled,
                remaining,
                avgFillPrice,
                permId,
                parentId,
                lastFillPrice,
                clientId,
                whyHeld,
                mktCapPrice
            );
        }

        public void openOrder(int orderId, Contract contract, Order order, OrderState orderState)
        {
            Log.Information(
                "IBKR: Open order {OrderId} for {Symbol}: {Action} {Quantity}@{Price}",
                orderId,
                contract.Symbol,
                order.Action,
                order.TotalQuantity,
                order.LmtPrice
            );

            var ceOrder = new CEOrder
            {
                Exchange = Exchange,
                OrderId = orderId.ToString(),
                Symbol = contract.Symbol,
                Price = (decimal)order.LmtPrice,
                Size = order.TotalQuantity,
                Side = order.Action == "BUY" ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
                Status = MapOrderStatus(orderState.Status),
                TimeStamp = DateTime.UtcNow,
            };

            OrdersTable[orderId.ToString()] = ceOrder;

            _authenticatedWebSocket?.DispatchOpenOrder(orderId, contract, order, orderState);
        }

        public void openOrderEnd()
        {
            Log.Debug("IBKR: Open orders end");

            _authenticatedWebSocket?.DispatchOpenOrderEnd();
        }

        public void execDetails(int reqId, Contract contract, Execution execution)
        {
            Log.Information(
                "IBKR: Execution {ExecId} for {Symbol}: {Shares}@{Price}",
                execution.ExecId,
                contract.Symbol,
                execution.Shares,
                execution.Price
            );

            _authenticatedWebSocket?.DispatchExecDetails(reqId, contract, execution);
        }

        public void execDetailsEnd(int reqId)
        {
            Log.Debug("IBKR: Execution details end for request {ReqId}", reqId);
        }

        public void completedOrder(Contract contract, Order order, OrderState orderState)
        {
            Log.Information(
                "IBKR: Completed order for {Symbol}: {Action} {Quantity}",
                contract.Symbol,
                order.Action,
                order.TotalQuantity
            );

            _authenticatedWebSocket?.DispatchCompletedOrder(contract, order, orderState);
        }

        public void completedOrdersEnd()
        {
            Log.Debug("IBKR: Completed orders end");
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
                _ => CEOrderStatus.Unknown,
            };
        }

        //
        // Account and Portfolio
        //

        public void updateAccountValue(
            string key,
            string value,
            string currency,
            string accountName
        )
        {
            Log.Debug("IBKR: Account value {Key}: {Value} {Currency}", key, value, currency);

            _authenticatedWebSocket?.DispatchAccountValue(key, value, currency, accountName);
        }

        public void updatePortfolio(
            Contract contract,
            decimal position,
            double marketPrice,
            double marketValue,
            double averageCost,
            double unrealizedPNL,
            double realizedPNL,
            string accountName
        )
        {
            Log.Debug(
                "IBKR: Portfolio {Symbol}: position {Pos}, marketPrice {Price}, unrealizedPnL {UPnL}",
                contract.Symbol,
                position,
                marketPrice,
                unrealizedPNL
            );

            _authenticatedWebSocket?.DispatchPortfolioUpdate(
                contract,
                position,
                marketPrice,
                marketValue,
                averageCost,
                unrealizedPNL,
                realizedPNL,
                accountName
            );
        }

        public void updateAccountTime(string timestamp)
        {
            Log.Debug("IBKR: Account update time: {Timestamp}", timestamp);
        }

        public void accountDownloadEnd(string account)
        {
            Log.Information("IBKR: Account download end for {Account}", account);
        }

        public void position(string account, Contract contract, decimal pos, double avgCost)
        {
            Log.Information(
                "IBKR: Position {Symbol}: {Pos}@{AvgCost}",
                contract.Symbol,
                pos,
                avgCost
            );

            _authenticatedWebSocket?.DispatchPosition(account, contract, pos, avgCost);
        }

        public void positionEnd()
        {
            Log.Debug("IBKR: Position data end");
        }

        // Historical Data
        public void historicalData(int reqId, Bar bar)
        {
            if (_tickerIdToSymbol.TryGetValue(reqId, out var symbol))
            {
                Log.Debug(
                    "IBKR: Historical bar for {Symbol}: O{Open} H{High} L{Low} C{Close} V{Volume}",
                    symbol,
                    bar.Open,
                    bar.High,
                    bar.Low,
                    bar.Close,
                    bar.Volume
                );

                _publicWebSocket?.DispatchHistoricalData(reqId, symbol, bar);
            }
        }

        public void historicalDataEnd(int reqId, string start, string end)
        {
            Log.Debug(
                "IBKR: Historical data end for request {ReqId}: {Start} to {End}",
                reqId,
                start,
                end
            );
        }

        public void historicalDataUpdate(int reqId, Bar bar)
        {
            if (_tickerIdToSymbol.TryGetValue(reqId, out var symbol))
            {
                Log.Debug("IBKR: Historical bar update for {Symbol}", symbol);

                _publicWebSocket?.DispatchHistoricalDataUpdate(reqId, symbol, bar);
            }
        }

        // Real-time bars (for candlesticks)
        public void realtimeBar(
            int reqId,
            long date,
            double open,
            double high,
            double low,
            double close,
            decimal volume,
            decimal WAP,
            int count
        )
        {
            if (_tickerIdToSymbol.TryGetValue(reqId, out var symbol))
            {
                Log.Debug(
                    "IBKR: Realtime bar for {Symbol}: O{Open} H{High} L{Low} C{Close} V{Volume}",
                    symbol,
                    open,
                    high,
                    low,
                    close,
                    volume
                );

                _publicWebSocket?.DispatchRealtimeBar(
                    reqId,
                    symbol,
                    date,
                    open,
                    high,
                    low,
                    close,
                    volume,
                    WAP,
                    count
                );
            }
        }

        public void RequestMarketDepthExchanges()
        {
            if (Client == null || !Client.IsConnected())
                throw new InvalidOperationException("IBKR client not connected");
            Client.reqMktDepthExchanges();
        }

        // ICrossExchangeClient Implementation Stubs
        public async Task<IEnumerable<CECandlestick>> GetCandlestickDataAsync(
            string symbol,
            int periodSeconds,
            DateTime? startTime = null,
            DateTime? endTime = null,
            int? limit = null
        )
        {
            throw new NotImplementedException(
                "Use GetPublicWebsocket() and subscribe to real-time bars or historical data"
            );
        }

        public async Task<CEQuote> GetQuote(string symbol)
        {
            if (_quotes.TryGetValue(symbol, out var quote))
                return quote;

            throw new NotImplementedException("Subscribe to market data first using reqMktData");
        }

        public async Task<Dictionary<string, CEQuote>> GetSymbolsAsync()
        {
            throw new NotImplementedException("IBKR requires specific contract queries");
        }

        public async Task<CEBook> GetOrderBook(
            string symbol,
            decimal levelSize,
            int maxLevels = 100
        )
        {
            if (_books.TryGetValue(symbol, out var book))
                return book;

            throw new NotImplementedException("Subscribe to market depth first using reqMktDepth");
        }

        public async Task<CETopOfBook> GetTopOfBook(
            CEBookLevelSide side,
            string symbol,
            decimal levelSize = 0.005m,
            int maxLevels = 100
        )
        {
            var book = await GetOrderBook(symbol, levelSize, maxLevels);
            return ProcessTopOfBook(book, side);
        }

        public async Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50)
        {
            throw new NotImplementedException(
                "Use GetPublicWebsocket() and subscribe to tick-by-tick data"
            );
        }

        public async Task<Dictionary<string, decimal>> GetFeesAsync()
        {
            throw new NotImplementedException("IBKR fees vary by account type and volume");
        }

        public async Task<Dictionary<string, decimal>> GetAvailableBalances()
        {
            throw new NotImplementedException(
                "Use GetAuthenticatedWebsocket() and subscribe to account updates"
            );
        }

        public async Task<decimal> GetAvailableBalance(string symbol)
        {
            throw new NotImplementedException(
                "Use GetAuthenticatedWebsocket() and subscribe to account updates"
            );
        }

        public async Task<Dictionary<string, decimal>> GetAvailableTradingBalances()
        {
            throw new NotImplementedException(
                "Use GetAuthenticatedWebsocket() and subscribe to account updates"
            );
        }

        public async Task<bool> CancelOrder(string orderId)
        {
            if (Client == null || !Client.IsConnected())
                throw new InvalidOperationException("IBKR client not connected");

            var orderCancel = new OrderCancel();
            Client.cancelOrder(int.Parse(orderId), orderCancel);
            return true;
        }

        public async Task CancelOrder(string orderId, string marketSymbol)
        {
            await CancelOrder(orderId);
        }

        public async Task CancelOrders()
        {
            if (Client == null || !Client.IsConnected())
                throw new InvalidOperationException("IBKR client not connected");

            var orderCancel = new OrderCancel();
            Client.reqGlobalCancel(orderCancel);
        }

        public async Task CancelAllOrders()
        {
            await CancelOrders();
        }

        public async Task<CEOrder> SendOrder(
            string symbol,
            CEOrderSide side,
            decimal price,
            decimal size,
            CEOrderType orderType = CEOrderType.Limit,
            decimal? stopPrice = null,
            bool postOnly = false
        )
        {
            if (Client == null || !Client.IsConnected())
                throw new InvalidOperationException("IBKR client not connected");

            var contract = CreateStockContract(symbol);
            var order = new Order
            {
                Action =
                    side == CEOrderSide.BuyOpen || side == CEOrderSide.BuyClose ? "BUY" : "SELL",
                TotalQuantity = size,
                OrderType =
                    orderType == CEOrderType.Limit ? "LMT"
                    : orderType == CEOrderType.Market ? "MKT"
                    : "STP",
                LmtPrice = orderType == CEOrderType.Limit ? (double)price : 0,
                AuxPrice = stopPrice.HasValue ? (double)stopPrice.Value : 0,
            };

            int orderId = _nextOrderId++;
            Client.placeOrder(orderId, contract, order);

            var ceOrder = new CEOrder
            {
                Exchange = Exchange,
                OrderId = orderId.ToString(),
                Symbol = symbol,
                TimeStamp = DateTime.UtcNow,
                Status = CEOrderStatus.Opening,
                Price = price,
                Side = side,
                Size = size,
            };

            OrdersTable[orderId.ToString()] = ceOrder;
            return ceOrder;
        }

        public async Task<IWebSocket> GetOrdersWebSocketAsync(Action<ExchangeOrderResult> callback)
        {
            throw new NotImplementedException("Use GetAuthenticatedWebsocket()");
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync()
        {
            if (Client == null || !Client.IsConnected())
                throw new InvalidOperationException("IBKR client not connected");

            Client.reqOpenOrders();
            return OrdersTable
                .Values.Where(o =>
                    o.Status == CEOrderStatus.Open || o.Status == CEOrderStatus.Opening
                )
                .ToList();
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol)
        {
            return (await GetOpenOrdersAsync()).Where(o => o.Symbol == symbol).ToList();
        }

        public async Task<(
            List<CEOrder> orders,
            List<CETrade> trades
        )> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
        {
            throw new NotImplementedException();
        }

        public async Task<IWebSocket> GetTradesWebSocketAsync(
            string symbol,
            Func<KeyValuePair<string, ExchangeTrade>, Task> callback
        )
        {
            throw new NotImplementedException("Use GetPublicWebsocket()");
        }

        public async Task<IWebSocket> GetOrderBookWebSocketAsync(
            string symbol,
            Action<ExchangeOrderBook> callback
        )
        {
            throw new NotImplementedException("Use GetPublicWebsocket()");
        }

        public CEBook ProcessOrderBookByAssetSize(ExchangeOrderBook data, decimal levelSize)
        {
            throw new NotImplementedException();
        }

        public CETopOfBook ProcessTopOfBook(CEBook orderBook, CEBookLevelSide side)
        {
            if (side == CEBookLevelSide.Bid)
            {
                var bestBid = orderBook.Bids.MaxBy(t => t.Price);
                return new CETopOfBook
                {
                    Exchange = Exchange,
                    Price = bestBid.Price,
                    Side = side,
                    Size = bestBid.Size,
                    Symbol = orderBook.Symbol,
                };
            }
            else
            {
                var bestAsk = orderBook.Asks.MinBy(t => t.Price);
                return new CETopOfBook
                {
                    Exchange = Exchange,
                    Price = bestAsk.Price,
                    Side = side,
                    Size = bestAsk.Size,
                    Symbol = orderBook.Symbol,
                };
            }
        }

        //
        // Remaining EWrapper methods - mostly informational/not critical for basic operation
        //

        public void currentTime(long time) { }

        public void tickGeneric(int tickerId, int field, double value) { }

        public void tickEFP(
            int tickerId,
            int tickType,
            double basisPoints,
            string formattedBasisPoints,
            double impliedFuture,
            int holdDays,
            string futureLastTradeDate,
            double dividendImpact,
            double dividendsToLastTradeDate
        ) { }

        public void deltaNeutralValidation(int reqId, DeltaNeutralContract deltaNeutralContract) { }

        public void tickOptionComputation(
            int tickerId,
            int field,
            int tickAttrib,
            double impliedVolatility,
            double delta,
            double optPrice,
            double pvDividend,
            double gamma,
            double vega,
            double theta,
            double undPrice
        ) { }

        public void tickSnapshotEnd(int tickerId) { }

        public void accountSummary(
            int reqId,
            string account,
            string tag,
            string value,
            string currency
        ) { }

        public void accountSummaryEnd(int reqId) { }

        public void bondContractDetails(int reqId, ContractDetails contract) { }

        public void contractDetails(int reqId, ContractDetails contractDetails) { }

        public void contractDetailsEnd(int reqId) { }

        public void commissionAndFeesReport(CommissionAndFeesReport commissionAndFeesReport) { }

        public void fundamentalData(int reqId, string data) { }

        public void marketDataType(int reqId, int marketDataType) { }

        public void updateNewsBulletin(
            int msgId,
            int msgType,
            string message,
            string origExchange
        ) { }

        public void scannerParameters(string xml) { }

        public void scannerData(
            int reqId,
            int rank,
            ContractDetails contractDetails,
            string distance,
            string benchmark,
            string projection,
            string legsStr
        ) { }

        public void scannerDataEnd(int reqId) { }

        public void receiveFA(int faDataType, string faXmlData) { }

        public void verifyMessageAPI(string apiData) { }

        public void verifyCompleted(bool isSuccessful, string errorText) { }

        public void verifyAndAuthMessageAPI(string apiData, string xyzChallenge) { }

        public void verifyAndAuthCompleted(bool isSuccessful, string errorText) { }

        public void displayGroupList(int reqId, string groups) { }

        public void displayGroupUpdated(int reqId, string contractInfo) { }

        public void positionMulti(
            int requestId,
            string account,
            string modelCode,
            Contract contract,
            decimal pos,
            double avgCost
        ) { }

        public void positionMultiEnd(int requestId) { }

        public void accountUpdateMulti(
            int requestId,
            string account,
            string modelCode,
            string key,
            string value,
            string currency
        ) { }

        public void accountUpdateMultiEnd(int requestId) { }

        public void securityDefinitionOptionParameter(
            int reqId,
            string exchange,
            int underlyingConId,
            string tradingClass,
            string multiplier,
            HashSet<string> expirations,
            HashSet<double> strikes
        ) { }

        public void securityDefinitionOptionParameterEnd(int reqId) { }

        public void softDollarTiers(int reqId, SoftDollarTier[] tiers) { }

        public void familyCodes(FamilyCode[] familyCodes) { }

        public void symbolSamples(int reqId, ContractDescription[] contractDescriptions) { }

        public void mktDepthExchanges(DepthMktDataDescription[] depthMktDataDescriptions)
        {
            ;
        }

        public void tickNews(
            int tickerId,
            long timeStamp,
            string providerCode,
            string articleId,
            string headline,
            string extraData
        ) { }

        public void smartComponents(
            int reqId,
            Dictionary<int, KeyValuePair<string, char>> theMap
        ) { }

        public void tickReqParams(
            int tickerId,
            double minTick,
            string bboExchange,
            int snapshotPermissions
        ) { }

        public void newsProviders(NewsProvider[] newsProviders) { }

        public void newsArticle(int requestId, int articleType, string articleText) { }

        public void historicalNews(
            int requestId,
            string time,
            string providerCode,
            string articleId,
            string headline
        ) { }

        public void historicalNewsEnd(int requestId, bool hasMore) { }

        public void headTimestamp(int reqId, string headTimestamp) { }

        public void histogramData(int reqId, HistogramEntry[] data) { }

        public void rerouteMktDataReq(int reqId, int conId, string exchange) { }

        public void rerouteMktDepthReq(int reqId, int conId, string exchange) { }

        public void marketRule(int marketRuleId, PriceIncrement[] priceIncrements) { }

        public void pnl(int reqId, double dailyPnL, double unrealizedPnL, double realizedPnL) { }

        public void pnlSingle(
            int reqId,
            decimal pos,
            double dailyPnL,
            double unrealizedPnL,
            double realizedPnL,
            double value
        ) { }

        public void historicalTicks(int reqId, HistoricalTick[] ticks, bool done) { }

        public void historicalTicksBidAsk(int reqId, HistoricalTickBidAsk[] ticks, bool done) { }

        public void historicalTicksLast(int reqId, HistoricalTickLast[] ticks, bool done) { }

        public void tickByTickMidPoint(int reqId, long time, double midPoint) { }

        public void orderBound(long permId, int clientId, int orderId) { }

        public void replaceFAEnd(int reqId, string text) { }

        public void wshMetaData(int reqId, string dataJson) { }

        public void wshEventData(int reqId, string dataJson) { }

        public void historicalSchedule(
            int reqId,
            string startDateTime,
            string endDateTime,
            string timeZone,
            HistoricalSession[] sessions
        ) { }

        public void userInfo(int reqId, string whiteBrandingId) { }

        public void currentTimeInMillis(long timeInMillis) { }

        // Protobuf methods - stub implementations
        public void orderStatusProtoBuf(IBApi.protobuf.OrderStatus orderStatusProto) { }

        public void openOrderProtoBuf(IBApi.protobuf.OpenOrder openOrderProto) { }

        public void openOrdersEndProtoBuf(IBApi.protobuf.OpenOrdersEnd openOrdersEndProto) { }

        public void errorProtoBuf(IBApi.protobuf.ErrorMessage errorMessageProto) { }

        public void execDetailsProtoBuf(IBApi.protobuf.ExecutionDetails executionDetailsProto) { }

        public void execDetailsEndProtoBuf(
            IBApi.protobuf.ExecutionDetailsEnd executionDetailsEndProto
        ) { }

        public void completedOrderProtoBuf(IBApi.protobuf.CompletedOrder completedOrderProto) { }

        public void completedOrdersEndProtoBuf(
            IBApi.protobuf.CompletedOrdersEnd completedOrdersEndProto
        ) { }

        public void orderBoundProtoBuf(IBApi.protobuf.OrderBound orderBoundProto) { }

        public void contractDataProtoBuf(IBApi.protobuf.ContractData contractDataProto) { }

        public void bondContractDataProtoBuf(IBApi.protobuf.ContractData contractDataProto) { }

        public void contractDataEndProtoBuf(IBApi.protobuf.ContractDataEnd contractDataEndProto) { }

        public void tickPriceProtoBuf(IBApi.protobuf.TickPrice tickPriceProto) { }

        public void tickSizeProtoBuf(IBApi.protobuf.TickSize tickSizeProto) { }

        public void tickOptionComputationProtoBuf(
            IBApi.protobuf.TickOptionComputation tickOptionComputationProto
        ) { }

        public void tickGenericProtoBuf(IBApi.protobuf.TickGeneric tickGenericProto) { }

        public void tickStringProtoBuf(IBApi.protobuf.TickString tickStringProto) { }

        public void tickSnapshotEndProtoBuf(IBApi.protobuf.TickSnapshotEnd tickSnapshotEndProto) { }

        public void updateMarketDepthProtoBuf(IBApi.protobuf.MarketDepth marketDepthProto) { }

        public void updateMarketDepthL2ProtoBuf(IBApi.protobuf.MarketDepthL2 marketDepthL2Proto) { }

        public void marketDataTypeProtoBuf(IBApi.protobuf.MarketDataType marketDataTypeProto) { }

        public void tickReqParamsProtoBuf(IBApi.protobuf.TickReqParams tickReqParamsProto) { }

        public void updateAccountValueProtoBuf(IBApi.protobuf.AccountValue accountValueProto) { }

        public void updatePortfolioProtoBuf(IBApi.protobuf.PortfolioValue portfolioValueProto) { }

        public void updateAccountTimeProtoBuf(
            IBApi.protobuf.AccountUpdateTime accountUpdateTimeProto
        ) { }

        public void accountDataEndProtoBuf(IBApi.protobuf.AccountDataEnd accountDataEndProto) { }

        public void managedAccountsProtoBuf(IBApi.protobuf.ManagedAccounts managedAccountsProto) { }

        public void positionProtoBuf(IBApi.protobuf.Position positionProto) { }

        public void positionEndProtoBuf(IBApi.protobuf.PositionEnd positionEndProto) { }

        public void accountSummaryProtoBuf(IBApi.protobuf.AccountSummary accountSummaryProto) { }

        public void accountSummaryEndProtoBuf(
            IBApi.protobuf.AccountSummaryEnd accountSummaryEndProto
        ) { }

        public void positionMultiProtoBuf(IBApi.protobuf.PositionMulti positionMultiProto) { }

        public void positionMultiEndProtoBuf(
            IBApi.protobuf.PositionMultiEnd positionMultiEndProto
        ) { }

        public void accountUpdateMultiProtoBuf(
            IBApi.protobuf.AccountUpdateMulti accountUpdateMultiProto
        ) { }

        public void accountUpdateMultiEndProtoBuf(
            IBApi.protobuf.AccountUpdateMultiEnd accountUpdateMultiEndProto
        ) { }

        public void historicalDataProtoBuf(IBApi.protobuf.HistoricalData historicalDataProto) { }

        public void historicalDataUpdateProtoBuf(
            IBApi.protobuf.HistoricalDataUpdate historicalDataUpdateProto
        ) { }

        public void historicalDataEndProtoBuf(
            IBApi.protobuf.HistoricalDataEnd historicalDataEndProto
        ) { }

        public void realTimeBarTickProtoBuf(IBApi.protobuf.RealTimeBarTick realTimeBarTickProto) { }

        public void headTimestampProtoBuf(IBApi.protobuf.HeadTimestamp headTimestampProto) { }

        public void histogramDataProtoBuf(IBApi.protobuf.HistogramData histogramDataProto) { }

        public void historicalTicksProtoBuf(IBApi.protobuf.HistoricalTicks historicalTicksProto) { }

        public void historicalTicksBidAskProtoBuf(
            IBApi.protobuf.HistoricalTicksBidAsk historicalTicksBidAskProto
        ) { }

        public void historicalTicksLastProtoBuf(
            IBApi.protobuf.HistoricalTicksLast historicalTicksLastProto
        ) { }

        public void tickByTickDataProtoBuf(IBApi.protobuf.TickByTickData tickByTickDataProto) { }

        public void updateNewsBulletinProtoBuf(IBApi.protobuf.NewsBulletin newsBulletinProto) { }

        public void newsArticleProtoBuf(IBApi.protobuf.NewsArticle newsArticleProto) { }

        public void newsProvidersProtoBuf(IBApi.protobuf.NewsProviders newsProvidersProto) { }

        public void historicalNewsProtoBuf(IBApi.protobuf.HistoricalNews historicalNewsProto) { }

        public void historicalNewsEndProtoBuf(
            IBApi.protobuf.HistoricalNewsEnd historicalNewsEndProto
        ) { }

        public void wshMetaDataProtoBuf(IBApi.protobuf.WshMetaData wshMetaDataProto) { }

        public void wshEventDataProtoBuf(IBApi.protobuf.WshEventData wshEventDataProto) { }

        public void tickNewsProtoBuf(IBApi.protobuf.TickNews tickNewsProto) { }

        public void scannerParametersProtoBuf(
            IBApi.protobuf.ScannerParameters scannerParametersProto
        ) { }

        public void scannerDataProtoBuf(IBApi.protobuf.ScannerData scannerDataProto) { }

        public void fundamentalsDataProtoBuf(
            IBApi.protobuf.FundamentalsData fundamentalsDataProto
        ) { }

        public void pnlProtoBuf(IBApi.protobuf.PnL pnlProto) { }

        public void pnlSingleProtoBuf(IBApi.protobuf.PnLSingle pnlSingleProto) { }

        public void receiveFAProtoBuf(IBApi.protobuf.ReceiveFA receiveFAProto) { }

        public void replaceFAEndProtoBuf(IBApi.protobuf.ReplaceFAEnd replaceFAEndProto) { }

        public void commissionAndFeesReportProtoBuf(
            IBApi.protobuf.CommissionAndFeesReport commissionAndFeesReportProto
        ) { }

        public void historicalScheduleProtoBuf(
            IBApi.protobuf.HistoricalSchedule historicalScheduleProto
        ) { }

        public void rerouteMarketDataRequestProtoBuf(
            IBApi.protobuf.RerouteMarketDataRequest rerouteMarketDataRequestProto
        ) { }

        public void rerouteMarketDepthRequestProtoBuf(
            IBApi.protobuf.RerouteMarketDepthRequest rerouteMarketDepthRequestProto
        ) { }

        public void secDefOptParameterProtoBuf(
            IBApi.protobuf.SecDefOptParameter secDefOptParameterProto
        ) { }

        public void secDefOptParameterEndProtoBuf(
            IBApi.protobuf.SecDefOptParameterEnd secDefOptParameterEndProto
        ) { }

        public void softDollarTiersProtoBuf(IBApi.protobuf.SoftDollarTiers softDollarTiersProto) { }

        public void familyCodesProtoBuf(IBApi.protobuf.FamilyCodes familyCodesProto) { }

        public void symbolSamplesProtoBuf(IBApi.protobuf.SymbolSamples symbolSamplesProto) { }

        public void smartComponentsProtoBuf(IBApi.protobuf.SmartComponents smartComponentsProto) { }

        public void marketRuleProtoBuf(IBApi.protobuf.MarketRule marketRuleProto) { }

        public void userInfoProtoBuf(IBApi.protobuf.UserInfo userInfoProto) { }

        public void nextValidIdProtoBuf(IBApi.protobuf.NextValidId nextValidIdProto) { }

        public void currentTimeProtoBuf(IBApi.protobuf.CurrentTime currentTimeProto) { }

        public void currentTimeInMillisProtoBuf(
            IBApi.protobuf.CurrentTimeInMillis currentTimeInMillisProto
        ) { }

        public void verifyMessageApiProtoBuf(
            IBApi.protobuf.VerifyMessageApi verifyMessageApiProto
        ) { }

        public void verifyCompletedProtoBuf(IBApi.protobuf.VerifyCompleted verifyCompletedProto) { }

        public void displayGroupListProtoBuf(
            IBApi.protobuf.DisplayGroupList displayGroupListProto
        ) { }

        public void displayGroupUpdatedProtoBuf(
            IBApi.protobuf.DisplayGroupUpdated displayGroupUpdatedProto
        ) { }

        public void marketDepthExchangesProtoBuf(
            IBApi.protobuf.MarketDepthExchanges marketDepthExchangesProto
        ) { }
    }
}
