/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls.Primitives;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using ExchangeSharp;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Models
{
    internal enum SubscriptionState
    {
        None,
        Subscribing,
        Subscribed,
        Unsubscribing,
        Unsubscribed
    }

    public class DoyenExchange : IDisposable
    {
        internal event OnUserTradeReceived? UserTradeReceivedEvent;
        internal delegate void OnUserTradeReceived(DoyenTrade trade);

        internal event OnUserOrderUpdated? UserOrderUpdatedEvent;
        internal delegate void OnUserOrderUpdated(DoyenOrder order);

        internal event OnAccountBalancesUpdated? AccountBalancesUpdatedEvent;
        internal delegate void OnAccountBalancesUpdated(DoyenBalance balance);

        internal event OnCandlestickUpdate? CandlestickUpdateEvent;
        internal delegate void OnCandlestickUpdate(CECandlestick candle);

        internal event OnTradeUpdate? TradeUpdateEvent;
        internal delegate void OnTradeUpdate(DoyenTrade trade);

        internal event OnRawTradeUpdate? RawTradeUpdateEvent;
        internal delegate void OnRawTradeUpdate(CETrade trade);

        internal event OnOrderBookUpdate? OrderBookUpdateEvent;
        internal delegate void OnOrderBookUpdate(CEBook book);

        private ICrossExchangeClient? _client;
        private ICEPublicWebSocket? _publicWebSocket;
        private ICEAuthenticatedWebSocket? _authenticatedWebSocket;
        private SemaphoreSlim _messageLock = new SemaphoreSlim(1, 1);
        private Dictionary<string, SubscriptionState> _candlestickSubscriptions = new Dictionary<string, SubscriptionState>();
        private Dictionary<string, SubscriptionState> _orderBookSubscriptions = new Dictionary<string, SubscriptionState>();
        private Dictionary<string, SubscriptionState> _tradesSubscriptions = new Dictionary<string, SubscriptionState>();
        private Dictionary<string, string> _exchangeToGlobalSymbols = new Dictionary<string, string>();
        private Dictionary<string, string> _globalToExchangeSymbols = new Dictionary<string, string>();
        private Dictionary<string, string> _exchangeToGlobalWebSocketSymbols = new Dictionary<string, string>();
        private Dictionary<string, string> _globalToExchangeWebSocketSymbols = new Dictionary<string, string>();
        private Dictionary<string, List<string>> _webhookConnections = new Dictionary<string, List<string>>();

        internal ICrossExchangeClient? Client => _client;
        internal ICEPublicWebSocket? PublicWebSocket => _publicWebSocket;
        internal ICEAuthenticatedWebSocket? AuthenticatedWebSocket => _authenticatedWebSocket;
        // Sim accounts authenticate with the signed-in user's token, not exchange API keys.
        internal bool HasCredentials => Configuration.Exchange == CEExchangeType.Simulated || !string.IsNullOrWhiteSpace(Configuration.PrivateAPIKey) || !string.IsNullOrWhiteSpace(Configuration.PublicAPIKey);
        internal string? Account { get; set; }
        internal HashSet<DoyenTrade> Trades { get; private set; } = new HashSet<DoyenTrade>();
        internal Dictionary<string, DoyenOrder> Orders { get; private set; } = new Dictionary<string, DoyenOrder>();
        internal Dictionary<string, DoyenBalance> Balances { get; private set; } = new Dictionary<string, DoyenBalance>();
        internal DoyenAccount Configuration { get; private set; }

        internal Dictionary<string, CEQuote> SymbolQuotesTable { get; private set; } = new Dictionary<string, CEQuote>();

        internal CEWebSocketState PublicWebsocketState => _publicWebSocket?.State ?? CEWebSocketState.Disconnected;
        internal CEWebSocketState AuthenticatedWebsocketState => _authenticatedWebSocket?.State ?? CEWebSocketState.Disconnected;

        internal DoyenExchange(DoyenAccount configuration)
        {
            Configuration = configuration;
        }

        internal async Task LoadSymbols()
        {
            await GetSymbolQuotes();
        }

        internal async Task<bool> InitializeNew(DoyenAccount newConfiguration)
        {
            try
            {
                Configuration = newConfiguration;

                await Stop();

                _client = SetupClient(Configuration);

                NotificationController.Instance.Show(Configuration.AccountName ?? "Exchange", $"Connecting to {Configuration.AccountName} exchange. . .", Avalonia.Controls.Notifications.NotificationType.Information, null);

                await _client.Initialize();

                if (newConfiguration.GetSymbols)
                {
                    await GetSymbolQuotes();
                }

                if (!await InitializePublicClient())
                {
                    return false;
                }

                NotificationController.Instance.Show(Configuration.AccountName ?? "Exchange", $"{Configuration.AccountName} data connection established.", Avalonia.Controls.Notifications.NotificationType.Success, null);

                if (HasCredentials)
                {
                    NotificationController.Instance.Show(Configuration.AccountName ?? "Exchange", $"Connecting to {Configuration.AccountName} account . . .", Avalonia.Controls.Notifications.NotificationType.Information, null);
                    return await InitializePrivateClient();
                }

                return true;
            }
            catch(Exception ex)
            {
                Log.Logger.Error("{class}::{function} exception: {exception}", nameof(DoyenExchange), "InitializeNew", ex);
                return false;
            }
        }

        internal async Task Stop()
        {
            Balances.Clear();
            Orders.Clear();
            Trades.Clear();
            if (_authenticatedWebSocket != null)
            {
                await StopPrivateClient();
            }
            if (_publicWebSocket != null)
            {
                await StopPublicClient();
            }
        }

        private async Task StopPrivateClient()
        {
            _authenticatedWebSocket!.OnDisconnected -= _authenticatedWebSocket_OnDisconnected;
            _authenticatedWebSocket.OrderUpdate -= _authenticatedWebSocket_OnOrderUpdate;
            _authenticatedWebSocket.AccountBalanceUpdate -= _authenticatedWebSocket_AccountBalanceUpdate;
            _authenticatedWebSocket.TradeUpdate -= _authenticatedWebSocket_TradeUpdate;
            if (_authenticatedWebSocket.State == CEWebSocketState.Connected)
            {
                await _authenticatedWebSocket.DisconnectAsync();
            }
        }

        private async Task StopPublicClient(bool clearSubscriptions = true)
        {
            if (clearSubscriptions)
            {
                _orderBookSubscriptions.Clear();
                _tradesSubscriptions.Clear();
                _candlestickSubscriptions.Clear();
            }
            _publicWebSocket!.OnDisconnected -= _publicWebSocket_OnDisconnected;
            _publicWebSocket.OrderBookUpdate -= _publicWebSocket_OrderBookUpdate;
            _publicWebSocket.TradeUpdate -= _publicWebSocket_TradeUpdate;
            _publicWebSocket.CandlestickUpdate -= _publicWebSocket_CandlestickUpdate;
            if (_publicWebSocket.State == CEWebSocketState.Connected)
            {
                await _publicWebSocket.DisconnectAsync();
            }
        }

        internal async Task InitializeWithExistingClient(DoyenAccount newConfiguration, DoyenExchange existingExchange)
        {
            Configuration = newConfiguration;
            _client = existingExchange.Client;
            await StopPrivateClient();
            await InitializePrivateClient();
            _publicWebSocket = existingExchange.PublicWebSocket;
        }

        private async Task<bool> InitializePublicClient()
        {
            try
            {
                if (_client == null) throw new Exception("Client not initialized");
                _publicWebSocket = _client.GetPublicWebsocket();
                if (Configuration.OrderBookEnabled)
                {
                    _publicWebSocket.OrderBookUpdate += _publicWebSocket_OrderBookUpdate;
                }
                if (Configuration.TimeSalesEnabled)
                {
                    _publicWebSocket.TradeUpdate += _publicWebSocket_TradeUpdate;
                }
                if (Configuration.ChartingEnabled)
                {
                    _publicWebSocket.CandlestickUpdate += _publicWebSocket_CandlestickUpdate;
                }
                _publicWebSocket.OnDisconnected += _publicWebSocket_OnDisconnected;
                await _publicWebSocket.ConnectAsync();
                await _publicWebSocket.StartAsync();
                return true;
            }
            catch (Exception ex)
            {
                Log.Logger.Error(ex, $"[DoyenExchange] Error initializing public client for account {Configuration.AccountName}: {ex.Message}");
                NotificationController.Instance.Show(Configuration.AccountName ?? "Exchange", $"Error initializing public client for {Configuration.AccountName}.", Avalonia.Controls.Notifications.NotificationType.Error, null);
            }
            return false;
        }

        private async void _publicWebSocket_OnDisconnected(ICEWebSocket obj)
        {
            if (AppController.Instance.AppCancellationTokenSource.IsCancellationRequested) return;
            Trace.WriteLine($"[DoyenExchange] Public WebSocket disconnected for account {Configuration.AccountName}");
            await ReconnectWebSocket();
        }

        private async Task ReconnectWebSocket()

        {
            await StopPublicClient(false);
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

        private async Task<bool> InitializePrivateClient()
        {
            if (_client == null) throw new Exception("Client not initialized");
            if (_authenticatedWebSocket != null && _authenticatedWebSocket.State == CEWebSocketState.Connected)
            {
                await _authenticatedWebSocket.DisconnectAsync();
            }
            if (HasCredentials)
            {
                try
                {
                    _authenticatedWebSocket = _client.GetAuthenticatedWebsocket();
                    _authenticatedWebSocket.OnDisconnected += _authenticatedWebSocket_OnDisconnected;
                    _authenticatedWebSocket.OrderUpdate += _authenticatedWebSocket_OnOrderUpdate;
                    _authenticatedWebSocket.AccountBalanceUpdate += _authenticatedWebSocket_AccountBalanceUpdate;
                    _authenticatedWebSocket.TradeUpdate += _authenticatedWebSocket_TradeUpdate;

                    await GetBalances();

                    await GetOpenOrders();

                    await GetHistoricalOrdersAndTrades();

                    await GetSymbolQuotes();

                    await _authenticatedWebSocket.RunAsync();

                    Account = Configuration.AccountName;

                    NotificationController.Instance.Show(Configuration.AccountName ?? "Exchange", $"{Configuration.AccountName} account connected.", Avalonia.Controls.Notifications.NotificationType.Success, null);
                    return true;
                }
                catch (Exception ex)
                {
                    Log.Logger.Error(ex, $"[DoyenExchange] Error initializing authenticated WebSocket for account {Configuration.AccountName}: {ex.Message}");
                    NotificationController.Instance.Show(Configuration.AccountName ?? "Exchange", $"Invalid credentials for {Configuration.AccountName}.", Avalonia.Controls.Notifications.NotificationType.Error, null);
                }
            }
            return false;
        }

        private async void _authenticatedWebSocket_OnDisconnected(ICEWebSocket obj)
        {
            if (AppController.Instance.AppCancellationTokenSource.IsCancellationRequested) return;
            Trace.WriteLine($"[DoyenExchange] Authenticated WebSocket disconnected for account {Configuration.AccountName}");
            if (HasCredentials)
            {
                await InitializePrivateClient();
            }
        }

        internal async Task<CEQuote> GetSymbolQuote(string symbol)
        {
            var quote = await _client!.GetQuote(symbol);
            string globalSymbol = await _client.GetGlobalSymbolFromExchangeSymbol(symbol);
            string validatedSymbol = SymbolMappingHelper.GetValidatedSymbol(globalSymbol);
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

        internal async Task GetSymbolQuotes()
        {
            var quotes = await _client!.GetSymbolsAsync();
            foreach (var quote in quotes)
            {
                string globalSymbol = await _client.GetGlobalSymbolFromExchangeSymbol(quote.Key);
                string validatedSymbol = SymbolMappingHelper.GetValidatedSymbol(globalSymbol);
                if (SymbolQuotesTable.TryGetValue(validatedSymbol, out CEQuote? existingQuote))
                {
                    existingQuote.Bid = quote.Value.Bid;
                    existingQuote.Ask = quote.Value.Ask;
                    existingQuote.Last = quote.Value.Last;
                }
                else
                {
                    SymbolQuotesTable.Add(validatedSymbol, quote.Value);
                }
            }
            foreach(var balance in Balances)
            {
                if (balance.Value.ExchangeRate == null)
                {
                    if (balance.Value.Exchange == null) throw new Exception("Balance exchange cannot be null when trying to get exchange rate");
                    balance.Value.GetExchangeRate();
                }
            }
        }

        internal async Task<List<CECandlestick>> GetHistoricalCandlesticksListAsync(string symbol, int periodSeconds)
        {
            bool showError = false;
            try
            {
                string exchangeSymbol = await GetExchangeSymbol(symbol);
                if (_client == null) throw new Exception("Client not initialized");
                var candles = await _client.GetCandlestickDataAsync(exchangeSymbol, periodSeconds);
                showError = !candles.Any();
                return candles.ToList();
            }
            catch (Exception ex)
            {
                Log.Logger.Error(ex, $"[DoyenExchange] Error getting historical candlesticks for {symbol}: {ex.Message}");
                showError = true;
                return new List<CECandlestick>();
            }
            finally
            {
                if (showError)
                {
                    NotificationController.Instance.Show(Configuration.Exchange.ToString(), $"{symbol} has no historical data.", Avalonia.Controls.Notifications.NotificationType.Error, null);
                }
            }
        }

        internal async Task GetHistoricalCandlesticksAsEventsAsync(string symbol, int periodSeconds)
        {
            bool showError = false;
            try
            {
                string exchangeSymbol = await GetExchangeSymbol(symbol);
                if(_client == null) throw new Exception("Client not initialized");
                var candles = await _client.GetCandlestickDataAsync(exchangeSymbol, periodSeconds);
                showError = !candles.Any();
                foreach (var candle in candles)
                {
                    CandlestickUpdateEvent?.Invoke(candle);
                }
            }
            catch (Exception ex)
            {
                Log.Logger.Error(ex, $"[DoyenExchange] Error getting historical candlesticks for {symbol}: {ex.Message}");
                showError = true;
            }
            finally
            {
                if (showError)
                {
                    NotificationController.Instance.Show(Configuration.Exchange.ToString(), $"{symbol} has no historical data.", Avalonia.Controls.Notifications.NotificationType.Error, null);
                }
            }
        }

        internal async Task GetHistoricalTrades(string symbol)
        {
            bool showError = false;
            try
            {
                if (_client == null)
                {
                    Log.Logger.Error($"[DoyenExchange] Error getting historical trades for {symbol} on {Configuration.AccountName}: client is null");
                    throw new Exception("Client not initialized");
                }
                string exchangeSymbol = await GetExchangeSymbol(symbol);
                List<CETrade> trades = await _client.GetTimeAndSales(exchangeSymbol);
                showError = trades.Count == 0;
                foreach (CETrade trade in trades)
                {
                    if (trade.Symbol == null) throw new Exception("Trade symbol cannot be null");
                    DoyenTrade doyenTrade = GetDoyenTradeFromCETrade(symbol, trade);
                    RawTradeUpdateEvent?.Invoke(trade);
                    TradeUpdateEvent?.Invoke(doyenTrade);
                }
            }
            catch (Exception ex)
            {
                showError = true;
                Log.Logger.Error(ex, $"[DoyenExchange] Error getting historical trades for {symbol} on {Configuration.AccountName}: {ex.Message}");
            }
            finally
            {
                if (showError)
                {
                    NotificationController.Instance.Show(Configuration.Exchange.ToString(), $"{symbol} has no historical trades.", Avalonia.Controls.Notifications.NotificationType.Error, null);
                }
            }
        }

        internal async Task SubscribeCandlesAsync(string symbol, int periodSeconds)
        {
            Log.Information("Subscribing to candlesticks for {Symbol} with period {PeriodSeconds}s on {Exchange}", symbol, periodSeconds, Configuration.Exchange);
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                {
                    Log.Error("Public WebSocket not initialized when subscribing to candles for {Symbol}", symbol);
                    throw new Exception("Public WebSocket not initialized");
                }
                if (_client == null)
                {
                    Log.Error("Client not initialized when subscribing to candles for {Symbol}", symbol);
                    throw new Exception("Client not initialized");
                }
                string exchangeSymbol = GetWebsocketExchangeSymbol(symbol);
                string key = GetCandleSubscriptionKey(exchangeSymbol, periodSeconds);
                if (!_candlestickSubscriptions.TryGetValue(key, out SubscriptionState state) && state != SubscriptionState.Subscribing)
                {
                    try
                    {
                        Log.Debug("Subscribing to candlesticks: {ExchangeSymbol} ({Key}) on {Exchange}", exchangeSymbol, key, Configuration.Exchange);
                        _candlestickSubscriptions.Add(key, SubscriptionState.Subscribing);
                        await _publicWebSocket.SubscribeCandlesticksAsync(exchangeSymbol, periodSeconds);
                        _candlestickSubscriptions[key] = SubscriptionState.Subscribed;
                        Log.Information("Successfully subscribed to candlesticks: {ExchangeSymbol} ({Key}) on {Exchange}", exchangeSymbol, key, Configuration.Exchange);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Error subscribing to candlesticks for {ExchangeSymbol} ({Key}) on {Exchange}", exchangeSymbol, key, Configuration.Exchange);
                        _candlestickSubscriptions[key] = SubscriptionState.None;
                        throw;
                    }
                }
                else
                {
                    Log.Debug("Already subscribed or subscribing to candlesticks: {ExchangeSymbol} ({Key}) on {Exchange}", exchangeSymbol, key, Configuration.Exchange);
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        private string GetCandleSubscriptionKey(string symbol, int periodSeconds)
        {
            return $"{symbol}.{periodSeconds}";
        }

        internal async Task SubscribeOrderBookAsync(string symbol)
        {
            Log.Information("Subscribing to order book for {Symbol} on {Exchange}", symbol, Configuration.Exchange);
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                {
                    Log.Error("Public WebSocket not initialized when subscribing to order book for {Symbol}", symbol);
                    throw new Exception("Public WebSocket not initialized");
                }
                if (_client == null)
                {
                    Log.Error("Client not initialized when subscribing to order book for {Symbol}", symbol);
                    throw new Exception("Client not initialized");
                }
                string exchangeSymbol = GetWebsocketExchangeSymbol(symbol);
                if (!_orderBookSubscriptions.TryGetValue(symbol, out SubscriptionState state))
                {
                    Log.Debug("Subscribing to order book: {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                    try
                    {
                        switch (_client.Exchange)
                        {
                            case CEExchangeType.Gemini:
                                if (!_tradesSubscriptions.TryGetValue(symbol, out SubscriptionState tradeState) && state != SubscriptionState.Subscribed && state != SubscriptionState.Subscribing)
                                {
                                    Log.Debug("Gemini: Subscribing to level2 for {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                                    _tradesSubscriptions.Add(symbol, SubscriptionState.Subscribing);
                                    try
                                    {
                                        await _publicWebSocket.SubscribeLevel2Async(exchangeSymbol);
                                        _tradesSubscriptions[symbol] = SubscriptionState.Subscribed;
                                    }
                                    catch (Exception ex)
                                    {
                                        Log.Error(ex, "Error subscribing to level2 for {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                                        _tradesSubscriptions[symbol] = SubscriptionState.None;
                                        throw;
                                    }
                                    Log.Information("Gemini: Successfully subscribed to level2 for {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                                }
                                break;
                            default:
                                await _publicWebSocket.SubscribeOrderBookAsync(exchangeSymbol);
                                break;
                        }
                        _orderBookSubscriptions[symbol] = SubscriptionState.Subscribed;
                        Log.Information("Successfully subscribed to order book: {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Error subscribing to order book for {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                        _orderBookSubscriptions[symbol] = SubscriptionState.None;
                        throw;
                    }
                }
                else
                {
                    Log.Debug("Already subscribed or subscribing to order book: {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        internal async Task SubscribeTradesAsync(string symbol)
        {
            Log.Information("Subscribing to trades for {Symbol} on {Exchange}", symbol, Configuration.Exchange);
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null)
                {
                    Log.Error("Public WebSocket not initialized when subscribing to trades for {Symbol}", symbol);
                    throw new Exception("Public WebSocket not initialized");
                }
                if (_client == null)
                {
                    Log.Error("Client not initialized when subscribing to trades for {Symbol}", symbol);
                    throw new Exception("Client not initialized");
                }
                string exchangeSymbol = GetWebsocketExchangeSymbol(symbol);
                if (!_tradesSubscriptions.TryGetValue(symbol, out SubscriptionState state) && state != SubscriptionState.Subscribing)
                {
                    Log.Debug("Subscribing to trades: {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                    _tradesSubscriptions.Add(symbol, SubscriptionState.Subscribing);
                    try
                    {
                        switch (_client.Exchange)
                        {
                            case CEExchangeType.Gemini:
                                if (!_orderBookSubscriptions.TryGetValue(symbol, out SubscriptionState obState) && obState != SubscriptionState.Subscribing)
                                {
                                    Log.Debug("Gemini: Subscribing to level2 for {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                                    _orderBookSubscriptions.Add(symbol, SubscriptionState.Subscribing);
                                    try
                                    {
                                        await _publicWebSocket.SubscribeLevel2Async(exchangeSymbol);
                                        _orderBookSubscriptions[symbol] = SubscriptionState.Subscribed;
                                        Log.Information("Gemini: Successfully subscribed to level2 for {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                                    }
                                    catch (Exception ex)
                                    {
                                        Log.Error(ex, "Error subscribing to level2 for {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                                        _orderBookSubscriptions[symbol] = SubscriptionState.None;
                                        throw;
                                    }
                                }
                                break;
                            default:
                                await _publicWebSocket.SubscribeTradesAsync(exchangeSymbol);
                                break;
                        }
                        _tradesSubscriptions[symbol] = SubscriptionState.Subscribed;
                        Log.Information("Successfully subscribed to trades: {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Error subscribing to trades for {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                        _tradesSubscriptions[symbol] = SubscriptionState.None;
                        throw;
                    }
                }
                else
                {
                    Log.Debug("Already subscribed or subscribing to trades: {ExchangeSymbol} ({Symbol}) on {Exchange}", exchangeSymbol, symbol, Configuration.Exchange);
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        internal async Task UnsubscribeCandlesAsync(string symbol, int periodSeconds)
        {
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null) throw new Exception("Public WebSocket not initialized");
                if (_client == null) throw new Exception("Client not initialized");
                string exchangeSymbol = GetWebsocketExchangeSymbol(symbol);
                string key = GetCandleSubscriptionKey(exchangeSymbol, periodSeconds);
                if (_candlestickSubscriptions.TryGetValue(key, out SubscriptionState state))
                {
                    await _publicWebSocket.UnsubscribeCandlesticksAsync(exchangeSymbol, periodSeconds);
                    _candlestickSubscriptions.Remove(key);
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        internal async Task UnsubscribeOrderBookAsync(string symbol)
        {
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null) throw new Exception("Public WebSocket not initialized");
                if (_client == null) throw new Exception("Client not initialized");
                string exchangeSymbol = GetWebsocketExchangeSymbol(symbol);
                if (_orderBookSubscriptions.TryGetValue(symbol, out SubscriptionState state) && state == SubscriptionState.Subscribed)
                {
                    switch (_client.Exchange)
                    {
                        case CEExchangeType.Gemini:
                            if (!_tradesSubscriptions.TryGetValue(symbol, out SubscriptionState tradeState) && tradeState == SubscriptionState.Subscribed)
                            {
                                await _publicWebSocket.UnsubscribeLevel2Async(exchangeSymbol);
                                _tradesSubscriptions.Remove(symbol);
                            }
                            break;
                        default:
                            await _publicWebSocket.UnsubscribeOrderBookAsync(exchangeSymbol);
                            break;
                    }
                    _orderBookSubscriptions.Remove(symbol);
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        internal async Task UnsubscribeTradesAsync(string symbol)
        {
            await _messageLock.WaitAsync();
            try
            {
                if (_publicWebSocket == null) throw new Exception("Public WebSocket not initialized");
                if (_client == null) throw new Exception("Client not initialized");
                string exchangeSymbol = GetWebsocketExchangeSymbol(symbol);
                if (_tradesSubscriptions.TryGetValue(symbol, out SubscriptionState state) && state == SubscriptionState.Subscribed)
                {
                    switch (_client.Exchange)
                    {
                        case CEExchangeType.Gemini:
                            if (!_orderBookSubscriptions.TryGetValue(symbol, out SubscriptionState obState) && obState == SubscriptionState.Subscribed)
                            {
                                await _publicWebSocket.UnsubscribeLevel2Async(exchangeSymbol);
                                _orderBookSubscriptions.Remove(symbol);
                            }
                            break;
                        default:
                            await _publicWebSocket.UnsubscribeTradesAsync(exchangeSymbol);
                            break;
                    }
                    _tradesSubscriptions.Remove(symbol);
                }
            }
            finally
            {
                _messageLock.Release();
            }
        }

        private async void _publicWebSocket_CandlestickUpdate(CECandlestick candle)
        {
            if(candle.Symbol == null) throw new Exception(Account + " Candlestick symbol cannot be null");
            if(!IsGlobalSymbol(candle.Symbol))
            {
                string symbol = await GetWebsocketGlobalSymbol(candle.Symbol);
                candle.Symbol = symbol;
            }
            CandlestickUpdateEvent?.Invoke(candle);
        }

        private async void _publicWebSocket_OrderBookUpdate(CEBook book)
        {
            if(book.Symbol == null) throw new Exception("Book symbol cannot be null");
            if (!IsGlobalSymbol(book.Symbol))
            {
                string symbol = await GetWebsocketGlobalSymbol(book.Symbol);
                book.Symbol = symbol;
            }
            OrderBookUpdateEvent?.Invoke(book);
        }

        private async void _publicWebSocket_TradeUpdate(CETrade trade)
        {
            if (trade.Symbol == null) throw new Exception("Trade symbol cannot be null");
            string symbol = await GetWebsocketGlobalSymbol(trade.Symbol);
            DoyenTrade doyenTrade = GetDoyenTradeFromCETrade(symbol, trade);
            RawTradeUpdateEvent?.Invoke(trade);
            TradeUpdateEvent?.Invoke(doyenTrade);
        }

        private void _authenticatedWebSocket_AccountBalanceUpdate(CEAccountBalance accountBalance)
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
                    existingBalance = new DoyenBalance(this)
                    {
                        Account = Configuration.AccountName,
                        Exchange = _client!.Configuration.Name.ToString(),
                        Symbol = balance.Key,
                        Available = balance.Value.Available,
                        Locked = balance.Value.Locked
                    };
                    Balances.Add(balance.Key, existingBalance);
                }
                AccountBalancesUpdatedEvent?.Invoke(existingBalance);
            }
        }

        private ICrossExchangeClient SetupClient(DoyenAccount exchange)
        {
            CEExchange cEExchange = new CEExchange() { PublicAPIKey = exchange.PublicAPIKey, PrivateAPIKey = exchange.PrivateAPIKey };
            switch (exchange.Exchange)
            {
                case CEExchangeType.BinanceUS:
                    return new BinanceClient(cEExchange);
                case CEExchangeType.Kraken:
                    return new KrakenClient(cEExchange);
                case CEExchangeType.Gemini:
                    return new GeminiClient(cEExchange);
                case CEExchangeType.CryptoCom:
                    return new CryptoComClient(cEExchange);
                case CEExchangeType.Coinbase:
                    return new CoinbaseClient(cEExchange);
                case CEExchangeType.Simulated:
                    return new Services.DoyenSim.DoyenSimExchangeClient(
                        new Uri(ConfigurationController.Instance.RoutesConfiguration.SimUrl),
                        () => ConfigurationController.Instance.AuthToken ?? Environment.GetEnvironmentVariable("DOYEN_SIM_TOKEN") ?? string.Empty,
                        exchange.PublicAPIKey); // Optional: sim account id or name to trade.
                default:
                    throw new NotImplementedException();
            }
        }

        internal async Task CancelAllOrders()
        {
            if(_client == null) throw new Exception("Client not initialized");
            var data = await _client.GetOpenOrdersAsync();
            foreach (var order in data)
            {
                if(order.OrderId == null) throw new Exception("Order Id cannot be null");
                if(order.Symbol == null) throw new Exception("Symbol cannot be null");
                await _client.CancelOrder(order.OrderId, order.Symbol);
            }
        }

        internal async Task CancelOrders(List<DoyenOrder> orders)
        {
            if(orders == null) throw new Exception("Orders cannot be null");
            foreach (var order in orders)
            {
                await CancelOrder(order);
            }
        }

        internal async Task CancelOrder(DoyenOrder order)
        {
            if (order.OrderId == null) throw new Exception("Order Id cannot be null");
            if (order.Symbol == null) throw new Exception("Symbol cannot be null");
            if (_client == null) throw new Exception("Client not initialized");
            string symbol = await GetExchangeSymbol(order.Symbol);
            if (ConfigurationController.Instance.AppConfiguration.UsageDataCollection)
            {
                await AppController.Instance.CommunityApi.AddOrderCancelAsync(new WebAPI.Shared.Models.Public.OrderCancelRequest()
                {
                    Exchange = _client.Configuration.Name.ToStringInvariant(),
                    Symbol = order.Symbol
                });
            }
            await _client.CancelOrder(order.OrderId, symbol);
        }

        private async void _authenticatedWebSocket_TradeUpdate(CETrade trade)
        {
            if (_client == null) throw new Exception("Client not initialized");
            else if(_client.Configuration == null) throw new Exception("Client configuration cannot be null");
            string symbol = await GetGlobalSymbol(trade.Symbol);
            DoyenTrade doyenTrade = GetDoyenTradeFromCETrade(symbol, trade);
            if (trade.OrderId != null && Orders.TryGetValue(trade.OrderId, out DoyenOrder? order))
            {
                doyenTrade.OrderSize = order.Size;
                doyenTrade.Partial = order.Filled < order.Size;
            }

            UserTradeReceivedEvent?.Invoke(doyenTrade);

            await SendTradeNotifications(doyenTrade);
        }

        private async Task SendTradeNotifications(DoyenTrade trade)
        {
            // Play sound for trade notifications
            string globalSymbol = await GetWebsocketGlobalSymbol(trade.Symbol ?? throw new InvalidOperationException("Trade symbol cannot be null"));
            if (ConfigurationController.Instance.SymbolConfiguration == null)
            {
                throw new Exception("SymbolConfiguration is not initialized.");
            }
            SymbolSettings settings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(globalSymbol);
            NotificationController.Instance.Show("Trade", $"{trade.Exchange}: {globalSymbol} {trade.Side} {trade.Size} @ {trade.Price}", Avalonia.Controls.Notifications.NotificationType.Success, settings);
        }

        private DoyenTrade GetDoyenTradeFromCETrade(string symbol, CETrade trade)
        {
            if (_client == null) throw new Exception("Client not initialized");
            return new DoyenTrade()
            {
                Exchange = _client.Configuration.Name.ToString(),
                Timestamp = trade.Timestamp.LocalDateTime,
                Symbol = symbol,
                OrderId = trade.OrderId, // Use ClientOrderId if available
                Price = trade.Price,
                Size = trade.Size,
                Side = trade.Side == CETradeSide.Buy ? "Buy" : "Sell",
                Partial = false,
                OrderSize = trade.Size // Ensure OrderSize is set correctly
            };
        }

        private async void _authenticatedWebSocket_OnOrderUpdate(CEOrder order)
        {
            if (_client == null) throw new Exception("Client not initialized");
            else if (_client.Configuration == null) throw new Exception("Client configuration cannot be null");
            else if (order.OrderId == null) throw new Exception("Order cannot have a NULL order id");

            if (Orders.TryGetValue(order.OrderId, out DoyenOrder? doyenOrder))
            {
                if (!HandledSpecialCase(order, doyenOrder))
                {
                    if (order.SizeFilled > doyenOrder.Filled)
                    {
                        doyenOrder.LastTradeTime = DateTime.Now;
                    }
                    doyenOrder.TerminalStatus = order.IsInTerminalStatus;
                    doyenOrder.Filled = order.SizeFilled;
                    if (!order.IsInTerminalStatus)
                    {
                        doyenOrder.Size = order.Size;
                        doyenOrder.Price = order.Price;
                        doyenOrder.Value = order.Size * order.Price;
                    }
                    doyenOrder.Status = order.Status;
                    doyenOrder.LastUpdateTime = DateTime.Now;
                }
            }
            else
            {
                string symbol = await GetWebsocketGlobalSymbol(order.Symbol ?? throw new InvalidOperationException("Symbol cannot be null"));
                doyenOrder = new DoyenOrder()
                {
                    ExchangeType = _client.Configuration.Name,
                    OrderTime = order.TimeStamp,
                    LastUpdateTime = DateTime.Now,
                    Symbol = symbol,
                    OrderId = order.OrderId,
                    Status = order.Status,
                    Filled = order.SizeFilled,
                    OrderType = "Limit",
                    Side = order.Side == CEOrderSide.BuyOpen ? "Buy" : "Sell",
                    TerminalStatus = order.IsInTerminalStatus,
                    Size = order.Size,
                    Price = order.Price,
                    Value = order.Size * order.Price
                };
                Orders.Add(order.OrderId, doyenOrder);
            }
            if (order.IsInTerminalStatus)
            {
                doyenOrder.CompletedTime = DateTime.Now;
            }
            if (doyenOrder.OrderId == null) throw new InvalidOperationException("Order Id cannot be null");
            string[] symbols = doyenOrder.Symbol?.Split('-') ?? throw new InvalidOperationException("Order symbol cannot be null");
            string baseSymbol = symbols[0];
            string quoteSymbol = symbols[1];
            if (Balances.TryGetValue(baseSymbol, out DoyenBalance? baseBalance))
            {
                if (Balances.TryGetValue(quoteSymbol, out DoyenBalance? quoteBalance))
                {
                    decimal baseQuantityChange = doyenOrder.Side == "Buy" ? doyenOrder.Filled : -doyenOrder.Filled;
                    decimal quoteQuantityChange = doyenOrder.Side == "Buy" ? -doyenOrder.Value : doyenOrder.Value;
                    switch (doyenOrder.Status)
                    {
                        case CEOrderStatus.Open:
                            baseBalance.UpdateWithOrder(doyenOrder.Size);
                            break;
                        case CEOrderStatus.Cancelled:
                            baseBalance.UpdateWithOrder(-doyenOrder.Size);
                            break;
                        case CEOrderStatus.PartiallyFilled:
                            baseBalance.UpdateWithTrade(doyenOrder.OrderId, baseQuantityChange);
                            quoteBalance.UpdateWithTrade(doyenOrder.OrderId, quoteQuantityChange);
                            break;
                        case CEOrderStatus.Filled:
                            baseBalance.UpdateWithTrade(doyenOrder.OrderId, baseQuantityChange);
                            quoteBalance.UpdateWithTrade(doyenOrder.OrderId, quoteQuantityChange);
                            break;
                        }
                }
            }
            UserOrderUpdatedEvent?.Invoke(doyenOrder);
        }

        private bool HandledSpecialCase(CEOrder order, DoyenOrder? existingOrder)
        {
            if(_client == null) throw new Exception("Client not initialized");
            if (existingOrder == null) throw new Exception("Existing order cannot be null");
            switch (_client.Exchange)
            {
                case CEExchangeType.Kraken:
                    if (order.Status == CEOrderStatus.Open && existingOrder.Status == CEOrderStatus.Opening)
                    {
                        existingOrder.Status = CEOrderStatus.Open;
                        existingOrder.OrderTime = DateTime.Now;
                        return true;
                    }
                    break;
            }
            return false;
        }

        internal async Task GetOpenOrders()
        {
            var data = await _client!.GetOpenOrdersAsync();
            var existingData = Orders.Values.ToList();
            foreach (var order in existingData)
            {
                if (!data.Any(x => x.ClientOrderId == order.OrderId) && order != null && order.OrderId != null)
                {
                    Orders.Remove(order.OrderId);
                    UserOrderUpdatedEvent?.Invoke(order);
                }
            }
            foreach (var order in data)
            {
                if(_client.OrderIdIsClientOrderId || order.ClientOrderId == null)
                {
                    order.ClientOrderId = order.OrderId;
                }
                order.TimeStamp = order.TimeStamp == DateTime.MinValue ? DateTime.UtcNow : order.TimeStamp;
                bool terminalStatus = order.IsInTerminalStatus;
                if (terminalStatus)
                {
                    order.CompleteTimeStamp = order.CompleteTimeStamp == null || order.CompleteTimeStamp == DateTime.MinValue ? DateTime.UtcNow : order.CompleteTimeStamp;
                }
                if (order.ClientOrderId == null) throw new Exception("Order ClientOrderId cannot be null");
                if (Orders.TryGetValue(order.ClientOrderId, out DoyenOrder? doyen))
                {
                    doyen.ExchangeType = _client.Configuration.Name;
                    doyen.Status = order.Status;
                    doyen.Size = order.Size;
                    doyen.Price = order.Price;
                    doyen.Filled = order.SizeFilled;
                    doyen.OrderTime = order.TimeStamp;
                    doyen.LastUpdateTime = order.TimeStamp;
                    doyen.TerminalStatus = terminalStatus;
                    doyen.LastTradeTime = (order.CompleteTimeStamp ?? DateTime.MinValue);
                    doyen.CompletedTime = (order.CompleteTimeStamp ?? DateTime.MinValue);
                    doyen.Value = order.Size * order.Price;
                    UserOrderUpdatedEvent?.Invoke(doyen);
                }
                else
                {
                    if(order.Symbol == null) throw new Exception("Order symbol cannot be null");
                    string symbol = await GetGlobalSymbol(order.Symbol);
                    doyen = new DoyenOrder()
                    {
                        Symbol = symbol,
                        ExchangeType = _client.Configuration.Name,
                        OrderId = order.OrderId,
                        Status = order.Status,
                        Size = order.Size,
                        Filled = order.SizeFilled,
                        OrderTime = order.TimeStamp,
                        LastUpdateTime = order.TimeStamp,
                        LastTradeTime = (order.CompleteTimeStamp ?? DateTime.MinValue),
                        CompletedTime = (order.CompleteTimeStamp ?? DateTime.MinValue),
                        TerminalStatus = terminalStatus,
                        OrderType = "Limit",
                        Side = order.Side == CEOrderSide.BuyOpen ? "Buy" : "Sell",
                        Price = order.Price,
                        Value = order.Size * order.Price
                    };
                    Orders.Add(order.ClientOrderId, doyen);
                    UserOrderUpdatedEvent?.Invoke(doyen);
                }
            }
        }

        internal async Task GetBalances()
        {
            if(_client == null) throw new Exception("Client not initialized");
            var balances = await _client.GetAvailableBalances();
            foreach (var balance in balances)
            {
                if (Balances.TryGetValue(balance.Key, out var existingBalance))
                {
                    existingBalance.Available = balance.Value;
                }
                else
                {
                    existingBalance = new DoyenBalance(this)
                    {
                        Account = Configuration.AccountName,
                        Exchange = _client.Configuration.Name.ToString(),
                        Symbol = balance.Key,
                        Available = balance.Value
                    };
                    Balances.Add(balance.Key, existingBalance);
                }
                AccountBalancesUpdatedEvent?.Invoke(existingBalance);
            }
        }

        internal async Task GetHistoricalOrdersAndTrades()
        {
            if (_client == null) throw new Exception("Client not initialized");
            List<CEOrder> orders;
            List<CETrade> trades;
            (orders, trades) = await _client.GetHistoricalOrdersAndTradesAsync();
            foreach(var trade in trades)
            {
                string symbol = await GetGlobalSymbol(trade.Symbol);
                var doyTrade = new DoyenTrade()
                {
                    Exchange = _client.Configuration.Name.ToStringInvariant(),
                    Timestamp = trade.Timestamp.LocalDateTime,
                    Symbol = symbol,
                    OrderId = trade.OrderId,
                    Price = trade.Price,
                    Size = trade.Size,
                    Side = trade.Side == CETradeSide.Buy ? "Buy" : "Sell",
                };
                if (!Trades.Contains(doyTrade))
                {
                    Trades.Add(doyTrade);
                    UserTradeReceivedEvent?.Invoke(doyTrade);
                }
            }
            foreach (var order in orders)
            {
                if(order.Symbol == null || order.OrderId == null)
                {
                    continue;
                }
                string symbol = await GetGlobalSymbol(order.Symbol);
                if (!Orders.TryGetValue(order.OrderId, out var doyOrder))
                {
                    doyOrder = new DoyenOrder()
                    {
                        OrderId = order.OrderId,
                        Symbol = symbol,
                        ExchangeType = order.Exchange,
                        Price = order.Price,
                        Size = order.Size,
                        Status = order.Status,
                        CompletedTime = order.CompleteTimeStamp ?? DateTime.MinValue,
                        Filled = order.SizeFilled,
                        TerminalStatus = order.IsInTerminalStatus,
                        LastUpdateTime = order.TimeStamp,
                        OrderTime = order.TimeStamp,
                        OrderType = order.Type.ToString(),
                        Side = order.Side == CEOrderSide.BuyOpen ? "Buy" : "Sell"
                    };
                    Orders.Add(doyOrder.OrderId, doyOrder);
                    UserOrderUpdatedEvent?.Invoke(doyOrder);
                }
            }
        }

        internal string GetWebsocketExchangeSymbol(string globalSymbol)
        {
            if (_client == null) throw new Exception("Client not initialized");
            if(_globalToExchangeWebSocketSymbols.TryGetValue(globalSymbol, out string? exchangeSymbol)) return exchangeSymbol;
            switch (_client.Exchange)
            {
                case CEExchangeType.Coinbase:
                    exchangeSymbol = globalSymbol;
                    break;
                case CEExchangeType.CryptoCom:
                    exchangeSymbol = globalSymbol.Replace('-','_');
                    break;
                case CEExchangeType.Kraken:
                    exchangeSymbol = globalSymbol.Replace('-', '/');
                    break;
                default:
                    exchangeSymbol = globalSymbol.Replace("-", "");
                    break;
            }
            _globalToExchangeWebSocketSymbols.TryAdd(globalSymbol, exchangeSymbol);
            return exchangeSymbol;
        }

        internal async Task<string> GetWebsocketGlobalSymbol(string exchangeSymbol)
        {
            if (_client == null) throw new Exception("Client not initialized");
            if(_exchangeToGlobalWebSocketSymbols.TryGetValue(exchangeSymbol, out string? globalSymbol)) return globalSymbol;
            switch (_client.Exchange)
            {
                case CEExchangeType.Coinbase:
                    globalSymbol = exchangeSymbol; // Coinbase uses the same symbol format
                    break;
                case CEExchangeType.CryptoCom:
                    globalSymbol = exchangeSymbol.Replace('_', '-');
                    break;
                case CEExchangeType.Kraken:
                    globalSymbol = exchangeSymbol.Replace('/', '-');
                    break;
                default:
                    globalSymbol = SymbolMappingHelper.GetValidatedSymbol(await _client.GetGlobalSymbolFromExchangeSymbol(exchangeSymbol));
                    break;
            }
            _exchangeToGlobalWebSocketSymbols.TryAdd(exchangeSymbol, globalSymbol);
            return globalSymbol;
        }

        internal async Task<string> GetExchangeSymbol(string globalSymbol)
        {
            if(_client == null) throw new Exception("Client not initialized");
            if(_globalToExchangeSymbols.TryGetValue(globalSymbol, out string? exchangeSymbol)) return exchangeSymbol;

            exchangeSymbol = await _client.GetExchangeSymbolFromGlobalSymbol(globalSymbol);

            if (exchangeSymbol == null) throw new Exception("Exchange symbol cannot be null");

            if(_globalToExchangeSymbols.TryAdd(globalSymbol, exchangeSymbol))
            {
                Trace.WriteLine($"Exchange symbol {exchangeSymbol} added for global symbol {globalSymbol}");
            }
            if(_exchangeToGlobalSymbols.TryAdd(exchangeSymbol, globalSymbol))
            {
                Trace.WriteLine($"Global symbol {globalSymbol} added for exchange symbol {exchangeSymbol}");
            }
            return exchangeSymbol;
        }

        internal async Task<string> GetGlobalSymbol(string exchangeSymbol)
        {
            if(_client == null) throw new Exception("Client not initialized");
            
            if (_exchangeToGlobalSymbols.TryGetValue(exchangeSymbol, out string? globalSymbol)) return globalSymbol;
            if (!IsGlobalSymbol(exchangeSymbol))
            {
                try
                {
                    globalSymbol = SymbolMappingHelper.GetValidatedSymbol(await _client.GetGlobalSymbolFromExchangeSymbol(exchangeSymbol));
                }
                catch (ArgumentException ex)
                {
                    if (ex.Message.Contains(exchangeSymbol))
                    {
                        globalSymbol = await GetWebsocketGlobalSymbol(exchangeSymbol);
                    }
                }
            }
            else
            {
                globalSymbol = exchangeSymbol;
            }

            if (globalSymbol == null) throw new Exception("Global symbol cannot be null");

            if (_globalToExchangeSymbols.TryAdd(globalSymbol, exchangeSymbol))
            {
                Trace.WriteLine($"Global symbol {globalSymbol} added for exchange symbol {exchangeSymbol}");
            }
            if (_exchangeToGlobalSymbols.TryAdd(exchangeSymbol, globalSymbol))
            {
                Trace.WriteLine($"Exchange symbol {exchangeSymbol} added for global symbol {globalSymbol}");
            }
            return globalSymbol;
        }

        private bool IsGlobalSymbol(string symbol)
        {
            return symbol.Contains('-');
        }

        internal async Task<CEOrder> SendOrder(DoyenOrder order, bool websocketOrder = false)
        {
            if (_client == null || order.Symbol == null) throw new Exception("Client not initialized");
            string exchangeSymbol = websocketOrder ? GetWebsocketExchangeSymbol(order.Symbol) :
                await GetExchangeSymbol(order.Symbol);
            CEOrderSide side = order.Side == "Buy" ? CEOrderSide.BuyOpen : CEOrderSide.SellClose;
            if (ConfigurationController.Instance.AppConfiguration.UsageDataCollection)
            {
                // Usage reporting must never block or fail order entry.
                var usage = new WebAPI.Shared.Models.Public.OrderSentRequest()
                {
                    Exchange = _client.Configuration.Name.ToStringInvariant(),
                    Symbol = order.Symbol,
                    Price = order.Price,
                    Quantity = order.Size,
                    Side = (int)side
                };
                _ = Task.Run(async () =>
                {
                    try { await AppController.Instance.CommunityApi.AddOrderSentAsync(usage); }
                    catch (Exception ex) { Log.Warning(ex, "Failed to report order usage data"); }
                });
            }
            return await _client.SendOrder(exchangeSymbol, side, order.Price, order.Size);
        }

        public void Dispose()
        {
            if (_publicWebSocket != null)
            {
                if (Configuration.OrderBookEnabled)
                {
                    _publicWebSocket.OrderBookUpdate -= _publicWebSocket_OrderBookUpdate;
                }
                if (Configuration.TimeSalesEnabled)
                {
                    _publicWebSocket.TradeUpdate -= _publicWebSocket_TradeUpdate;
                }
                if (Configuration.ChartingEnabled)
                {
                    _publicWebSocket.CandlestickUpdate -= _publicWebSocket_CandlestickUpdate;
                }
                _publicWebSocket.OnDisconnected -= _publicWebSocket_OnDisconnected;
            }
            if(_authenticatedWebSocket != null)
            {
                _authenticatedWebSocket.OnDisconnected -= _authenticatedWebSocket_OnDisconnected;
                _authenticatedWebSocket.OrderUpdate -= _authenticatedWebSocket_OnOrderUpdate;
                _authenticatedWebSocket.AccountBalanceUpdate -= _authenticatedWebSocket_AccountBalanceUpdate;
                _authenticatedWebSocket.TradeUpdate -= _authenticatedWebSocket_TradeUpdate;
            }
        }
    }
}
