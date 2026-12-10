using CrossExchange.Models.Enums;
using ExchangeSharp;

namespace CrossExchange.Models.Interfaces
{
    public interface ICrossExchangeClient
    {
        CEExchangeType Exchange { get; }

        CEExchange Configuration { get; set; }

        bool OrderIdIsClientOrderId { get; }

        string GetNormalizedSymbol(string symbol) { throw new NotImplementedException(); }

        Task<string> GetExchangeSymbolFromGlobalSymbol(string symbol) { throw new NotImplementedException(); }

        Task<string> GetGlobalSymbolFromExchangeSymbol(string symbol) { throw new NotImplementedException(); }

        (string, string) GetDeformattedSymbol(string symbol) { throw new NotImplementedException(); }

        Task<bool> Initialize() { throw new NotImplementedException(); }

        Task<IEnumerable<CECandlestick>> GetCandlestickDataAsync(string symbol, int periodSeconds, DateTime? startTime = null, DateTime? endTime = null, int? limit = null) { throw new NotImplementedException(); }

        Task<CEQuote> GetQuote(string symbol) { throw new NotImplementedException(); }

        Task<Dictionary<string, CEQuote>> GetSymbolsAsync() { throw new NotImplementedException(); }

        Task<CEBook> GetOrderBook(string symbol, decimal levelSize, int maxLevels = 100) { throw new NotImplementedException(); }

        Task<CETopOfBook> GetTopOfBook(CEBookLevelSide side, string symbol, decimal levelSize = 0.005m, int maxLevels = 100) { throw new NotImplementedException(); }

        Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50) { throw new NotImplementedException(); }

        Task<Dictionary<string, decimal>> GetFeesAsync() { throw new NotImplementedException(); }

        Task<Dictionary<string, decimal>> GetAvailableBalances() { throw new NotImplementedException(); }

        Task<decimal> GetAvailableBalance(string symbol) { throw new NotImplementedException(); }

        Task<Dictionary<string, decimal>> GetAvailableTradingBalances() { throw new NotImplementedException(); }

        Task<bool> CancelOrder(string orderId) { throw new NotImplementedException(); }

        Task CancelOrder(string orderId, string marketSymbol) { throw new NotImplementedException(); }

        Task CancelOrders() { throw new NotImplementedException(); }

        Task CancelAllOrders() { throw new NotImplementedException(); }

        Task<CEOrder> SendOrder(string symbol, CEOrderSide side, decimal price, decimal size, CEOrderType orderType = CEOrderType.Limit, decimal? stopPrice = null, bool postOnly = false) { throw new NotImplementedException(); }

        Task<IWebSocket> GetOrdersWebSocketAsync(Action<ExchangeOrderResult> callback) { throw new NotImplementedException(); }

        Task<List<CEOrder>> GetOpenOrdersAsync() { throw new NotImplementedException(); }

        Task<List<CEOrder>> GetOpenOrdersAsync(string symbol) { throw new NotImplementedException(); }
        
        Task<(List<CEOrder> orders, List<CETrade> trades)> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null) { throw new NotImplementedException(); }

        Task<IWebSocket> GetTradesWebSocketAsync(string symbol, Func<KeyValuePair<string, ExchangeTrade>, Task> callback) { throw new NotImplementedException(); }

        Task<IWebSocket> GetOrderBookWebSocketAsync(string symbol, Action<ExchangeOrderBook> callback) { throw new NotImplementedException(); }

        ICEPublicWebSocket GetPublicWebsocket() { throw new NotImplementedException(); }

        ICEAuthenticatedWebSocket GetAuthenticatedWebsocket() { throw new NotImplementedException(); }

        // Event methods
        CEBook ProcessOrderBookByAssetSize(ExchangeOrderBook data, decimal levelSize) { throw new NotImplementedException(); }

        CETopOfBook ProcessTopOfBook(CEBook orderBook, CEBookLevelSide side) { throw new NotImplementedException(); }
    }

}
