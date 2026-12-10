using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Json;
using CrossExchange.Stocks.Websockets;
using ExchangeSharp;
using Serilog;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CrossExchange.Stocks.Exchange
{
    public class LimeClient : ICrossExchangeClient
    {
        public CEExchangeType Exchange => CEExchangeType.Lime;

        public CEExchange Configuration { get; set; }

        public bool OrderIdIsClientOrderId { get; protected set; } = true;

        private HttpClient _httpClient;
        private string _baseUrl = "https://api.lime.co";
        private string _accountNumber;
        private string _bearerToken;

        internal Dictionary<string, CEOrder> OrdersTable = new Dictionary<string, CEOrder>();
        internal SemaphoreSlim OrdersLock = new SemaphoreSlim(1, 1);

        public LimeClient()
        {
            Configuration = GetDefaultConfiguration();
            _httpClient = new HttpClient();
        }

        public LimeClient(CEExchange configuration)
        {
            Configuration = GetDefaultConfiguration();
            Configuration.Merge(configuration);
            _httpClient = new HttpClient();
        }

        private CEExchange GetDefaultConfiguration()
        {
            return new CEExchange()
            {
                Name = CEExchangeType.Lime,
                AssetType = CEAssetType.Stock,
                PairFormat = "{base}"
            };
        }

        public async Task<bool> Initialize()
        {
            try
            {
                if (string.IsNullOrEmpty(Configuration?.PublicAPIKey))
                {
                    throw new InvalidOperationException("API key is required");
                }

                _bearerToken = Configuration.PublicAPIKey;
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _bearerToken);
                _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime: Failed to initialize");
                return false;
            }
        }

        public void SetAccount(string accountNumber)
        {
            _accountNumber = accountNumber;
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
            return (symbol, "USD");
        }

        public async Task<CEOrder> SendOrder(string symbol, CEOrderSide side, decimal price, decimal size, CEOrderType orderType = CEOrderType.Limit, decimal? stopPrice = null, bool postOnly = false)
        {
            await OrdersLock.WaitAsync();
            try
            {
                if (string.IsNullOrEmpty(_accountNumber))
                {
                    throw new InvalidOperationException("Account number is not set. Call SetAccount() first.");
                }

                var request = new LimePlaceOrderRequest
                {
                    AccountNumber = _accountNumber,
                    Symbol = symbol,
                    Quantity = size,
                    Price = orderType == CEOrderType.Limit ? price : null,
                    TimeInForce = "day",
                    OrderType = orderType == CEOrderType.Limit ? "limit" : "market",
                    Side = side == CEOrderSide.BuyOpen || side == CEOrderSide.BuyClose ? "buy" : "sell",
                    Exchange = "auto",
                    ClientOrderId = Guid.NewGuid().ToString("N")
                };

                var response = await _httpClient.PostAsJsonAsync($"{_baseUrl}/orders/place", request);
                var responseString = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<LimePlaceOrderResponse>(responseString);

                if (!result.Success)
                {
                    throw new InvalidOperationException($"Failed to place order: {responseString}");
                }

                var ceOrder = new CEOrder
                {
                    Exchange = Exchange,
                    OrderId = result.OrderId,
                    ClientOrderId = request.ClientOrderId,
                    Symbol = symbol,
                    TimeStamp = DateTime.UtcNow,
                    Status = CEOrderStatus.Opening,
                    Price = price,
                    Side = side,
                    Size = size,
                    Type = orderType
                };

                OrdersTable[result.OrderId] = ceOrder;
                return ceOrder;
            }
            finally
            {
                OrdersLock.Release();
            }
        }

        public async Task<bool> CancelOrder(string orderId)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"{_baseUrl}/orders/{orderId}");
                var responseString = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<LimeCancelOrderResponse>(responseString);

                return result.Success;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime: Failed to cancel order {OrderId}", orderId);
                return false;
            }
        }

        public async Task CancelOrder(string orderId, string marketSymbol)
        {
            await CancelOrder(orderId);
        }

        public async Task CancelOrders()
        {
            var orders = await GetOpenOrdersAsync();
            foreach (var order in orders)
            {
                await CancelOrder(order.OrderId);
            }
        }

        public async Task CancelAllOrders()
        {
            await CancelOrders();
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(_accountNumber))
                {
                    throw new InvalidOperationException("Account number is not set. Call SetAccount() first.");
                }

                var response = await _httpClient.GetAsync($"{_baseUrl}/orders?account_number={_accountNumber}&status=active");
                var responseString = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<LimeActiveOrdersResponse>(responseString);

                if (!result.Success)
                {
                    throw new InvalidOperationException($"Failed to get orders: {responseString}");
                }

                return result.Data.Select(o => new CEOrder
                {
                    Exchange = Exchange,
                    OrderId = o.Id,
                    ClientOrderId = o.ClientOrderId,
                    Symbol = o.Symbol,
                    TimeStamp = o.CreatedAt,
                    Status = MapOrderStatus(o.Status),
                    Price = o.Price ?? 0,
                    FillPrice = o.AveragePrice ?? 0,
                    Side = o.Side == "buy" ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
                    Size = o.Quantity,
                    SizeFilled = o.FilledQuantity,
                    Type = o.OrderType == "limit" ? CEOrderType.Limit : CEOrderType.Market
                }).ToList();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime: Failed to get open orders");
                return new List<CEOrder>();
            }
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol)
        {
            var orders = await GetOpenOrdersAsync();
            return orders.Where(o => o.Symbol == symbol).ToList();
        }

        public async Task<CEOrder> GetOrderDetails(string orderId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/orders/{orderId}");
                var responseString = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<LimeOrderDetailsResponse>(responseString);

                if (!result.Success)
                {
                    throw new InvalidOperationException($"Failed to get order details: {responseString}");
                }

                var o = result.Data;
                return new CEOrder
                {
                    Exchange = Exchange,
                    OrderId = o.Id,
                    ClientOrderId = o.ClientOrderId,
                    Symbol = o.Symbol,
                    TimeStamp = o.CreatedAt,
                    Status = MapOrderStatus(o.Status),
                    Price = o.Price ?? 0,
                    FillPrice = o.AveragePrice ?? 0,
                    Side = o.Side == "buy" ? CEOrderSide.BuyOpen : CEOrderSide.SellClose,
                    Size = o.Quantity,
                    SizeFilled = o.FilledQuantity,
                    Type = o.OrderType == "limit" ? CEOrderType.Limit : CEOrderType.Market
                };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime: Failed to get order details for {OrderId}", orderId);
                return null;
            }
        }

        public async Task<CEQuote> GetQuote(string symbol)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/quotes/{symbol}");
                var responseString = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<LimeQuoteResponse>(responseString);

                if (!result.Success)
                {
                    throw new InvalidOperationException($"Failed to get quote: {responseString}");
                }

                return new CEQuote
                {
                    Exchange = Exchange,
                    Symbol = result.Data.Symbol,
                    Bid = result.Data.Bid,
                    Ask = result.Data.Ask,
                    Last = result.Data.Last
                };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime: Failed to get quote for {Symbol}", symbol);
                return null;
            }
        }

        public async Task<Dictionary<string, decimal>> GetAvailableBalances()
        {
            try
            {
                if (string.IsNullOrEmpty(_accountNumber))
                {
                    throw new InvalidOperationException("Account number is not set. Call SetAccount() first.");
                }

                var response = await _httpClient.GetAsync($"{_baseUrl}/accounts/{_accountNumber}");
                var responseString = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<LimeAccountResponse>(responseString);

                if (!result.Success)
                {
                    throw new InvalidOperationException($"Failed to get account: {responseString}");
                }

                return new Dictionary<string, decimal>
                {
                    ["USD"] = result.Data.CashBalance,
                    ["BuyingPower"] = result.Data.BuyingPower,
                    ["Equity"] = result.Data.Equity
                };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime: Failed to get balances");
                return new Dictionary<string, decimal>();
            }
        }

        public async Task<decimal> GetAvailableBalance(string symbol)
        {
            var balances = await GetAvailableBalances();
            return balances.ContainsKey(symbol) ? balances[symbol] : 0;
        }

        public async Task<Dictionary<string, decimal>> GetAvailableTradingBalances()
        {
            return await GetAvailableBalances();
        }

        private CEOrderStatus MapOrderStatus(string status)
        {
            return status?.ToUpperInvariant() switch
            {
                "PENDING" => CEOrderStatus.Opening,
                "ACTIVE" => CEOrderStatus.Open,
                "FILLED" => CEOrderStatus.Filled,
                "PARTIALLY_FILLED" => CEOrderStatus.PartiallyFilled,
                "CANCELED" => CEOrderStatus.Cancelled,
                "REJECTED" => CEOrderStatus.Rejected,
                "EXPIRED" => CEOrderStatus.Expired,
                _ => CEOrderStatus.Unknown
            };
        }

        // Not Implemented Methods
        public Task<IEnumerable<CECandlestick>> GetCandlestickDataAsync(string symbol, int periodSeconds, DateTime? startTime = null, DateTime? endTime = null, int? limit = null)
        {
            throw new NotImplementedException("Use market data websocket for candlestick data");
        }

        public Task<Dictionary<string, CEQuote>> GetSymbolsAsync()
        {
            throw new NotImplementedException("Lime API does not provide bulk symbol lookup");
        }

        public Task<CEBook> GetOrderBook(string symbol, decimal levelSize, int maxLevels = 100)
        {
            throw new NotImplementedException("Use market data websocket for order book");
        }

        public Task<CETopOfBook> GetTopOfBook(CEBookLevelSide side, string symbol, decimal levelSize = 0.005m, int maxLevels = 100)
        {
            throw new NotImplementedException("Use market data websocket for order book");
        }

        public Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50)
        {
            throw new NotImplementedException("Use market data websocket for time and sales");
        }

        public Task<Dictionary<string, decimal>> GetFeesAsync()
        {
            throw new NotImplementedException("Use fee estimate endpoint with specific order details");
        }

        public Task<(List<CEOrder> orders, List<CETrade> trades)> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
        {
            throw new NotImplementedException("Lime API historical data not yet implemented");
        }

        public Task<IWebSocket> GetOrdersWebSocketAsync(Action<ExchangeOrderResult> callback)
        {
            throw new NotImplementedException("Use GetAuthenticatedWebsocket() instead");
        }

        public Task<IWebSocket> GetTradesWebSocketAsync(string symbol, Func<KeyValuePair<string, ExchangeTrade>, Task> callback)
        {
            throw new NotImplementedException("Use GetPublicWebsocket() instead");
        }

        public Task<IWebSocket> GetOrderBookWebSocketAsync(string symbol, Action<ExchangeOrderBook> callback)
        {
            throw new NotImplementedException("Use GetPublicWebsocket() instead");
        }

        public ICEPublicWebSocket GetPublicWebsocket()
        {
            throw new NotImplementedException("Lime public websocket not yet implemented");
        }

        private LimeAuthenticatedWebSocket? _authenticatedWebSocket;

        public ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
        {
            if (_authenticatedWebSocket == null)
            {
                _authenticatedWebSocket = new LimeAuthenticatedWebSocket(Configuration, this);
            }
            return _authenticatedWebSocket;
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
                    Symbol = orderBook.Symbol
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
                    Symbol = orderBook.Symbol
                };
            }
        }
    }
}
