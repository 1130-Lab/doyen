using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Doyen.Protos.V1;
using Doyen.SimClient;
using Serilog;

namespace CrossExchange.Doyen.Services.DoyenSim
{
    /// <summary>Shared no-op plumbing for the CrossExchange websocket interface.</summary>
    internal abstract class DoyenSimWebSocketBase : ICEWebSocket
    {
        public event Action<ICEWebSocket>? OnConnected;
        public event Action<ICEWebSocket>? OnDisconnected;
        public event Action<ICEWebSocket, string> OnMessageReceived = delegate { };

        public CEExchangeType Exchange => SimMapping.Exchange;
        public abstract string? Name { get; }
        public CEWebSocketState State { get; protected set; } = CEWebSocketState.None;
        public int RequestTimeoutMs { get; set; } = 10_000;
        public Dictionary<string, string> ExchangeSymbolMapping { get; } = new();

        public virtual Task ConnectAsync()
        {
            State = CEWebSocketState.Connected;
            OnConnected?.Invoke(this);
            return Task.CompletedTask;
        }

        public virtual Task StartAsync() => Task.CompletedTask;

        public virtual Task DisconnectAsync()
        {
            State = CEWebSocketState.Disconnected;
            OnDisconnected?.Invoke(this);
            return Task.CompletedTask;
        }

        public Task<WebsocketRequestResult> SendRequestAsync(string json, CancellationTokenSource? cancellationToken = null) =>
            Task.FromResult(new WebsocketRequestResult { Success = false, Exception = new NotSupportedException("Raw requests are not supported by the sim protocol.") });

        public string GetSymbolFromGlobal(string symbol) => symbol.Replace("-", "");

        protected static Task<WebsocketRequestResult> Ok() => Task.FromResult(new WebsocketRequestResult { Success = true });
    }

    /// <summary>
    /// Market data over gRPC. The server stream has a fixed subscription, so any subscribe/unsubscribe
    /// restarts the streams with the new symbol sets (one stream for book+trades, one per candle interval).
    /// </summary>
    internal sealed class DoyenSimPublicWebSocket : DoyenSimWebSocketBase, ICEPublicWebSocket
    {
        private const int BookDepth = 20;

        private readonly DoyenSimClient _sim;
        private readonly object _gate = new();
        private readonly HashSet<string> _books = new();
        private readonly HashSet<string> _trades = new();
        private readonly Dictionary<Interval, HashSet<string>> _candles = new();
        private CancellationTokenSource? _streams;

        public DoyenSimPublicWebSocket(DoyenSimClient sim) => _sim = sim;

        public override string? Name => "DoyenSimPublic";
        public bool ProcessDataEvents { get; set; } = true;
        public Action<CECandlestick>? CandlestickUpdate { get; set; }
        public Action<CEBook>? OrderBookUpdate { get; set; }
        public Action<CETrade>? TradeUpdate { get; set; }
        public Dictionary<string, CEBook> Books { get; set; } = new();
        public int Depth { get; set; } = BookDepth;
        public bool IsSnapshotOnly { get; set; } = true;

        public override Task ConnectAsync()
        {
            Restart();
            return base.ConnectAsync();
        }

        public override Task DisconnectAsync()
        {
            lock (_gate)
            {
                _streams?.Cancel();
                _streams = null;
            }
            return base.DisconnectAsync();
        }

        public Task<WebsocketRequestResult> SubscribeHeartbeatsAsync() => Ok();
        public Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair) => Change(() => _books.Add(pair));
        public Task<WebsocketRequestResult> SubscribeLevel2Async(string pair) => SubscribeOrderBookAsync(pair);
        public Task<WebsocketRequestResult> SubscribeTradesAsync(string pair) => Change(() => _trades.Add(pair));
        public Task<WebsocketRequestResult> SubscribeCandlesticksAsync(string pair, int periodSeconds) =>
            Change(() => CandleSet(periodSeconds).Add(pair));

        public Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair) => Change(() => _books.Remove(pair));
        public Task<WebsocketRequestResult> UnsubscribeLevel2Async(string pair) => UnsubscribeOrderBookAsync(pair);
        public Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair) => Change(() => _trades.Remove(pair));
        public Task<WebsocketRequestResult> UnsubscribeCandlesticksAsync(string pair, int periodSeconds) =>
            Change(() => CandleSet(periodSeconds).Remove(pair));

        private HashSet<string> CandleSet(int periodSeconds)
        {
            var interval = SimMapping.ToInterval(periodSeconds);
            if (!_candles.TryGetValue(interval, out var set)) _candles[interval] = set = new HashSet<string>();
            return set;
        }

        private Task<WebsocketRequestResult> Change(Func<bool> mutate)
        {
            lock (_gate)
            {
                if (mutate() && State == CEWebSocketState.Connected) Restart();
            }
            return Ok();
        }

        private void Restart()
        {
            lock (_gate)
            {
                _streams?.Cancel();
                _streams = new CancellationTokenSource();
                var ct = _streams.Token;

                var symbols = _books.Union(_trades).ToList();
                if (symbols.Count > 0)
                {
                    var channels = new List<MarketDataChannel>();
                    if (_books.Count > 0) channels.Add(MarketDataChannel.OrderBook);
                    if (_trades.Count > 0) channels.Add(MarketDataChannel.Trades);
                    var books = _books.ToHashSet();
                    var trades = _trades.ToHashSet();

                    var stream = _sim.CreateMarketDataStream(new StreamMarketDataRequest
                    {
                        Symbols = { symbols }, Channels = { channels }, BookDepth = BookDepth,
                    });
                    stream.OrderBook += b => { if (books.Contains(b.Symbol)) PublishBook(SimMapping.ToCE(b)); };
                    stream.Trade += t => { if (trades.Contains(t.Symbol) && ProcessDataEvents) TradeUpdate?.Invoke(SimMapping.ToCE(t)); };
                    Run(stream, ct);
                }

                foreach (var (interval, set) in _candles.Where(kv => kv.Value.Count > 0))
                {
                    var stream = _sim.CreateMarketDataStream(new StreamMarketDataRequest
                    {
                        Symbols = { set }, Channels = { MarketDataChannel.Candles }, CandleInterval = interval,
                    });
                    stream.Candle += c => { if (ProcessDataEvents) CandlestickUpdate?.Invoke(SimMapping.ToCE(c)); };
                    Run(stream, ct);
                }
            }
        }

        private void PublishBook(CEBook book)
        {
            Books[book.Symbol!] = book;
            if (ProcessDataEvents) OrderBookUpdate?.Invoke(book);
        }

        private static void Run(MarketDataStream stream, CancellationToken ct)
        {
            stream.Error += ex => Log.Warning(ex, "Doyen sim market data stream error");
            _ = Task.Run(() => stream.RunAsync(ct), ct);
        }
    }

    /// <summary>Account events (orders, fills, balance) for one sim account.</summary>
    internal sealed class DoyenSimAuthenticatedWebSocket : DoyenSimWebSocketBase, ICEAuthenticatedWebSocket
    {
        private readonly DoyenSimClient _sim;
        private readonly Func<string> _accountId;
        private CancellationTokenSource? _cts;

        public DoyenSimAuthenticatedWebSocket(DoyenSimClient sim, Func<string> accountId)
        {
            _sim = sim;
            _accountId = accountId;
        }

        public override string? Name => "DoyenSimAccount";
        public Action<CEOrder>? OrderUpdate { get; set; }
        public Action<CETrade>? TradeUpdate { get; set; }
        public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

        /// <summary>Raised for challenge rule progress and breaches; not part of the CrossExchange interface.</summary>
        public event Action<ChallengeStatus>? ChallengeUpdated;

        public async Task RunAsync()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var stream = _sim.CreateAccountStream(_accountId());
            stream.Snapshot += s =>
            {
                foreach (var o in s.OpenOrders) OrderUpdate?.Invoke(SimMapping.ToCE(o));
                if (s.Account != null) AccountBalanceUpdate?.Invoke(SimMapping.ToCE(s.Account));
                if (s.Challenge != null) ChallengeUpdated?.Invoke(s.Challenge);
            };
            stream.OrderUpdated += o => OrderUpdate?.Invoke(SimMapping.ToCE(o));
            stream.Filled += f => TradeUpdate?.Invoke(SimMapping.ToCE(f));
            stream.AccountUpdated += a => AccountBalanceUpdate?.Invoke(SimMapping.ToCE(a));
            stream.ChallengeUpdated += c => ChallengeUpdated?.Invoke(c);
            stream.Error += ex => Log.Warning(ex, "Doyen sim account stream error");
            _ = Task.Run(() => stream.RunAsync(_cts.Token));
            await ConnectAsync();
        }

        public override Task DisconnectAsync()
        {
            _cts?.Cancel();
            _cts = null;
            return base.DisconnectAsync();
        }

        public Task<string> GetAuthenticationKeyAsync() => Task.FromResult(string.Empty);
    }
}
