/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Diagnostics;
using System.Timers;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp.Models;
using Drasil.VenueSharp.Utilities;
using Serilog;

namespace Drasil.VenueSharp
{
    public enum SubscriptionState
    {
        None,
        Subscribing,
        Subscribed,
        Unsubscribing,
        Unsubscribed,
    }

    public abstract class DrasilExchange : IAsyncDisposable
    {
        public static readonly ILogger _logger = Log.ForContext<DrasilExchange>();

        public event OnHeartbeat? HeartbeatEvent;
        public delegate void OnHeartbeat();

        public event OnUserOrderUpdated? UserOrderUpdatedEvent;
        public delegate void OnUserOrderUpdated(ulong orderId, byte[] order);

        public event OnAccountBalancesUpdated? AccountBalancesUpdatedEvent;
        public delegate void OnAccountBalancesUpdated(byte[] balance);

        public event OnCandlestickUpdate? CandlestickUpdateEvent;
        public delegate void OnCandlestickUpdate(uint instrumentId, byte[] candle);

        public event OnTradeUpdate? TradeUpdateEvent;
        public delegate void OnTradeUpdate(uint instrumentId, byte[] trade);

        public event OnOrderBookUpdate? OrderBookUpdateEvent;
        public delegate void OnOrderBookUpdate(uint instrumentId, byte[] book);

        public event OnSubscribeOrderBook? SubscribeOrderBookEvent;
        public delegate void OnSubscribeOrderBook(string symbol);

        public event OnSubscribeTrades? SubscribeTradesEvent;
        public delegate void OnSubscribeTrades(string symbol);

        public event OnSubscribeCandlesticks? SubscribeCandlesticksEvent;
        public delegate void OnSubscribeCandlesticks(
            string subscriptionKey,
            string symbol,
            int periodSeconds
        );

        protected ICrossExchangeClient? _client;
        protected ICEPublicWebSocket? _publicWebSocket;
        protected ICEAuthenticatedWebSocket? _authenticatedWebSocket;
        protected SemaphoreSlim _messageLock = new SemaphoreSlim(1, 1);
        protected Dictionary<string, SubscriptionState> _candlestickSubscriptions = new();
        protected Dictionary<string, SubscriptionState> _orderBookSubscriptions = new();
        protected Dictionary<string, SubscriptionState> _tradesSubscriptions = new();

        // Data staleness detection
        protected DateTime _lastPublicDataReceivedTime = DateTime.UtcNow;
        protected System.Timers.Timer? _healthCheckTimer;
        protected SemaphoreSlim _healthCheckLock = new(1, 1);
        protected bool _isReconnecting = false;

        /// <summary>
        /// Timeout in seconds for detecting stale data connections. Default is 60 seconds.
        /// If no data is received within this timeframe and subscriptions exist, a full reconnection is triggered.
        /// </summary>
        public int DataStaleTimeoutSeconds { get; set; } = 60;

        /// <summary>
        /// Interval in seconds for checking if data has become stale. Default is 10 seconds.
        /// </summary>
        public int HealthCheckIntervalSeconds { get; set; } = 10;

        public DateTime LastPublicDataReceivedTime => _lastPublicDataReceivedTime;
        public ICrossExchangeClient? Client => _client;
        public ICEPublicWebSocket? PublicWebSocket => _publicWebSocket;
        public ICEAuthenticatedWebSocket? AuthenticatedWebSocket => _authenticatedWebSocket;
        public bool HasCredentials =>
            !string.IsNullOrWhiteSpace(Configuration.PrivateAPIKey)
            || !string.IsNullOrWhiteSpace(Configuration.PublicAPIKey);
        public Dictionary<string, OrderMsg> Orders { get; private set; } = new();
        public Dictionary<ulong, string> DrasilOrderIdToExchangeOrderIdMap { get; private set; } =
            new();
        public Dictionary<string, DrasilBalance> Balances { get; private set; } = new();
        public DrasilAccount Configuration { get; protected set; }
        public Dictionary<string, CEQuote> SymbolQuotesTable { get; private set; } = new();
        public CEWebSocketState PublicWebsocketState =>
            _publicWebSocket?.State ?? CEWebSocketState.Disconnected;
        public CEWebSocketState AuthenticatedWebsocketState =>
            _authenticatedWebSocket?.State ?? CEWebSocketState.Disconnected;
        protected byte _exchangeId;
        protected ulong _orderSeqId;
        protected long _latencyMeasurements = 0;
        protected long _averageLatencyTicks = 0;

        protected DrasilExchange(DrasilAccount configuration)
        {
            Configuration = configuration;
        }

        public async Task<bool> InitializeNew(DrasilAccount newConfiguration)
        {
            try
            {
                Configuration = newConfiguration;
                await Stop();
                _client = SetupClient(Configuration);
                await InitializeClient();
                if (!await InitializePublicClient())
                {
                    return false;
                }
                if (HasCredentials)
                {
                    return await InitializePrivateClient();
                }
                return true;
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    "{class}::{function} exception: {exception}",
                    GetType().Name,
                    "InitializeNew",
                    ex
                );
                return false;
            }
        }

        protected abstract Task InitializeClient();

        public async Task Stop()
        {
            StopHealthCheckTimer();
            Balances.Clear();
            Orders.Clear();
            if (_authenticatedWebSocket != null)
            {
                await StopPrivateClient();
            }
            if (_publicWebSocket != null)
            {
                await StopPublicClient();
            }
        }

        protected async Task PollLatency(CancellationTokenSource cts)
        {
            while (!cts.IsCancellationRequested)
            {
                await Task.Delay(1000);
                if (_latencyMeasurements >= 30)
                {
                    _logger.Information(
                        "Average message processing latency: {AverageLatency} ms over {Measurements} measurements",
                        TimeSpan
                            .FromTicks(_averageLatencyTicks / _latencyMeasurements)
                            .TotalMilliseconds,
                        _latencyMeasurements
                    );
                    Interlocked.Exchange(ref _averageLatencyTicks, 0);
                    Interlocked.Exchange(ref _latencyMeasurements, 0);
                }
            }
        }

        protected void StartHealthCheckTimer()
        {
            if (_healthCheckTimer != null)
            {
                return;
            }
            _healthCheckTimer = new System.Timers.Timer(HealthCheckIntervalSeconds * 1000);
            _healthCheckTimer.AutoReset = false;
            _healthCheckTimer.Elapsed += HealthCheckTimer_Elapsed;
            _healthCheckTimer.Start();
            Log.Information(
                "Started health check timer for {Exchange} with interval {IntervalSeconds}s and timeout {TimeoutSeconds}s",
                Configuration.Exchange,
                HealthCheckIntervalSeconds,
                DataStaleTimeoutSeconds
            );
        }

        protected void StopHealthCheckTimer()
        {
            if (_healthCheckTimer != null)
            {
                _healthCheckTimer.Stop();
                _healthCheckTimer.Dispose();
                _healthCheckTimer = null;
                Log.Information(
                    "Stopped health check timer for {Exchange}",
                    Configuration.Exchange
                );
            }
        }

        protected async void HealthCheckTimer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            try
            {
                await _healthCheckLock.WaitAsync();
                if (_isReconnecting)
                {
                    return;
                }
                bool publicWebSocketStale = IsPublicWebSocketStale();
                if (publicWebSocketStale)
                {
                    Log.Warning(
                        "Public WebSocket data stale for {Exchange}. Last data received {TimeSinceLastData}s ago. Cancelling all orders and performing full reconnect.",
                        Configuration.Exchange,
                        (DateTime.UtcNow - _lastPublicDataReceivedTime).TotalSeconds
                    );
                    await CancelAllOrders();
                    _isReconnecting = true;
                    await CompleteReconnect();
                    _isReconnecting = false;
                }
                HeartbeatEvent?.Invoke();
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    ex,
                    "Error during health check for {Exchange}",
                    Configuration.Exchange
                );
            }
            finally
            {
                _healthCheckLock.Release();
                if (_healthCheckTimer != null && !_healthCheckTimer.Enabled)
                {
                    _healthCheckTimer.Start();
                }
            }
        }

        protected bool IsPublicWebSocketStale()
        {
            bool hasActiveSubscriptions =
                _candlestickSubscriptions.Values.Any(s => s == SubscriptionState.Subscribed)
                || _orderBookSubscriptions.Values.Any(s => s == SubscriptionState.Subscribed)
                || _tradesSubscriptions.Values.Any(s => s == SubscriptionState.Subscribed);
            if (!hasActiveSubscriptions)
            {
                return false;
            }
            double secondsSinceLastData = (
                DateTime.UtcNow - _lastPublicDataReceivedTime
            ).TotalSeconds;
            return secondsSinceLastData > DataStaleTimeoutSeconds
                && _publicWebSocket?.State == CEWebSocketState.Connected;
        }

        protected void UpdatePublicDataReceivedTime()
        {
            _lastPublicDataReceivedTime = DateTime.UtcNow;
        }

        protected async Task CompleteReconnect()
        {
            try
            {
                Log.Information(
                    "Starting complete reconnection for {Exchange}",
                    Configuration.Exchange
                );
                // Store active subscriptions before disconnecting
                var candleSubscriptions = _candlestickSubscriptions.Keys.ToList();
                var orderBookSubscriptions = _orderBookSubscriptions.Keys.ToList();
                var tradesSubscriptions = _tradesSubscriptions.Keys.ToList();
                // Disconnect and dispose current connections
                await Stop();
                // Reinitialize client
                _client = SetupClient(Configuration);
                await InitializeClient();
                // Reconnect public client
                if (!await InitializePublicClient())
                {
                    Log.Error(
                        "Failed to reinitialize public client for {Exchange} during complete reconnect",
                        Configuration.Exchange
                    );
                    return;
                }
                // Resubscribe to previous subscriptions
                foreach (var subscription in candleSubscriptions)
                {
                    string[] parts = subscription.Split('.');
                    if (parts.Length == 2 && int.TryParse(parts[1], out int periodSeconds))
                    {
                        try
                        {
                            await SubscribeCandlesAsync(parts[0], periodSeconds);
                        }
                        catch (Exception ex)
                        {
                            Log.Logger.Error(
                                ex,
                                "Error resubscribing to candles {Subscription} for {Exchange}",
                                subscription,
                                Configuration.Exchange
                            );
                        }
                    }
                }
                foreach (var subscription in orderBookSubscriptions)
                {
                    try
                    {
                        await SubscribeOrderBookAsync(subscription);
                    }
                    catch (Exception ex)
                    {
                        Log.Logger.Error(
                            ex,
                            "Error resubscribing to order book {Subscription} for {Exchange}",
                            subscription,
                            Configuration.Exchange
                        );
                    }
                }
                foreach (var subscription in tradesSubscriptions)
                {
                    try
                    {
                        await SubscribeTradesAsync(subscription);
                    }
                    catch (Exception ex)
                    {
                        Log.Logger.Error(
                            ex,
                            "Error resubscribing to trades {Subscription} for {Exchange}",
                            subscription,
                            Configuration.Exchange
                        );
                    }
                }
                // Reconnect private client if credentials exist
                if (HasCredentials)
                {
                    if (!await InitializePrivateClient())
                    {
                        Log.Error(
                            "Failed to reinitialize private client for {Exchange} during complete reconnect",
                            Configuration.Exchange
                        );
                    }
                }
                Log.Information("Completed reconnection for {Exchange}", Configuration.Exchange);
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    ex,
                    "Error during complete reconnection for {Exchange}",
                    Configuration.Exchange
                );
            }
        }

        protected async Task ReconnectPrivateClient()
        {
            try
            {
                if (!HasCredentials)
                {
                    return;
                }
                Log.Information(
                    "Starting private client reconnection for {Exchange}",
                    Configuration.Exchange
                );
                if (_authenticatedWebSocket != null)
                {
                    await StopPrivateClient();
                }
                if (!await InitializePrivateClient())
                {
                    Log.Error(
                        "Failed to reinitialize private client for {Exchange} during stale data reconnection",
                        Configuration.Exchange
                    );
                }
                Log.Information(
                    "Completed private client reconnection for {Exchange}",
                    Configuration.Exchange
                );
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    ex,
                    "Error during private client reconnection for {Exchange}",
                    Configuration.Exchange
                );
            }
        }

        protected async Task StopPrivateClient()
        {
            _authenticatedWebSocket!.OnDisconnected -= _authenticatedWebSocket_OnDisconnected;
            _authenticatedWebSocket.OrderUpdate -= _authenticatedWebSocket_OnOrderUpdate;
            _authenticatedWebSocket.AccountBalanceUpdate -=
                _authenticatedWebSocket_AccountBalanceUpdate;
            _authenticatedWebSocket.TradeUpdate -= _authenticatedWebSocket_TradeUpdate;
            if (_authenticatedWebSocket.State == CEWebSocketState.Connected)
            {
                await _authenticatedWebSocket.DisconnectAsync();
            }
        }

        protected async Task StopPublicClient(bool clearSubscriptions = true)
        {
            if (clearSubscriptions)
            {
                _orderBookSubscriptions.Clear();
                _tradesSubscriptions.Clear();
                _candlestickSubscriptions.Clear();
            }
            _publicWebSocket!.OnMessageReceived -= ProcessMarketDataMesage;
            _publicWebSocket!.OnDisconnected -= _publicWebSocket_OnDisconnected;
            if (_publicWebSocket.State == CEWebSocketState.Connected)
            {
                await _publicWebSocket.DisconnectAsync();
            }
        }

        protected abstract void ProcessMarketDataMesage(ICEWebSocket socket, string message);

        protected async void _publicWebSocket_OnDisconnected(ICEWebSocket obj)
        {
            if (Globals.AppCts.IsCancellationRequested)
                return;
            Trace.WriteLine(
                $"[DoyenExchange] Public WebSocket disconnected for account {Configuration.Exchange}"
            );
            await ReconnectWebSocket();
        }

        protected async Task ReconnectWebSocket()
        {
            try
            {
                await StopPublicClient(false);
            }
            catch (InvalidOperationException ex)
            {
                Log.Logger.Error(
                    ex,
                    $"[DoyenExchange] Invalid operation error stopping public WebSocket during reconnect for account {Configuration.Exchange}: {ex.Message}"
                );
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    ex,
                    $"[DoyenExchange] Error stopping public WebSocket during reconnect for account {Configuration.Exchange}: {ex.Message}"
                );
            }
            await InitializePublicClient();
            foreach (var subscription in _candlestickSubscriptions.Keys.ToList())
            {
                string[] parts = subscription.Split('.');
                if (parts.Length == 2 && int.TryParse(parts[1], out int periodSeconds))
                {
                    await SubscribeCandlesAsync(parts[0], periodSeconds);
                }
            }
            foreach (var subscription in _orderBookSubscriptions.Keys.ToList())
            {
                await SubscribeOrderBookAsync(subscription);
            }
            foreach (var subscription in _tradesSubscriptions.Keys.ToList())
            {
                await SubscribeTradesAsync(subscription);
            }
        }

        protected abstract Task<bool> InitializePublicClient();

        protected async void _authenticatedWebSocket_OnDisconnected(ICEWebSocket obj)
        {
            if (Globals.AppCts.IsCancellationRequested)
                return;
            Trace.WriteLine(
                $"[DoyenExchange] Authenticated WebSocket disconnected for account {Configuration.Exchange}"
            );
            if (HasCredentials)
            {
                await InitializePrivateClient();
            }
        }

        protected async Task<bool> InitializePrivateClient()
        {
            if (_client == null)
                throw new Exception("Client not initialized");
            if (
                _authenticatedWebSocket != null
                && _authenticatedWebSocket.State == CEWebSocketState.Connected
            )
            {
                await _authenticatedWebSocket.DisconnectAsync();
            }
            if (HasCredentials)
            {
                try
                {
                    _authenticatedWebSocket = _client.GetAuthenticatedWebsocket();
                    _authenticatedWebSocket.OnDisconnected +=
                        _authenticatedWebSocket_OnDisconnected;
                    _authenticatedWebSocket.OrderUpdate += _authenticatedWebSocket_OnOrderUpdate;
                    _authenticatedWebSocket.AccountBalanceUpdate +=
                        _authenticatedWebSocket_AccountBalanceUpdate;
                    _authenticatedWebSocket.TradeUpdate += _authenticatedWebSocket_TradeUpdate;
                    if (
                        _client.Exchange != CEExchangeType.Cross
                        && _client.Exchange != CEExchangeType.IBKR
                    )
                    {
                        await GetBalances();
                        await GetOrders();
                        await GetHistoricalOrdersAndTrades();
                    }
                    await _authenticatedWebSocket.RunAsync();
                    return true;
                }
                catch (Exception ex)
                {
                    Log.Logger.Error(
                        ex,
                        $"[DoyenExchange] Error initializing authenticated WebSocket for account {Configuration.Exchange}: {ex.Message}"
                    );
                }
            }
            return false;
        }

        public async Task<CEQuote> GetSymbolQuote(string symbol)
        {
            var quote = await _client!.GetQuote(symbol);
            string globalSymbol = await SymbolMapperUtilities.GetGlobalSymbol(_client, symbol);
            string validatedSymbol = SymbolMapperUtilities.GetValidatedSymbol(globalSymbol);
            if (SymbolQuotesTable.TryGetValue(validatedSymbol, out CEQuote? existingQuote))
            {
                existingQuote.Bid = quote.Bid;
                existingQuote.Ask = quote.Ask;
                existingQuote.Last = quote.Last;
            }
            else
            {
                existingQuote = quote;
                SymbolQuotesTable.Add(validatedSymbol, existingQuote);
            }
            return existingQuote;
        }

        public async Task SubscribeCandlesAsync(string symbol, int periodSeconds)
        {
            Log.Information(
                "Subscribing to candlesticks for {Symbol} with period {PeriodSeconds}s on {Exchange}",
                symbol,
                periodSeconds,
                Configuration.Exchange
            );
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                {
                    Log.Error(
                        "Public WebSocket not initialized when subscribing to candles for {Symbol}",
                        symbol
                    );
                    throw new Exception("Public WebSocket not initialized");
                }
                if (_client == null)
                {
                    Log.Error(
                        "Client not initialized when subscribing to candles for {Symbol}",
                        symbol
                    );
                    throw new Exception("Client not initialized");
                }
                string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                    _client,
                    symbol
                );
                string key = GetCandleSubscriptionKey(symbol, periodSeconds);
                if (
                    !_candlestickSubscriptions.TryGetValue(key, out SubscriptionState state)
                    && state != SubscriptionState.Subscribing
                )
                {
                    try
                    {
                        Log.Debug(
                            "Subscribing to candlesticks: {ExchangeSymbol} ({Key}) on {Exchange}",
                            exchangeSymbol,
                            key,
                            Configuration.Exchange
                        );
                        _candlestickSubscriptions.Add(key, SubscriptionState.Subscribing);
                        if (!HasActiveSubscriptions() || _healthCheckTimer == null)
                        {
                            StartHealthCheckTimer();
                        }
                        SubscribeCandlesticksEvent?.Invoke(key, symbol, periodSeconds);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(
                            ex,
                            "Error subscribing to candlesticks for {ExchangeSymbol} ({Key}) on {Exchange}",
                            exchangeSymbol,
                            key,
                            Configuration.Exchange
                        );
                        _candlestickSubscriptions[key] = SubscriptionState.None;
                        throw;
                    }
                }
                else
                {
                    Log.Debug(
                        "Already subscribed or subscribing to candlesticks: {ExchangeSymbol} ({Key}) on {Exchange}",
                        exchangeSymbol,
                        key,
                        Configuration.Exchange
                    );
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        protected string GetCandleSubscriptionKey(string symbol, int periodSeconds)
        {
            return $"{symbol}.{periodSeconds}";
        }

        public async Task SubscribeOrderBookAsync(string symbol)
        {
            Log.Information(
                "Subscribing to order book for {Symbol} on {Exchange}",
                symbol,
                Configuration.Exchange
            );
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                {
                    Log.Error(
                        "Public WebSocket not initialized when subscribing to order book for {Symbol}",
                        symbol
                    );
                    throw new Exception("Public WebSocket not initialized");
                }
                if (_client == null)
                {
                    Log.Error(
                        "Client not initialized when subscribing to order book for {Symbol}",
                        symbol
                    );
                    throw new Exception("Client not initialized");
                }

                if (!_orderBookSubscriptions.TryGetValue(symbol, out SubscriptionState state))
                {
                    Log.Debug(
                        "Subscribing to order book: {Symbol} on {Exchange}",
                        symbol,
                        Configuration.Exchange
                    );
                    _orderBookSubscriptions[symbol] = SubscriptionState.Subscribing;
                    if (!HasActiveSubscriptions() || _healthCheckTimer == null)
                    {
                        StartHealthCheckTimer();
                    }
                    SubscribeOrderBookEvent?.Invoke(symbol);
                }
                else
                {
                    Log.Debug(
                        "Already subscribed or subscribing to order book: {Symbol} on {Exchange}",
                        symbol,
                        Configuration.Exchange
                    );
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        public async Task SubscribeTradesAsync(string symbol)
        {
            Log.Information(
                "Subscribing to trades for {Symbol} on {Exchange}",
                symbol,
                Configuration.Exchange
            );
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                {
                    Log.Error(
                        "Public WebSocket not initialized when subscribing to trades for {Symbol}",
                        symbol
                    );
                    throw new Exception("Public WebSocket not initialized");
                }
                if (_client == null)
                {
                    Log.Error(
                        "Client not initialized when subscribing to trades for {Symbol}",
                        symbol
                    );
                    throw new Exception("Client not initialized");
                }
                string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                    _client,
                    symbol
                );
                if (
                    !_tradesSubscriptions.TryGetValue(symbol, out SubscriptionState state)
                    && state != SubscriptionState.Subscribing
                )
                {
                    Log.Debug(
                        "Subscribing to trades: {ExchangeSymbol} ({Symbol}) on {Exchange}",
                        exchangeSymbol,
                        symbol,
                        Configuration.Exchange
                    );
                    _tradesSubscriptions.Add(symbol, SubscriptionState.Subscribing);
                    if (!HasActiveSubscriptions() || _healthCheckTimer == null)
                    {
                        StartHealthCheckTimer();
                    }
                    SubscribeTradesEvent?.Invoke(symbol);
                }
                else
                {
                    Log.Debug(
                        "Already subscribed or subscribing to trades: {ExchangeSymbol} ({Symbol}) on {Exchange}",
                        exchangeSymbol,
                        symbol,
                        Configuration.Exchange
                    );
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        /// <summary>
        /// Unsubscribe from all candlestick subscriptions for a given symbol
        /// </summary>
        /// <param name="symbol"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task UnsubscribeCandlesAsync(string symbol)
        {
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                    throw new InvalidOperationException("Public WebSocket not initialized");
                if (_client == null)
                    throw new InvalidOperationException("Client not initialized");
                string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                    _client,
                    symbol
                );
                var keysToRemove = new List<string>();
                foreach (var key in _candlestickSubscriptions.Keys)
                {
                    if (key.StartsWith($"{symbol}."))
                    {
                        keysToRemove.Add(key);
                    }
                }

                Log.Information(
                    "Unsubscribing from {Count} candlestick period(s) for {Symbol}",
                    keysToRemove.Count,
                    symbol
                );

                foreach (var key in keysToRemove)
                {
                    string[] parts = key.Split('.');
                    if (parts.Length == 2 && int.TryParse(parts[1], out int periodSeconds))
                    {
                        await _publicWebSocket.UnsubscribeCandlesticksAsync(
                            exchangeSymbol,
                            periodSeconds
                        );
                        _candlestickSubscriptions.Remove(key);
                        Log.Debug("Unsubscribed from candlestick: {Key}", key);
                    }
                }
                // Stop health check timer if no subscriptions remain
                if (!HasActiveSubscriptions())
                {
                    StopHealthCheckTimer();
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        /// <summary>
        /// Unsubscribes from the given candlestick time period.
        /// </summary>
        /// <param name="symbol"></param>
        /// <param name="periodSeconds"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task UnsubscribeCandlesAsync(string symbol, int periodSeconds)
        {
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                    throw new InvalidOperationException("Public WebSocket not initialized");
                if (_client == null)
                    throw new InvalidOperationException("Client not initialized");
                string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                    _client,
                    symbol
                );
                string key = GetCandleSubscriptionKey(symbol, periodSeconds);
                if (
                    _candlestickSubscriptions.TryGetValue(key, out SubscriptionState state)
                    && state == SubscriptionState.Subscribed
                )
                {
                    await _publicWebSocket.UnsubscribeCandlesticksAsync(
                        exchangeSymbol,
                        periodSeconds
                    );
                    _candlestickSubscriptions.Remove(key);
                    Log.Information(
                        "Unsubscribed from candlesticks: {ExchangeSymbol} ({Key}) on {Exchange}",
                        exchangeSymbol,
                        key,
                        Configuration.Exchange
                    );
                }
                // Stop health check timer if no subscriptions remain
                if (!HasActiveSubscriptions())
                {
                    StopHealthCheckTimer();
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        public async Task UnsubscribeOrderBookAsync(string symbol)
        {
            Log.Information(
                "Unsubscribing from order book for {Symbol} on {Exchange}",
                symbol,
                Configuration.Exchange
            );
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                    throw new InvalidOperationException("Public WebSocket not initialized");
                if (_client == null)
                    throw new InvalidOperationException("Client not initialized");
                string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                    _client,
                    symbol
                );
                if (
                    _orderBookSubscriptions.TryGetValue(symbol, out SubscriptionState state)
                    && state == SubscriptionState.Subscribed
                )
                {
                    switch (_client.Exchange)
                    {
                        case CEExchangeType.Gemini:
                            // Gemini uses level2 for both order book and trades
                            // Only unsubscribe if trades are NOT subscribed
                            if (
                                !_tradesSubscriptions.TryGetValue(
                                    symbol,
                                    out SubscriptionState tradeState
                                )
                                || tradeState != SubscriptionState.Subscribed
                            )
                            {
                                await _publicWebSocket.UnsubscribeLevel2Async(exchangeSymbol);
                                Log.Information(
                                    "Gemini: Unsubscribed from level2 for {ExchangeSymbol} ({Symbol})",
                                    exchangeSymbol,
                                    symbol
                                );
                            }
                            else
                            {
                                Log.Debug(
                                    "Gemini: Keeping level2 subscription active for trades on {Symbol}",
                                    symbol
                                );
                            }
                            break;
                        default:
                            await _publicWebSocket.UnsubscribeOrderBookAsync(exchangeSymbol);
                            Log.Information(
                                "Unsubscribed from order book: {ExchangeSymbol} ({Symbol})",
                                exchangeSymbol,
                                symbol
                            );
                            break;
                    }
                    _orderBookSubscriptions.Remove(symbol);
                }
                else
                {
                    Log.Debug(
                        "Order book subscription not active for {Symbol}, skipping unsubscribe",
                        symbol
                    );
                }
                // Stop health check timer if no subscriptions remain
                if (!HasActiveSubscriptions())
                {
                    StopHealthCheckTimer();
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        public async Task UnsubscribeTradesAsync(string symbol)
        {
            Log.Information(
                "Unsubscribing from trades for {Symbol} on {Exchange}",
                symbol,
                Configuration.Exchange
            );
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                    throw new InvalidOperationException("Public WebSocket not initialized");
                if (_client == null)
                    throw new InvalidOperationException("Client not initialized");
                string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                    _client,
                    symbol
                );
                if (
                    _tradesSubscriptions.TryGetValue(symbol, out SubscriptionState state)
                    && state == SubscriptionState.Subscribed
                )
                {
                    switch (_client.Exchange)
                    {
                        case CEExchangeType.Gemini:
                            // Gemini uses level2 for both order book and trades
                            // Only unsubscribe if order book is NOT subscribed
                            if (
                                !_orderBookSubscriptions.TryGetValue(
                                    symbol,
                                    out SubscriptionState obState
                                )
                                || obState != SubscriptionState.Subscribed
                            )
                            {
                                await _publicWebSocket.UnsubscribeLevel2Async(exchangeSymbol);
                                Log.Information(
                                    "Gemini: Unsubscribed from level2 for {ExchangeSymbol} ({Symbol})",
                                    exchangeSymbol,
                                    symbol
                                );
                            }
                            else
                            {
                                Log.Debug(
                                    "Gemini: Keeping level2 subscription active for order book on {Symbol}",
                                    symbol
                                );
                            }
                            break;
                        default:
                            await _publicWebSocket.UnsubscribeTradesAsync(exchangeSymbol);
                            Log.Information(
                                "Unsubscribed from trades: {ExchangeSymbol} ({Symbol})",
                                exchangeSymbol,
                                symbol
                            );
                            break;
                    }
                    _tradesSubscriptions.Remove(symbol);
                }
                else
                {
                    Log.Debug(
                        "Trades subscription not active for {Symbol}, skipping unsubscribe",
                        symbol
                    );
                }
                // Stop health check timer if no subscriptions remain
                if (!HasActiveSubscriptions())
                {
                    StopHealthCheckTimer();
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        public void OrderBookUpdate(uint instrumentId, byte[] bookMsg)
        {
            OrderBookUpdateEvent?.Invoke(instrumentId, bookMsg);
        }

        public void TradeUpdate(uint instrumentId, byte[] tradeMsg)
        {
            TradeUpdateEvent?.Invoke(instrumentId, tradeMsg);
        }

        public void CandlestickUpdate(uint instrumentId, byte[] candleMsg)
        {
            CandlestickUpdateEvent?.Invoke(instrumentId, candleMsg);
        }

        protected void _authenticatedWebSocket_AccountBalanceUpdate(CEAccountBalance accountBalance)
        {
            foreach (var balance in accountBalance.Balances)
            {
                if (Balances.TryGetValue(balance.Key, out var existingBalance))
                {
                    existingBalance.Available = balance.Value.Available;
                    existingBalance.Locked = balance.Value.Locked;
                }
                else
                {
                    existingBalance = new DrasilBalance
                    {
                        InstrumentId = Globals.GetInstrumentId(balance.Key),
                        Available = balance.Value.Available,
                        Locked = balance.Value.Locked,
                        Exchange = (byte)Configuration.Exchange,
                        Symbol = balance.Key,
                    };
                    Balances.Add(balance.Key, existingBalance);
                }
                AccountBalancesUpdatedEvent?.Invoke(
                    existingBalance.GetBalanceUpdateMsg().ToBytes()
                );
            }
        }

        protected async void _authenticatedWebSocket_TradeUpdate(CETrade trade)
        {
            if (trade.OrderId != null && Orders.TryGetValue(trade.OrderId, out OrderMsg msg))
            {
                msg.RemainingQuantity = 0;
                msg.FilledQuantity = (ulong)(trade.Size * Globals.SCALAR);
                msg.SeqId = Interlocked.Increment(ref msg.SeqId);
                msg.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                msg.FilledPrice = (ulong)(trade.Price * Globals.SCALAR);
                msg.Status = OrderStatusType.Filled;

                UserOrderUpdatedEvent?.Invoke(msg.OrderId, msg.ToBytes());
            }
            else
            {
                Log.Logger.Information(
                    "Received trade update for unknown order id: {OrderId}",
                    trade.OrderId
                );
            }
        }

        protected async void _authenticatedWebSocket_OnOrderUpdate(CEOrder order)
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            else if (_client.Configuration == null)
                throw new InvalidDataException("Client configuration cannot be null");
            else if (order.OrderId == null)
                throw new InvalidDataException("Order cannot have a NULL order id");
            if (Orders.TryGetValue(order.OrderId, out OrderMsg doyenOrder))
            {
                ulong sizeFilled = Globals.ScaleValue(order.SizeFilled);
                if (sizeFilled >= doyenOrder.OrderQuantity)
                {
                    doyenOrder.Status = OrderStatusType.Filled;
                }
                else if (sizeFilled > doyenOrder.FilledQuantity)
                {
                    doyenOrder.Status = OrderStatusType.PartiallyFilled;
                }
                else
                {
                    doyenOrder.Status = CEMapperUtilities.OrderStatusMap[order.Status];
                }
            }
            else
            {
                doyenOrder = new OrderMsg()
                {
                    OrderId = _orderSeqId,
                    Side = CEMapperUtilities.OrderSideMap[order.Side],
                    FilledPrice = Globals.ScaleValue(order.FillPrice),
                    FilledQuantity = Globals.ScaleValue(order.SizeFilled),
                    OrderQuantity = Globals.ScaleValue(order.Size),
                    RemainingQuantity = Globals.ScaleValue(order.Size - order.SizeFilled),
                    SeqId = 0,
                    Status = CEMapperUtilities.OrderStatusMap[order.Status],
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                Orders.Add(order.OrderId, doyenOrder);
                DrasilOrderIdToExchangeOrderIdMap.Add(doyenOrder.OrderId, order.OrderId);
            }
            (string baseSymbol, string quoteSymbol) = AssetUtilities.SplitAssetFast(
                order.Symbol ?? throw new InvalidOperationException("Order symbol cannot be null")
            );
            if (
                Balances.TryGetValue(baseSymbol, out DrasilBalance? baseBalance)
                && Balances.TryGetValue(quoteSymbol, out DrasilBalance? quoteBalance)
            )
            {
                decimal baseQuantityChange =
                    order.Side == CEOrderSide.BuyOpen ? order.SizeFilled : -order.SizeFilled;
                decimal quoteQuantityChange =
                    order.Side == CEOrderSide.BuyOpen
                        ? -order.FillPrice * order.SizeFilled
                        : order.FillPrice * order.SizeFilled;
                switch (order.Status)
                {
                    case CEOrderStatus.Open:
                        baseBalance.UpdateWithOrder(order.Size);
                        break;
                    case CEOrderStatus.Cancelled:
                        baseBalance.UpdateWithOrder(-order.Size);
                        break;
                    case CEOrderStatus.PartiallyFilled:
                    case CEOrderStatus.Filled:
                        baseBalance.UpdateWithTrade(order.OrderId, baseQuantityChange);
                        quoteBalance.UpdateWithTrade(order.OrderId, quoteQuantityChange);
                        break;
                }
                AccountBalancesUpdatedEvent?.Invoke(baseBalance.GetBalanceUpdateMsg().ToBytes());
            }
            UserOrderUpdatedEvent?.Invoke(doyenOrder.OrderId, doyenOrder.ToBytes());
        }

        public async Task GetOrders()
        {
            var data = await _client!.GetOpenOrdersAsync();
            foreach (var order in data)
            {
                if (order.OrderId == null)
                {
                    continue;
                }
                if (Orders.TryGetValue(order.OrderId, out OrderMsg doyen))
                {
                    doyen.SeqId = Interlocked.Increment(ref doyen.SeqId);
                    doyen.Status = CEMapperUtilities.OrderStatusMap[order.Status];
                    doyen.OrderQuantity = Globals.ScaleValue(order.Size);
                    doyen.OrderPrice = Globals.ScaleValue(order.Price);
                    doyen.FilledQuantity = Globals.ScaleValue(order.SizeFilled);
                    doyen.FilledPrice = Globals.ScaleValue(order.FillPrice);
                    doyen.Timestamp = new DateTimeOffset(
                        order.TimeStamp.ToLocalTime()
                    ).ToUnixTimeMilliseconds();
                    doyen.RemainingQuantity = Globals.ScaleValue(order.Size - order.SizeFilled);
                    UserOrderUpdatedEvent?.Invoke(doyen.OrderId, doyen.ToBytes());
                }
                else
                {
                    if (order.Symbol == null)
                        throw new InvalidDataException("Order symbol cannot be null");
                    doyen = new OrderMsg()
                    {
                        SeqId = 0,
                        Exchange = CEMapperUtilities.ExchangeMap[_client.Configuration.Name],
                        Status = CEMapperUtilities.OrderStatusMap[order.Status],
                        OrderQuantity = Globals.ScaleValue(order.Size),
                        OrderPrice = Globals.ScaleValue(order.Price),
                        FilledQuantity = Globals.ScaleValue(order.SizeFilled),
                        FilledPrice = Globals.ScaleValue(order.FillPrice),
                        Timestamp = new DateTimeOffset(
                            order.TimeStamp.ToLocalTime()
                        ).ToUnixTimeMilliseconds(),
                        OrderId = Interlocked.Increment(ref _orderSeqId),
                        RemainingQuantity = Globals.ScaleValue(order.Size - order.SizeFilled),
                        Side = CEMapperUtilities.OrderSideMap[order.Side],
                    };
                    Orders.Add(order.OrderId, doyen);
                    DrasilOrderIdToExchangeOrderIdMap.Add(doyen.OrderId, order.OrderId);
                    UserOrderUpdatedEvent?.Invoke(doyen.OrderId, doyen.ToBytes());
                }
            }
        }

        public async Task GetBalances()
        {
            if (_client == null)
                throw new InvalidDataException("Client not initialized");
            var balances = await _client.GetAvailableBalances();
            foreach (var balance in balances)
            {
                if (Balances.TryGetValue(balance.Key, out var existingBalance))
                {
                    existingBalance.Available = balance.Value;
                }
                else
                {
                    existingBalance = new DrasilBalance()
                    {
                        Symbol = balance.Key,
                        Available = balance.Value,
                        Exchange = (byte)Configuration.Exchange,
                        InstrumentId = Globals.GetInstrumentId(balance.Key),
                    };
                    Balances.Add(balance.Key, existingBalance);
                }
                AccountBalancesUpdatedEvent?.Invoke(
                    existingBalance.GetBalanceUpdateMsg().ToBytes()
                );
            }
        }

        public async Task GetHistoricalOrdersAndTrades()
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            if (_exchangeId == (byte)WebsocketExchange.Gemini)
            {
                _logger.Information(
                    "Skipping historical orders and trades retrieval for Gemini due to API limitations. Only open orders will be retrieved.",
                    Configuration.Exchange
                );
                return;
            }
            var ordersAndTradeHistory = await _client.GetHistoricalOrdersAndTradesAsync();
            foreach (var trade in ordersAndTradeHistory.trades)
            {
                string symbol = await SymbolMapperUtilities.GetGlobalSymbol(_client, trade.Symbol);
                if (Orders.TryGetValue(trade.OrderId, out OrderMsg msg))
                {
                    msg.SeqId = Interlocked.Increment(ref msg.SeqId);
                    msg.FilledPrice = Globals.ScaleValue(trade.Price);
                    msg.FilledQuantity = Globals.ScaleValue(trade.Size);
                    msg.Timestamp = trade.Timestamp.ToUnixTimeMilliseconds();
                    msg.Status = OrderStatusType.HistoricalTrade;
                    UserOrderUpdatedEvent?.Invoke(msg.OrderId, msg.ToBytes());
                }
                else
                {
                    msg = new OrderMsg()
                    {
                        SeqId = 0,
                        Exchange = CEMapperUtilities.ExchangeMap[_client.Configuration.Name],
                        InstrumentId = Globals.GetInstrumentId(symbol),
                        FilledPrice = Globals.ScaleValue(trade.Price),
                        FilledQuantity = Globals.ScaleValue(trade.Size),
                        Side = CEMapperUtilities.TradeSideMap[trade.Side],
                        Status = OrderStatusType.HistoricalTrade,
                        Timestamp = trade.Timestamp.ToUnixTimeMilliseconds(),
                    };
                    Orders.Add(trade.OrderId, msg);
                    UserOrderUpdatedEvent?.Invoke(msg.OrderId, msg.ToBytes());
                }
            }
        }

        protected abstract ICrossExchangeClient SetupClient(DrasilAccount exchange);

        public async Task<CEOrder> SendOrder(SendOrderRequestMsg order, bool websocketOrder = false)
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            string symbol = Globals.GetSymbol(order.InstrumentIds[0]);
            if (symbol == null)
                throw new InvalidDataException(
                    "Unknown symbol for instrument id " + order.InstrumentIds[0]
                );
            string exchangeSymbol = websocketOrder
                ? SymbolMapperUtilities.GetWebsocketExchangeSymbol(_client, symbol)
                : await SymbolMapperUtilities.GetExchangeSymbol(_client, symbol);
            decimal price = (decimal)(order.QuoteQuantity / Globals.SCALAR);
            decimal size = (decimal)(order.BaseQuantity / Globals.SCALAR);
            if (order.OrderSide == OrderSideType.BuyOpen)
            {
                return await _client.SendOrder(exchangeSymbol, CEOrderSide.BuyOpen, price, size);
            }
            else
            {
                return await _client.SendOrder(exchangeSymbol, CEOrderSide.SellClose, price, size);
            }
        }

        public async Task CancelAllOrders()
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            var data = await _client.GetOpenOrdersAsync();
            foreach (var order in data)
            {
                if (order.OrderId == null)
                    throw new InvalidDataException("Order Id cannot be null");
                if (order.Symbol == null)
                    throw new InvalidDataException("Symbol cannot be null");
                await _client.CancelOrder(order.OrderId, order.Symbol);
            }
        }

        public async Task CancelOrder(CancelOrderRequestMsg order)
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            if (
                DrasilOrderIdToExchangeOrderIdMap.TryGetValue(
                    order.OrderId,
                    out string? exchangeOrderId
                )
                && exchangeOrderId != null
                && Orders.TryGetValue(exchangeOrderId, out OrderMsg doyenOrder)
            )
            {
                string symbol = Globals.GetSymbol(doyenOrder.InstrumentId);
                await _client.CancelOrder(exchangeOrderId, symbol);
            }
            else
            {
                Log.Error(
                    "Cannot find exchange order id for doyen order id {OrderId}",
                    order.OrderId
                );
            }
        }

        protected bool HasActiveSubscriptions()
        {
            return _candlestickSubscriptions.Values.Any(s => s == SubscriptionState.Subscribed)
                || _orderBookSubscriptions.Values.Any(s => s == SubscriptionState.Subscribed)
                || _tradesSubscriptions.Values.Any(s => s == SubscriptionState.Subscribed);
        }

        public virtual async ValueTask DisposeAsync()
        {
            StopHealthCheckTimer();
            if (_authenticatedWebSocket != null)
            {
                _authenticatedWebSocket.OnDisconnected -= _authenticatedWebSocket_OnDisconnected;
                _authenticatedWebSocket.OrderUpdate -= _authenticatedWebSocket_OnOrderUpdate;
                _authenticatedWebSocket.AccountBalanceUpdate -=
                    _authenticatedWebSocket_AccountBalanceUpdate;
                _authenticatedWebSocket.TradeUpdate -= _authenticatedWebSocket_TradeUpdate;
                if (_authenticatedWebSocket is BinanceAuthenticatedWebSocket bus)
                {
                    await bus.DisconnectAsync();
                }
                await _authenticatedWebSocket.DisconnectAsync();
                await Task.Delay(500);
            }
            if (_publicWebSocket != null)
            {
                _publicWebSocket.OnDisconnected -= _publicWebSocket_OnDisconnected;
                await _publicWebSocket.DisconnectAsync();
                await Task.Delay(500);
            }
            _healthCheckLock?.Dispose();
        }
    }
}
