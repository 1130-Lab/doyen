using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;

namespace CrossExchange.Crypto.Websockets
{
    public class SimulatedAuthenticatedWebSocket : ICEAuthenticatedWebSocket
    {
        public Action<CEOrder>? OrderUpdate { get; set; }
        public Action<CETrade>? TradeUpdate { get; set; }
        public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

        public CEExchangeType Exchange => CEExchangeType.Simulated;

        public string? Name => "Simulated";

        public CEWebSocketState State { get; set; }

        public int RequestTimeoutMs { get; set; }

        private Dictionary<string, string> _exchangeSymbolMapping =
            new Dictionary<string, string>();
        public Dictionary<string, string> ExchangeSymbolMapping
        {
            get { return _exchangeSymbolMapping; }
        }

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
                throw new InvalidOperationException(
                    "WebSocket is not in a connected or started state."
                );
            State = CEWebSocketState.Disconnected;
            OnDisconnected?.Invoke(this);
            return Task.CompletedTask;
        }

        public Task<string> GetAuthenticationKeyAsync()
        {
            return Task.FromResult("simulated_auth_key");
        }

        public string GetSymbolFromGlobal(string symbol)
        {
            return symbol;
        }

        public async Task RunAsync()
        {
            await StartAsync();
        }

        public void PublishOrder(CEOrder order)
        {
            OrderUpdate?.Invoke(order);
        }

        public void PublishTrade(CETrade trade)
        {
            TradeUpdate?.Invoke(trade);
        }

        public void PublishAccountBalance(CEAccountBalance balance)
        {
            AccountBalanceUpdate?.Invoke(balance);
        }

        public Task<WebsocketRequestResult> SendRequestAsync(
            string json,
            CancellationTokenSource? cancellationToken = null
        )
        {
            throw new NotImplementedException();
        }

        public Task StartAsync()
        {
            return Task.CompletedTask;
        }
    }
}
