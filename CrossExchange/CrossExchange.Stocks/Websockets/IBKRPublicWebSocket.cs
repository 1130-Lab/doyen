using System.Collections.Concurrent;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Exchange;
using CrossExchange.Websockets;
using IBApi;
using Serilog;

namespace CrossExchange.Stocks.Websockets
{
    internal class IBKRSymbolInfo
    {
        public string Symbol { get; set; } = string.Empty;
        public string SecType { get; set; } = "STK";
        public string Exchange { get; set; } = "IDEALPRO";
        public string Currency { get; set; } = "USD";
    }

    /// <summary>
    /// IBKR Public WebSocket adapter that uses TWS API market data subscriptions
    /// </summary>
    public class IBKRPublicWebSocket : CEWebSocketPublic
    {
        private IBKRClient? _client;
        private ConcurrentDictionary<string, int> _marketDataSubscriptions =
            new ConcurrentDictionary<string, int>();
        private ConcurrentDictionary<string, int> _depthSubscriptions =
            new ConcurrentDictionary<string, int>();
        private ConcurrentDictionary<string, int> _tickByTickSubscriptions =
            new ConcurrentDictionary<string, int>();
        private ConcurrentDictionary<string, int> _historicalDataSubscriptions =
            new ConcurrentDictionary<string, int>();
        private ConcurrentDictionary<string, Contract> _pairToContract =
            new ConcurrentDictionary<string, Contract>();

        public IBKRPublicWebSocket(CEExchange config, string url = "protobuf")
            : base(config, url)
        {
            Depth = 3;
        }

        public void SetClient(IBKRClient client)
        {
            _client = client;
        }

        public override async Task ConnectAsync()
        {
            if (_client == null || _client.Client == null || !_client.Client.IsConnected())
                throw new InvalidOperationException("IBKR client not connected");
            // No explicit connect needed, as market data subscriptions are done via TWS API
            await Task.CompletedTask;
        }

        public override async Task DisconnectAsync()
        {
            // Unsubscribe from all market data
            foreach (var sub in _marketDataSubscriptions)
            {
                _client?.Client?.cancelMktData(sub.Value);
            }
            foreach (var sub in _depthSubscriptions)
            {
                _client?.Client?.cancelMktDepth(sub.Value, false);
            }
            foreach (var sub in _tickByTickSubscriptions)
            {
                _client?.Client?.cancelTickByTickData(sub.Value);
            }

            _marketDataSubscriptions.Clear();
            _depthSubscriptions.Clear();
            _tickByTickSubscriptions.Clear();
            _historicalDataSubscriptions.Clear();

            await Task.CompletedTask;
        }

        public override string GetSymbolFromGlobal(string symbol)
        {
            return symbol.ToUpperInvariant();
        }

        public override Task<WebsocketRequestResult> SubscribeCandlesticksAsync(
            string pair,
            int periodSeconds
        )
        {
            if (_client == null || _client.Client == null || !_client.Client.IsConnected())
                return Task.FromResult(
                    new WebsocketRequestResult
                    {
                        Success = false,
                        Exception = new InvalidOperationException("IBKR client not connected"),
                    }
                );

            try
            {
                var contract = GetOrCreateContract(pair, "USD");
                var reqId = _client.GetNextRequestId();
                _historicalDataSubscriptions[contract.Symbol] = reqId;
                _client._tickerIdToSymbol[reqId] = contract.Symbol;

                // Request real-time bars (5-second bars)
                _client.Client.reqRealTimeBars(
                    reqId,
                    contract,
                    5,
                    "TRADES",
                    false,
                    new List<TagValue>()
                );

                Log.Information(
                    "IBKR: Subscribed to candlesticks for {Symbol}, period {Period}s",
                    contract.Symbol,
                    periodSeconds
                );
                return Task.FromResult(new WebsocketRequestResult { Success = true });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "IBKR: Failed to subscribe to candlesticks for {Symbol}", pair);
                return Task.FromResult(
                    new WebsocketRequestResult { Success = false, Exception = ex }
                );
            }
        }

        public override Task<WebsocketRequestResult> UnsubscribeCandlesticksAsync(
            string pair,
            int periodSeconds
        )
        {
            if (_historicalDataSubscriptions.TryRemove(pair, out var reqId))
            {
                _client?.Client?.cancelRealTimeBars(reqId);
                _client?._tickerIdToSymbol.TryRemove(reqId, out _);
                Log.Information("IBKR: Unsubscribed from candlesticks for {Symbol}", pair);
            }
            return Task.FromResult(new WebsocketRequestResult { Success = true });
        }

        public override async Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair)
        {
            if (_client == null || _client.Client == null || !_client.Client.IsConnected())
                return new WebsocketRequestResult
                {
                    Success = false,
                    Exception = new InvalidOperationException("IBKR client not connected"),
                };

            try
            {
                var contract = GetOrCreateContract(pair, "USD");

                var reqId = _client.GetNextRequestId();
                _depthSubscriptions[contract.Symbol] = reqId;
                _client._tickerIdToSymbol[reqId] = contract.Symbol;

                // Subscribe to market depth
                _client.RequestMarketDepth(
                    reqId,
                    contract,
                    Depth,
                    contract.Exchange == "SMART",
                    null
                );

                // Initialize book
                Books[contract.Symbol] = new CEBook(CEExchangeType.IBKR)
                {
                    Symbol = contract.Symbol,
                };

                Log.Information(
                    "IBKR: Subscribed to order book for {Symbol}, depth {Depth}",
                    contract.Symbol,
                    Depth
                );
                return new WebsocketRequestResult { Success = true };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "IBKR: Failed to subscribe to order book for {Symbol}", pair);
                return new WebsocketRequestResult { Success = false, Exception = ex };
            }
        }

        public override Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair)
        {
            if (_depthSubscriptions.TryRemove(pair, out var reqId))
            {
                _client?.Client?.cancelMktDepth(reqId, false);
                _client?._tickerIdToSymbol.TryRemove(reqId, out _);
                Books.Remove(pair);
                Log.Information("IBKR: Unsubscribed from order book for {Symbol}", pair);
            }
            return Task.FromResult(new WebsocketRequestResult { Success = true });
        }

        public override Task<WebsocketRequestResult> SubscribeTradesAsync(string pair)
        {
            if (_client == null || _client.Client == null || !_client.Client.IsConnected())
                return Task.FromResult(
                    new WebsocketRequestResult
                    {
                        Success = false,
                        Exception = new InvalidOperationException("IBKR client not connected"),
                    }
                );

            try
            {
                var contract = GetOrCreateContract(pair, "USD");

                var reqId = _client.GetNextRequestId();
                _tickByTickSubscriptions[contract.Symbol] = reqId;
                _client._tickerIdToSymbol[reqId] = contract.Symbol;

                // Subscribe to tick-by-tick all last (trades)
                _client.Client.reqTickByTickData(reqId, contract, "AllLast", 0, false);

                Log.Information("IBKR: Subscribed to trades for {Symbol}", contract.Symbol);
                return Task.FromResult(new WebsocketRequestResult { Success = true });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "IBKR: Failed to subscribe to trades for {Symbol}", pair);
                return Task.FromResult(
                    new WebsocketRequestResult { Success = false, Exception = ex }
                );
            }
        }

        public override Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair)
        {
            if (_tickByTickSubscriptions.TryRemove(pair, out var reqId))
            {
                _client?.Client?.cancelTickByTickData(reqId);
                _client?._tickerIdToSymbol.TryRemove(reqId, out _);
                Log.Information("IBKR: Unsubscribed from trades for {Symbol}", pair);
            }
            return Task.FromResult(new WebsocketRequestResult { Success = true });
        }

        public override Task<WebsocketRequestResult> SubscribeLevel2Async(string pair)
        {
            // For IBKR, Level 2 is the same as order book with market depth
            return SubscribeOrderBookAsync(pair);
        }

        public override Task<WebsocketRequestResult> UnsubscribeLevel2Async(string pair)
        {
            return UnsubscribeOrderBookAsync(pair);
        }

        // Internal dispatch methods called from IBKRClient EWrapper callbacks

        internal void DispatchTickPrice(
            int tickerId,
            string symbol,
            int field,
            double price,
            TickAttrib attribs
        )
        {
            // Market data updates are handled by IBKRClient and stored in _quotes
        }

        internal void DispatchTickSize(int tickerId, string symbol, int field, decimal size)
        {
            // Size updates handled by IBKRClient
        }

        internal void DispatchTickString(int tickerId, string symbol, int field, string value)
        {
            // String updates handled by IBKRClient
        }

        internal void DispatchMarketDepth(
            int tickerId,
            string symbol,
            int position,
            int operation,
            int side,
            double price,
            decimal size,
            string? marketMaker,
            bool isSmartDepth
        )
        {
            if (!Books.TryGetValue(symbol, out var book))
                return;

            // operation: 0=insert, 1=update, 2=delete
            // side: 0=ask, 1=bid
            if (side == 1) // Bid
            {
                if (operation == 2) // Delete
                    book.AddOrUpdateBid(CEExchangeType.IBKR, symbol, (decimal)price, 0);
                else
                    book.AddOrUpdateBid(CEExchangeType.IBKR, symbol, (decimal)price, size);
            }
            else // Ask
            {
                if (operation == 2) // Delete
                    book.AddOrUpdateAsk(CEExchangeType.IBKR, symbol, (decimal)price, 0);
                else
                    book.AddOrUpdateAsk(CEExchangeType.IBKR, symbol, (decimal)price, size);
            }

            OrderBookUpdate?.Invoke(book);
        }

        internal void DispatchTickByTickTrade(
            int reqId,
            string symbol,
            long time,
            double price,
            decimal size,
            int tickType,
            TickAttribLast tickAttribLast,
            string exchange,
            string specialConditions
        )
        {
            var trade = new CETrade
            {
                Exchange = CEExchangeType.IBKR,
                Symbol = symbol,
                Price = (decimal)price,
                Size = size,
                Side = CETradeSide.Unknown, // IBKR doesn't provide side in tick-by-tick
                Timestamp = DateTimeOffset.FromUnixTimeSeconds(time).UtcDateTime,
                ReceivedTimestamp = DateTime.UtcNow,
            };

            TradeUpdate?.Invoke(trade);
        }

        internal void DispatchTickByTickBidAsk(
            int reqId,
            string symbol,
            long time,
            double bidPrice,
            double askPrice,
            decimal bidSize,
            decimal askSize,
            TickAttribBidAsk tickAttribBidAsk
        )
        {
            // Could dispatch as quote update if needed
        }

        internal void DispatchHistoricalData(int reqId, string symbol, Bar bar)
        {
            // Historical data for initial load
            var candle = new CECandlestick
            {
                Exchange = CEExchangeType.IBKR,
                Symbol = symbol,
                Open = (decimal)bar.Open,
                High = (decimal)bar.High,
                Low = (decimal)bar.Low,
                Close = (decimal)bar.Close,
                BaseVolume = bar.Volume,
                QuoteVolume = bar.Volume * (decimal)bar.WAP,
                StartTime = DateTime.Parse(bar.Time),
                ReceivedTimestamp = DateTime.UtcNow,
            };

            CandlestickUpdate?.Invoke(candle);
        }

        internal void DispatchHistoricalDataUpdate(int reqId, string symbol, Bar bar)
        {
            DispatchHistoricalData(reqId, symbol, bar);
        }

        internal void DispatchRealtimeBar(
            int reqId,
            string symbol,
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
            var candle = new CECandlestick
            {
                Exchange = CEExchangeType.IBKR,
                Symbol = symbol,
                Open = (decimal)open,
                High = (decimal)high,
                Low = (decimal)low,
                Close = (decimal)close,
                BaseVolume = volume,
                QuoteVolume = volume * WAP,
                StartTime = DateTimeOffset.FromUnixTimeSeconds(date).UtcDateTime,
                EndTime = DateTimeOffset.FromUnixTimeSeconds(date + 5).UtcDateTime, // 5-second bars
                ReceivedTimestamp = DateTime.UtcNow,
            };

            CandlestickUpdate?.Invoke(candle);
        }

        internal Contract GetOrCreateContract(string pair, string currency)
        {
            if (_pairToContract.TryGetValue(pair, out var info))
                return info;
            string[] typeExchangeAndSymbol = pair.Split('-');
            if (typeExchangeAndSymbol.Length < 3)
                throw new ArgumentException("Invalid pair format", nameof(pair));
            string exchange = "IDEALPRO";
            switch (typeExchangeAndSymbol[0])
            {
                case "STK":
                    exchange = "SMART";
                    break;
                case "OPT":
                case "IND":
                    break;
                case "FUT":
                    exchange = "GLOBEX";
                    break;
                case "CASH":
                    exchange = "IDEALPRO";
                    break;
                case "CFD":
                case "BAG":
                default:
                    throw new ArgumentException(
                        "Unsupported security type: " + typeExchangeAndSymbol[1],
                        nameof(pair)
                    );
            }
            return _pairToContract.GetOrAdd(
                pair,
                p => new Contract
                {
                    Symbol = typeExchangeAndSymbol[2],
                    SecType = typeExchangeAndSymbol[0],
                    Exchange = exchange,
                    PrimaryExch = typeExchangeAndSymbol[1],

                    Currency = "USD",
                }
            );
        }
    }
}
