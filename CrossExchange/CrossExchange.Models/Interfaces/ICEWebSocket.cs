using CrossExchange.Models.Enums;
using CrossExchange.Websockets;

namespace CrossExchange.Models.Interfaces
{
    public class WebsocketRequestResult
    {
        public bool Success { get; set; }
        public Exception? Exception { get; set; } = null!;
    }

    public interface ICEWebSocket
    {
        public event Action<ICEWebSocket>? OnConnected;
        public event Action<ICEWebSocket>? OnDisconnected;
        public event Action<ICEWebSocket, string> OnMessageReceived;
        CEExchangeType Exchange { get; }
        string? Name { get; }
        CEWebSocketState State { get; }
        int RequestTimeoutMs { get; set; }
        Task ConnectAsync();
        Task StartAsync();
        Task<WebsocketRequestResult> SendRequestAsync(
            string json,
            CancellationTokenSource? cancellationToken = null
        );
        Task DisconnectAsync();
        Dictionary<string, string> ExchangeSymbolMapping { get; }
        string GetSymbolFromGlobal(string symbol);
    }

    public interface ICEPublicWebSocket : ICEWebSocket
    {
        bool ProcessDataEvents { get; set; }
        Action<CECandlestick>? CandlestickUpdate { get; set; }
        Action<CEBook>? OrderBookUpdate { get; set; }
        Action<CETrade>? TradeUpdate { get; set; }
        Dictionary<string, CEBook> Books { get; set; }

        int Depth { get; set; }
        bool IsSnapshotOnly { get; set; }

        Task<WebsocketRequestResult> SubscribeHeartbeatsAsync();
        Task<WebsocketRequestResult> SubscribeCandlesticksAsync(string pair, int periodSeconds);
        Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair);
        Task<WebsocketRequestResult> SubscribeTradesAsync(string pair);
        Task<WebsocketRequestResult> SubscribeLevel2Async(string pair);
        Task<WebsocketRequestResult> UnsubscribeCandlesticksAsync(string pair, int periodSeconds);
        Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair);
        Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair);
        Task<WebsocketRequestResult> UnsubscribeLevel2Async(string pair);
    }

    public interface ICEAuthenticatedWebSocket : ICEWebSocket
    {
        Action<CEOrder>? OrderUpdate { get; set; }
        Action<CETrade>? TradeUpdate { get; set; }
        Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

        Task RunAsync();
        Task<string> GetAuthenticationKeyAsync();
    }
}
