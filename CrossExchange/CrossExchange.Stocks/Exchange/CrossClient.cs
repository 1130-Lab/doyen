using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using ExchangeSharp;

namespace CrossExchange.Stocks.Exchange
{
    /// <summary>
    /// Cross-exchange client that uses different sources for data and order execution.
    /// </summary>
    public class CrossClient : ICrossExchangeClient
    {
        public CEExchangeType Exchange => CEExchangeType.Cross;

        public CEExchange Configuration { get; set; }

        public bool OrderIdIsClientOrderId => TraderClient.OrderIdIsClientOrderId;

        public readonly ICrossExchangeClient DataClient;
        public readonly ICrossExchangeClient TraderClient;

        public CrossClient(ICrossExchangeClient dataClient, ICrossExchangeClient ibkrOrderClient)
        {
            Configuration = GetDefaultConfiguration();
            DataClient = dataClient;
            TraderClient = ibkrOrderClient;
        }

        private CEExchange GetDefaultConfiguration()
        {
            return new CEExchange()
            {
                Name = CEExchangeType.Cross,
                AssetType = CEAssetType.Stock,
                PairFormat = "{base}",
            };
        }

        #region Initialization

        public async Task<bool> Initialize()
        {
            // Initialize both clients
            var schwabInit = await DataClient.Initialize();
            var ibkrInit = await TraderClient.Initialize();

            return schwabInit && ibkrInit;
        }

        #endregion

        #region Symbol Management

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

        #endregion

        #region Market Data - Data Client

        public async Task<IEnumerable<CECandlestick>> GetCandlestickDataAsync(
            string symbol,
            int periodSeconds,
            DateTime? startTime = null,
            DateTime? endTime = null,
            int? limit = null
        )
        {
            return await DataClient.GetCandlestickDataAsync(
                symbol,
                periodSeconds,
                startTime,
                endTime,
                limit
            );
        }

        public async Task<CEQuote> GetQuote(string symbol)
        {
            return await DataClient.GetQuote(symbol);
        }

        public async Task<Dictionary<string, CEQuote>> GetSymbolsAsync()
        {
            return await DataClient.GetSymbolsAsync();
        }

        public async Task<CEBook> GetOrderBook(
            string symbol,
            decimal levelSize,
            int maxLevels = 100
        )
        {
            return await DataClient.GetOrderBook(symbol, levelSize, maxLevels);
        }

        public async Task<CETopOfBook> GetTopOfBook(
            CEBookLevelSide side,
            string symbol,
            decimal levelSize = 0.005m,
            int maxLevels = 100
        )
        {
            return await DataClient.GetTopOfBook(side, symbol, levelSize, maxLevels);
        }

        public async Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50)
        {
            return await DataClient.GetTimeAndSales(symbol, limit);
        }

        public async Task<Dictionary<string, decimal>> GetFeesAsync()
        {
            // Combine fees from both exchanges if needed, or return a default
            return await DataClient.GetFeesAsync();
        }

        public async Task<IWebSocket> GetTradesWebSocketAsync(
            string symbol,
            Func<KeyValuePair<string, ExchangeTrade>, Task> callback
        )
        {
            return await DataClient.GetTradesWebSocketAsync(symbol, callback);
        }

        public async Task<IWebSocket> GetOrderBookWebSocketAsync(
            string symbol,
            Action<ExchangeOrderBook> callback
        )
        {
            return await DataClient.GetOrderBookWebSocketAsync(symbol, callback);
        }

        public ICEPublicWebSocket GetPublicWebsocket()
        {
            // Return data client's public websocket for market data
            return DataClient.GetPublicWebsocket();
        }

        public CEBook ProcessOrderBookByAssetSize(ExchangeOrderBook data, decimal levelSize)
        {
            return DataClient.ProcessOrderBookByAssetSize(data, levelSize);
        }

        public CETopOfBook ProcessTopOfBook(CEBook orderBook, CEBookLevelSide side)
        {
            return DataClient.ProcessTopOfBook(orderBook, side);
        }

        #endregion

        #region Account & Balance - Trader Client

        public async Task<Dictionary<string, decimal>> GetAvailableBalances()
        {
            return await TraderClient.GetAvailableBalances();
        }

        public async Task<decimal> GetAvailableBalance(string symbol)
        {
            return await TraderClient.GetAvailableBalance(symbol);
        }

        public async Task<Dictionary<string, decimal>> GetAvailableTradingBalances()
        {
            return await TraderClient.GetAvailableTradingBalances();
        }

        #endregion

        #region Order Management - Trader Client

        public async Task<bool> CancelOrder(string orderId)
        {
            return await TraderClient.CancelOrder(orderId);
        }

        public async Task CancelOrder(string orderId, string marketSymbol)
        {
            await TraderClient.CancelOrder(orderId, marketSymbol);
        }

        public async Task CancelOrders()
        {
            await TraderClient.CancelOrders();
        }

        public async Task CancelAllOrders()
        {
            await TraderClient.CancelAllOrders();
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
            return await TraderClient.SendOrder(
                symbol,
                side,
                price,
                size,
                orderType,
                stopPrice,
                postOnly
            );
        }

        public async Task<IWebSocket> GetOrdersWebSocketAsync(Action<ExchangeOrderResult> callback)
        {
            return await TraderClient.GetOrdersWebSocketAsync(callback);
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync()
        {
            return await TraderClient.GetOpenOrdersAsync();
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol)
        {
            return await TraderClient.GetOpenOrdersAsync(symbol);
        }

        public async Task<(
            List<CEOrder> orders,
            List<CETrade> trades
        )> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
        {
            return await TraderClient.GetHistoricalOrdersAndTradesAsync(afterDate);
        }

        public ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
        {
            // Return trader client's authenticated websocket for order management
            return TraderClient.GetAuthenticatedWebsocket();
        }

        #endregion
    }
}
