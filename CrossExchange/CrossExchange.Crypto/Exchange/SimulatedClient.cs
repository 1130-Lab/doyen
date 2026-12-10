using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using ExchangeSharp;

namespace CrossExchange.Crypto.Exchange
{
    public class SimulatedClientConfiguration
    {
        public CEAssetType AssetType { get; set; } = CEAssetType.Crypto;
        public int Seed { get; set; } = 1;
        public int ArtificialDelayVarianceMs { get; set; } = 10;
        public int ArtificialDelayMs { get; set; } = 110;
        public int MaxConcurrentOrders { get; set; } = 10;
        public decimal TradingFeePercentage { get; set; }
        public decimal TradingFeeFlat { get; set; }
        public int MaxOrdersPerSecond { get; set; } = (int)(1000m / 50m);
        public decimal MinimumOrderSize { get; set; } = 1.00m;
        public decimal SlippagePercentage { get; set; } = 0.0m;
    }

    public class SimulatedClient : ICrossExchangeClient
    {
        public CEExchangeType Exchange => CEExchangeType.Simulated;

        public CEExchange Configuration { get; set; }

        public bool OrderIdIsClientOrderId => true;

        private readonly Dictionary<string, CEOrder> _openOrders =
            new Dictionary<string, CEOrder>();

        private readonly List<CEOrder> _orderHistory = new List<CEOrder>();
        private readonly List<CETrade> _tradeHistory = new List<CETrade>();
        private readonly CEAccountBalance _accountBalance = new CEAccountBalance
        {
            Balances = new Dictionary<string, CEAssetBalance>(),
        };

        private readonly SimulatedClientConfiguration _simulationConfig;
        private readonly bool _hasArtificialDelay;
        private readonly bool _hasArtificialDelayVariance;
        private readonly Random _rng;
        private ulong _orderIdCounter = 1;

        private readonly SimulatedAuthenticatedWebSocket _authenticatedWebSocket =
            new SimulatedAuthenticatedWebSocket();

        private readonly SimulatedPublicWebSocket _publicWebSocket =
            new SimulatedPublicWebSocket();

        public SimulatedClient(SimulatedClientConfiguration configuration)
        {
            _simulationConfig = configuration;
            Configuration = GetDefaultConfiguration(configuration.AssetType);
            _hasArtificialDelay = _simulationConfig.ArtificialDelayMs > 0;
            _hasArtificialDelayVariance = _simulationConfig.ArtificialDelayVarianceMs > 0;
            _rng = new Random(_simulationConfig.Seed);
        }

        private ulong GetNextOrderId()
        {
            return Interlocked.Increment(ref _orderIdCounter);
        }

        private CEExchange GetDefaultConfiguration(CEAssetType assetType)
        {
            return new CEExchange() { Name = CEExchangeType.Simulated, AssetType = assetType };
        }

        public void SetAccountBalances(Dictionary<string, CEAssetBalance> assetBalances)
        {
            _accountBalance.Timestamp = DateTime.UtcNow;
            _accountBalance.Balances = assetBalances;
        }

        public async Task SimulateDelay()
        {
            if (_hasArtificialDelay)
            {
                if (_hasArtificialDelayVariance)
                {
                    var variance = _rng.Next(
                        -_simulationConfig.ArtificialDelayVarianceMs,
                        _simulationConfig.ArtificialDelayVarianceMs
                    );
                    await Task.Delay(_simulationConfig.ArtificialDelayMs + variance);
                }
                else
                {
                    await Task.Delay(_simulationConfig.ArtificialDelayMs);
                }
            }
        }

        #region Initialization

        public Task<bool> Initialize()
        {
            _openOrders.Clear();
            _orderHistory.Clear();
            _tradeHistory.Clear();
            _accountBalance.Balances.Clear();
            _accountBalance.Timestamp = DateTime.UtcNow;
            _accountBalance.Exchange = CEExchangeType.Simulated;
            return Task.FromResult(true);
        }

        #endregion

        #region Symbol Management

        public string GetNormalizedSymbol(string symbol) => symbol;

        public Task<string> GetExchangeSymbolFromGlobalSymbol(string symbol) =>
            Task.FromResult(symbol);

        public Task<string> GetGlobalSymbolFromExchangeSymbol(string symbol) =>
            Task.FromResult(symbol);

        public (string, string) GetDeformattedSymbol(string symbol)
        {
            var parts = symbol.Split('-');
            return parts.Length >= 2 ? (parts[0], parts[1]) : (symbol, string.Empty);
        }

        #endregion

        #region Market Data

        public Task<IEnumerable<CECandlestick>> GetCandlestickDataAsync(
            string symbol,
            int periodSeconds,
            DateTime? startTime = null,
            DateTime? endTime = null,
            int? limit = null
        ) => throw new NotImplementedException();

        public Task<CEQuote> GetQuote(string symbol) => throw new NotImplementedException();

        public Task<Dictionary<string, CEQuote>> GetSymbolsAsync() =>
            throw new NotImplementedException();

        public Task<CEBook> GetOrderBook(string symbol, decimal levelSize, int maxLevels = 100) =>
            throw new NotImplementedException();

        public Task<CETopOfBook> GetTopOfBook(
            CEBookLevelSide side,
            string symbol,
            decimal levelSize = 0.005m,
            int maxLevels = 100
        ) => throw new NotImplementedException();

        public Task<List<CETrade>> GetTimeAndSales(string symbol, int? limit = 50) =>
            throw new NotImplementedException();

        public Task<Dictionary<string, decimal>> GetFeesAsync() =>
            throw new NotImplementedException();

        public Task<IWebSocket> GetTradesWebSocketAsync(
            string symbol,
            Func<KeyValuePair<string, ExchangeTrade>, Task> callback
        ) => throw new NotImplementedException();

        public Task<IWebSocket> GetOrderBookWebSocketAsync(
            string symbol,
            Action<ExchangeOrderBook> callback
        ) => throw new NotImplementedException();

        public ICEPublicWebSocket GetPublicWebsocket() => _publicWebSocket;

        public CEBook ProcessOrderBookByAssetSize(ExchangeOrderBook data, decimal levelSize) =>
            throw new NotImplementedException();

        public CETopOfBook ProcessTopOfBook(CEBook orderBook, CEBookLevelSide side) =>
            throw new NotImplementedException();

        #endregion

        #region Account & Balance - Trader Client

        public async Task<Dictionary<string, decimal>> GetAvailableBalances()
        {
            await SimulateDelay();
            return _accountBalance.Balances.ToDictionary(t => t.Key, t => t.Value.Available);
        }

        public async Task<decimal> GetAvailableBalance(string symbol)
        {
            await SimulateDelay();
            return _accountBalance.Balances.TryGetValue(symbol, out var balance)
                ? balance.Available
                : 0m;
        }

        public async Task<Dictionary<string, decimal>> GetAvailableTradingBalances()
        {
            return await GetAvailableBalances();
        }

        #endregion

        #region Order Management - Trader Client

        private async Task<bool> SimulatedOrderCancel(string orderId)
        {
            if (_openOrders.TryGetValue(orderId, out var order))
            {
                _openOrders.Remove(orderId);
                order.Status = CEOrderStatus.Cancelled;
                order.CompleteTimeStamp = DateTime.UtcNow;
                _orderHistory.Add(order);
                return true;
            }
            return false;
        }

        public async Task<bool> CancelOrder(string orderId)
        {
            await SimulateDelay();
            return await SimulatedOrderCancel(orderId);
        }

        public async Task CancelOrder(string orderId, string marketSymbol)
        {
            await SimulateDelay();
            await SimulatedOrderCancel(orderId);
        }

        public async Task CancelOrders()
        {
            await SimulateDelay();
            foreach (var orderId in _openOrders.Keys.ToList())
            {
                await SimulatedOrderCancel(orderId);
            }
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
            await SimulateDelay();
            string orderId =
                $"SIM{CEExchangeType.Simulated}{GetNextOrderId().ToString("00000000")}";
            CEOrder order = new CEOrder()
            {
                Symbol = symbol,
                Exchange = CEExchangeType.Simulated,
                TimeStamp = DateTime.UtcNow,
                Type = orderType,
                Side = side,
                OrderId = orderId,
                ClientOrderId = orderId,
                Price = price,
                Size = size,
                Status = CEOrderStatus.Opening,
            };
            decimal notional = price * size;
            if (notional < _simulationConfig.MinimumOrderSize)
            {
                order.Status = CEOrderStatus.Rejected;
                order.CompleteTimeStamp = DateTime.UtcNow;
                _orderHistory.Add(order);
                return order;
            }
            CEAssetBalance availableBalance = _simulationConfig.AssetType switch
            {
                CEAssetType.Crypto => GetSimulatedBalanceCrypto(symbol, side),
                _ => throw new InvalidDataException("Unsupported asset type"),
            };
            if (notional > availableBalance.Available)
            {
                order.Status = CEOrderStatus.Rejected;
                order.CompleteTimeStamp = DateTime.UtcNow;
                _orderHistory.Add(order);
                return order;
            }
            AdjustLockedSimulatedBalanceCrypto(availableBalance, notional);
            order.Status = CEOrderStatus.Open;
            _openOrders.Add(orderId, order);
            _orderHistory.Add(order);
            return order;
        }

        public void FillOrder(string orderId, decimal fillPrice, decimal fillSize)
        {
            if (_openOrders.TryGetValue(orderId, out var order))
            {
                order.FillPrice = fillPrice;
                order.SizeFilled += fillSize;
                if (order.SizeFilled >= order.Size)
                {
                    order.Status = CEOrderStatus.Filled;
                    order.CompleteTimeStamp = DateTime.UtcNow;
                    _openOrders.Remove(orderId);
                }
                else
                {
                    order.Status = CEOrderStatus.PartiallyFilled;
                }
                var balance = GetSimulatedBalanceCrypto(order.Symbol, order.Side);
                switch (order.Side)
                {
                    case CEOrderSide.BuyOpen:
                        AdjustLockedSimulatedBalanceCrypto(balance, -fillPrice * fillSize);
                        break;
                    case CEOrderSide.SellClose:
                        AdjustLockedSimulatedBalanceCrypto(balance, -fillSize);
                        break;
                }
                _authenticatedWebSocket.PublishOrder(order);
                CETrade execution = new CETrade()
                {
                    Symbol = order.Symbol,
                    Exchange = order.Exchange,
                    Price = fillPrice,
                    Size = fillSize,
                    Timestamp = DateTime.UtcNow,
                    Side =
                        order.Side == CEOrderSide.BuyOpen || order.Side == CEOrderSide.BuyClose
                            ? CETradeSide.Buy
                            : CETradeSide.Sell,
                };
                _tradeHistory.Add(execution);
                _authenticatedWebSocket.PublishTrade(execution);
            }
        }

        public CEAssetBalance CreateSimulatedBalance(string asset, decimal amount)
        {
            if (_accountBalance.Balances.TryGetValue(asset, out var existingBalance))
            {
                existingBalance.Available = amount;
                return existingBalance;
            }
            else
            {
                CEAssetBalance balance = new CEAssetBalance() { Available = amount };
                _accountBalance.Balances.Add(asset, balance);
                return _accountBalance.Balances[asset];
            }
        }

        public void AdjustLockedSimulatedBalanceCrypto(string asset, decimal amount)
        {
            if (_accountBalance.Balances.TryGetValue(asset, out var balance))
            {
                AdjustLockedSimulatedBalanceCrypto(balance, amount);
            }
            else
            {
                _accountBalance.Balances[asset] = new CEAssetBalance()
                {
                    Available = -amount,
                    Locked = amount,
                };
            }
        }

        private void AdjustLockedSimulatedBalanceCrypto(CEAssetBalance balance, decimal amount)
        {
            balance.Available -= amount;
            balance.Locked += amount;
        }

        public void AdjustAvailableSimulatedBalanceCrypto(
            string asset,
            decimal amount,
            bool wasLocked
        )
        {
            if (_accountBalance.Balances.TryGetValue(asset, out var balance))
            {
                if (wasLocked)
                {
                    AdjustLockedSimulatedBalanceCrypto(balance, -amount);
                }
                else
                {
                    AdjustAvailableSimulatedBalanceCrypto(balance, amount);
                }
            }
            else
            {
                _accountBalance.Balances[asset] = new CEAssetBalance() { Available = amount };
            }
        }

        private void AdjustAvailableSimulatedBalanceCrypto(CEAssetBalance balance, decimal amount)
        {
            balance.Available += amount;
        }

        private CEAssetBalance GetSimulatedBalanceCrypto(string symbol, CEOrderSide side)
        {
            string[] parts = symbol.Split('-');
            if (parts.Length <= 1)
            {
                throw new InvalidDataException("Invalid symbol format.");
            }
            switch (side)
            {
                case CEOrderSide.BuyOpen:
                    string quoteAsset = parts[1];
                    return _accountBalance.Balances.TryGetValue(quoteAsset, out var quoteBalance)
                        ? quoteBalance
                        : CreateSimulatedBalance(quoteAsset, 0m);
                case CEOrderSide.SellClose:
                    string baseAsset = parts[0];
                    return _accountBalance.Balances.TryGetValue(baseAsset, out var baseBalance)
                        ? baseBalance
                        : CreateSimulatedBalance(baseAsset, 0m);
                default:
                    throw new InvalidDataException("Unsupported order side for balance retrieval.");
            }
        }

        public async Task<IWebSocket> GetOrdersWebSocketAsync(Action<ExchangeOrderResult> callback)
        {
            throw new NotImplementedException(
                "Simulated exchange does not use this websocket callback."
            );
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync()
        {
            return await Task.FromResult(_openOrders.Values.ToList());
        }

        public async Task<List<CEOrder>> GetOpenOrdersAsync(string symbol)
        {
            return await Task.FromResult(
                _openOrders.Values.Where(o => o.Symbol == symbol).ToList()
            );
        }

        public async Task<(
            List<CEOrder> orders,
            List<CETrade> trades
        )> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
        {
            return await Task.FromResult(
                (
                    _orderHistory
                        .Where(o => !afterDate.HasValue || o.TimeStamp > afterDate.Value)
                        .ToList(),
                    _tradeHistory
                        .Where(t => !afterDate.HasValue || t.Timestamp > afterDate.Value)
                        .ToList()
                )
            );
        }

        public ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
        {
            return _authenticatedWebSocket;
        }

        #endregion
    }
}
