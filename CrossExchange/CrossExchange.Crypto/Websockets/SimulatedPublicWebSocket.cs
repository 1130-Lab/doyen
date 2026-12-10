using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;

namespace CrossExchange.Crypto.Websockets
{
    public class SimulatedPublicWebSocket : ICEPublicWebSocket
    {
        public bool ProcessDataEvents { get; set; } = true;
        public Action<CECandlestick>? CandlestickUpdate { get; set; }
        public Action<CEBook>? OrderBookUpdate { get; set; }
        public Action<CETrade>? TradeUpdate { get; set; }
        public Dictionary<string, CEBook> Books { get; set; } = new Dictionary<string, CEBook>();
        public int Depth { get; set; }
        public bool IsSnapshotOnly { get; set; }

        public CEExchangeType Exchange => CEExchangeType.Simulated;
        public string? Name => "Simulated";
        public CEWebSocketState State { get; set; }
        public int RequestTimeoutMs { get; set; }

        private readonly Dictionary<string, string> _exchangeSymbolMapping =
            new Dictionary<string, string>();
        public Dictionary<string, string> ExchangeSymbolMapping => _exchangeSymbolMapping;

        public event Action<ICEWebSocket>? OnConnected;
        public event Action<ICEWebSocket>? OnDisconnected;
        public event Action<ICEWebSocket, string> OnMessageReceived;

        public Task ConnectAsync()
        {
            if (State != CEWebSocketState.None && State != CEWebSocketState.Disconnected)
                throw new InvalidOperationException("WebSocket is not in a disconnected state.");
            State = CEWebSocketState.Connected;
            OnConnected?.Invoke(this);
            return Task.CompletedTask;
        }

        public Task DisconnectAsync()
        {
            if (State != CEWebSocketState.Connected)
                throw new InvalidOperationException("WebSocket is not in a connected state.");
            State = CEWebSocketState.Disconnected;
            OnDisconnected?.Invoke(this);
            return Task.CompletedTask;
        }

        public Task StartAsync() => Task.CompletedTask;

        public string GetSymbolFromGlobal(string symbol) => symbol;

        public Task<WebsocketRequestResult> SendRequestAsync(
            string json,
            CancellationTokenSource? cancellationToken = null
        ) => throw new NotImplementedException();

        // Subscribe/unsubscribe are no-ops for simulation — always succeed immediately
        public Task<WebsocketRequestResult> SubscribeHeartbeatsAsync() =>
            Task.FromResult(new WebsocketRequestResult { Success = true });

        public Task<WebsocketRequestResult> SubscribeCandlesticksAsync(
            string pair,
            int periodSeconds
        ) => Task.FromResult(new WebsocketRequestResult { Success = true });

        public Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair) =>
            Task.FromResult(new WebsocketRequestResult { Success = true });

        public Task<WebsocketRequestResult> SubscribeTradesAsync(string pair) =>
            Task.FromResult(new WebsocketRequestResult { Success = true });

        public Task<WebsocketRequestResult> SubscribeLevel2Async(string pair) =>
            Task.FromResult(new WebsocketRequestResult { Success = true });

        public Task<WebsocketRequestResult> UnsubscribeCandlesticksAsync(
            string pair,
            int periodSeconds
        ) => Task.FromResult(new WebsocketRequestResult { Success = true });

        public Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair) =>
            Task.FromResult(new WebsocketRequestResult { Success = true });

        public Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair) =>
            Task.FromResult(new WebsocketRequestResult { Success = true });

        public Task<WebsocketRequestResult> UnsubscribeLevel2Async(string pair) =>
            Task.FromResult(new WebsocketRequestResult { Success = true });

        public void PublishOrderBook(CEBook book)
        {
            Books[book.Symbol!] = book;
            if (ProcessDataEvents)
                OrderBookUpdate?.Invoke(book);
        }

        public void PublishTrade(CETrade trade)
        {
            if (ProcessDataEvents)
                TradeUpdate?.Invoke(trade);
        }

        public void PublishCandlestick(CECandlestick candlestick)
        {
            if (ProcessDataEvents)
                CandlestickUpdate?.Invoke(candlestick);
        }
    }
}
