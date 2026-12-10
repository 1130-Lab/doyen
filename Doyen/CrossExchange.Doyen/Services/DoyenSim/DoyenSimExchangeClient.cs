using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using Doyen.Protos.V1;
using Doyen.SimClient;
using Grpc.Core;

namespace CrossExchange.Doyen.Services.DoyenSim
{
    /// <summary>
    /// Presents one Doyen sim account as an <see cref="ICrossExchangeClient"/> so the existing
    /// terminal (DOM, charts, order entry, algos) works unchanged against the prop-firm simulator.
    /// Spot-style sides map to perp sides: BuyOpen/BuyClose = buy, SellOpen/SellClose = sell (net position).
    /// </summary>
    internal sealed class DoyenSimExchangeClient : ICrossExchangeClient, IDisposable
    {
        private readonly DoyenSimClient _sim;
        private readonly string? _preferredAccount;
        private readonly Dictionary<string, Instrument> _instruments = new();   // exchange symbol -> instrument
        private readonly Dictionary<string, string> _globalToExchange = new();  // "BTC-USDT" -> "BTCUSDT"
        private DoyenSimPublicWebSocket? _public;
        private DoyenSimAuthenticatedWebSocket? _authenticated;

        public CEExchangeType Exchange => CEExchangeType.Simulated;
        public CEExchange Configuration { get; set; } = new() { Name = CEExchangeType.Simulated, AssetType = CEAssetType.CryptoFutures };
        public bool OrderIdIsClientOrderId => true;

        /// <summary>The sim account this client trades; resolved in <see cref="Initialize"/>.</summary>
        public string AccountId { get; private set; } = string.Empty;

        /// <param name="preferredAccount">Account id or name to use; first account when null or not found.</param>
        public DoyenSimExchangeClient(Uri endpoint, Func<string> accessToken, string? preferredAccount = null)
        {
            _sim = new DoyenSimClient(endpoint, _ => Task.FromResult(accessToken()));
            _preferredAccount = preferredAccount;
        }

        public async Task<bool> Initialize()
        {
            var accounts = await _sim.ListAccountsAsync();
            var account = accounts.FirstOrDefault(a => a.AccountId == _preferredAccount || a.Name == _preferredAccount)
                ?? accounts.FirstOrDefault()
                ?? throw new InvalidOperationException("No simulated accounts are available for this user.");
            AccountId = account.AccountId;

            foreach (var instrument in await _sim.ListInstrumentsAsync())
            {
                _instruments[instrument.Symbol] = instrument;
                _globalToExchange[$"{instrument.BaseAsset}-{instrument.QuoteAsset}"] = instrument.Symbol;
            }
            return true;
        }

        // ---- Symbols ----

        public string GetNormalizedSymbol(string symbol) => symbol;

        public Task<string> GetExchangeSymbolFromGlobalSymbol(string symbol) =>
            Task.FromResult(_globalToExchange.TryGetValue(symbol, out var s) ? s : symbol.Replace("-", ""));

        public Task<string> GetGlobalSymbolFromExchangeSymbol(string symbol) =>
            Task.FromResult(_instruments.TryGetValue(symbol, out var i) ? $"{i.BaseAsset}-{i.QuoteAsset}" : symbol);

        public (string, string) GetDeformattedSymbol(string symbol) =>
            _instruments.TryGetValue(symbol, out var i) ? (i.BaseAsset, i.QuoteAsset) : (symbol, string.Empty);

        // ---- Market data ----

        public async Task<Dictionary<string, CEQuote>> GetSymbolsAsync()
        {
            var quotes = new Dictionary<string, CEQuote>();
            foreach (var symbol in _instruments.Keys)
                quotes[symbol] = await GetQuote(symbol);
            return quotes;
        }

        public async Task<CEQuote> GetQuote(string symbol)
        {
            var quote = new CEQuote { Exchange = Exchange, Symbol = symbol };
            try
            {
                var book = await _sim.MarketData.GetOrderBookAsync(new GetOrderBookRequest { Symbol = symbol, Depth = 1 });
                if (book.Bids.Count > 0) quote.Bid = Wire.ToDecimal(book.Bids[0].Price);
                if (book.Asks.Count > 0) quote.Ask = Wire.ToDecimal(book.Asks[0].Price);
                quote.Last = quote.Bid > 0 && quote.Ask > 0 ? (quote.Bid + quote.Ask) / 2m : quote.Bid + quote.Ask;
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                // No book yet (feed warming up).
            }
            return quote;
        }

        public async Task<CEBook> GetOrderBook(string symbol, decimal levelSize, int maxLevels = 100) =>
            SimMapping.ToCE(await _sim.MarketData.GetOrderBookAsync(new GetOrderBookRequest { Symbol = symbol, Depth = maxLevels }));

        public async Task<IEnumerable<CECandlestick>> GetCandlestickDataAsync(string symbol, int periodSeconds,
            DateTime? startTime = null, DateTime? endTime = null, int? limit = null)
        {
            var request = new GetCandlesRequest
            {
                Symbol = symbol,
                Interval = SimMapping.ToInterval(periodSeconds),
                StartNs = startTime is { } s ? Wire.ToUnixNs(new DateTimeOffset(s.ToUniversalTime())) : 0,
                EndNs = endTime is { } e ? Wire.ToUnixNs(new DateTimeOffset(e.ToUniversalTime())) : 0,
                Limit = limit ?? 0,
            };
            var response = await _sim.MarketData.GetCandlesAsync(request);
            return response.Candles.Select(SimMapping.ToCE).ToList();
        }

        /// <summary>The sim protocol has no recent-trades query yet; the live stream fills time and sales.</summary>
        public Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50) => Task.FromResult(new List<CETrade>());

        public Task<Dictionary<string, decimal>> GetFeesAsync() =>
            Task.FromResult(_instruments.ToDictionary(kv => kv.Key, kv => Wire.ToDecimal(kv.Value.TakerFeeRate)));

        // ---- Account ----

        public async Task<Dictionary<string, decimal>> GetAvailableBalances()
        {
            var account = await _sim.Accounts.GetAccountAsync(new GetAccountRequest { AccountId = AccountId });
            return new Dictionary<string, decimal> { [SimMapping.MarginAsset] = Wire.ToDecimal(account.AvailableBalance) };
        }

        public async Task<decimal> GetAvailableBalance(string symbol) =>
            (await GetAvailableBalances()).GetValueOrDefault(symbol);

        public Task<Dictionary<string, decimal>> GetAvailableTradingBalances() => GetAvailableBalances();

        // ---- Orders ----

        public async Task<CEOrder> SendOrder(string symbol, CEOrderSide side, decimal price, decimal size,
            CEOrderType orderType = CEOrderType.Limit, decimal? stopPrice = null, bool postOnly = false)
        {
            var type = orderType switch
            {
                CEOrderType.Market => OrderType.Market,
                CEOrderType.Stop or CEOrderType.StopMarket => OrderType.StopMarket,
                CEOrderType.StopLimit => OrderType.StopLimit,
                _ => OrderType.Limit,
            };
            var order = await _sim.PlaceOrderAsync(
                AccountId, symbol,
                side is CEOrderSide.BuyOpen or CEOrderSide.BuyClose ? Side.Buy : Side.Sell,
                type, size,
                price: type is OrderType.Limit or OrderType.StopLimit ? price : null,
                stopPrice: stopPrice,
                timeInForce: postOnly ? TimeInForce.PostOnly : TimeInForce.Gtc);
            return SimMapping.ToCE(order);
        }

        public async Task<bool> CancelOrder(string orderId)
        {
            try
            {
                await _sim.CancelOrderAsync(AccountId, orderId);
                return true;
            }
            catch (RpcException ex) when (ex.StatusCode is StatusCode.NotFound or StatusCode.FailedPrecondition)
            {
                return false;
            }
        }

        public Task CancelOrder(string orderId, string marketSymbol) => CancelOrder(orderId);

        public Task CancelOrders() => _sim.CancelAllOrdersAsync(AccountId);

        public Task CancelAllOrders() => _sim.CancelAllOrdersAsync(AccountId);

        public async Task<List<CEOrder>> GetOpenOrdersAsync() =>
            (await _sim.GetOpenOrdersAsync(AccountId)).Select(SimMapping.ToCE).ToList();

        public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol) =>
            (await _sim.GetOpenOrdersAsync(AccountId, symbol)).Select(SimMapping.ToCE).ToList();

        public async Task<(List<CEOrder> orders, List<CETrade> trades)> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
        {
            var page = new PageRequest
            {
                Limit = 1000,
                StartNs = afterDate is { } d ? Wire.ToUnixNs(new DateTimeOffset(d.ToUniversalTime())) : 0,
            };
            var orders = await _sim.Trading.GetOrderHistoryAsync(new GetOrderHistoryRequest { AccountId = AccountId, Page = page });
            var fills = await _sim.Trading.GetFillsAsync(new GetFillsRequest { AccountId = AccountId, Page = page });
            return (orders.Orders.Select(SimMapping.ToCE).ToList(), fills.Fills.Select(SimMapping.ToCE).ToList());
        }

        // ---- Streams ----

        public ICEPublicWebSocket GetPublicWebsocket() => _public ??= new DoyenSimPublicWebSocket(_sim);

        public ICEAuthenticatedWebSocket GetAuthenticatedWebsocket() =>
            _authenticated ??= new DoyenSimAuthenticatedWebSocket(_sim, () => AccountId);

        public void Dispose() => _sim.Dispose();
    }
}
