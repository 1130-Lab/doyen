/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Interfaces;
using CrossExchange.Doyen.Models;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Doyen.gRPC;
using Doyen.gRPC.Algorithms;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Scripting.Algorithms
{
    internal class DoyenAlgorithmExchange
    {
        public DoyenExchange? Exchange { get; set; }
        public bool SubscribedPublic { get; set; } = false;
        public bool SubscribedAuthenticated { get; set; } = false;
    }

    internal class DoyenAlgorithmManager : AlgorithmServer.AlgorithmServerBase, IAlgorithmManager, IAsyncDisposable
    {
        private readonly Dictionary<string, DoyenAlgorithm> _algorithms = new Dictionary<string, DoyenAlgorithm>();
        private readonly Dictionary<string, DoyenAlgorithmOrder> _algorithmOrders = new Dictionary<string, DoyenAlgorithmOrder>();
        private readonly Dictionary<string, HashSet<DoyenAlgorithm>> _depthOfBookListenersBySymbol = new Dictionary<string, HashSet<DoyenAlgorithm>>();
        private readonly Dictionary<string, HashSet<DoyenAlgorithm>> _tradesListenersBySymbol = new Dictionary<string, HashSet<DoyenAlgorithm>>();
        /// <summary>
        /// Stores a dictionry of symbols -> dictionary of period -> algo
        /// Index first by the symbol, then by the candlestick period. Every member of the set is a listener.
        /// </summary>
        private readonly Dictionary<string, Dictionary<CECandlestickTimeFrame, HashSet<DoyenAlgorithm>>> _candleListenersByPeriodBySymbol = new Dictionary<string, Dictionary<CECandlestickTimeFrame, HashSet<DoyenAlgorithm>>>();
        private Dictionary<CEExchangeType, DoyenAlgorithmExchange> _exchanges = new Dictionary<CEExchangeType, DoyenAlgorithmExchange>();
        private WebApplication? _server;
        private GrpcChannel? _clientChannel;
        private AlgorithmServer.AlgorithmServerClient? _client;
        public IReadOnlyCollection<string>? IgnoreList { get; private set; }

        private readonly string _serverAddress;
        private readonly string _clientAddress;

        public DoyenAlgorithmManager(string serverAddress, string clientAddress)
        {
            _serverAddress = serverAddress ?? throw new ArgumentNullException(nameof(serverAddress));
            _clientAddress = clientAddress ?? throw new ArgumentNullException(nameof(clientAddress));
        }

        public async Task Initialize(IEnumerable<Models.DoyenExchange> exchanges, List<string> ignoreList)
        {
            AccountsController.Instance.AccountUpdatedEvent += Instance_AccountUpdatedEvent;
            IgnoreList = new ReadOnlyCollection<string>(ignoreList);
            // Configure the channel with a retry policy
            var options = new GrpcChannelOptions
            {
                MaxRetryAttempts = 3,
                MaxReceiveMessageSize = null // No limit
            };
            Uri serverUri = new Uri(_clientAddress);
            _server = await GrpcServerHost.StartAsync(this, serverUri.Host, serverUri.Port);
            _clientChannel = GrpcChannel.ForAddress(_serverAddress, options);
            _client = new AlgorithmServer.AlgorithmServerClient(_clientChannel);
            foreach (var exchange in exchanges)
            {
                AddExchange(exchange);
            }
        }

        private void Instance_AccountUpdatedEvent()
        {
            foreach(var account in AccountsController.Instance.Accounts)
            {
                if (account.Value.ExchangeClient is Models.DoyenExchange exchange)
                {
                    AddExchange(exchange);
                }
            }
        }

        private void AddExchange(DoyenExchange exchange)
        {
            if (exchange.Client == null)
            {
                return;
            }
            if (exchange.PublicWebSocket == null && exchange.AuthenticatedWebSocket == null)
            {
                throw new InvalidOperationException($"Exchange {exchange.Client.Exchange} does not have a valid WebSocket client.");
            }
            if(!_exchanges.TryGetValue(exchange.Configuration.Exchange, out var existingExchange))
            { 
                existingExchange = new DoyenAlgorithmExchange() { Exchange = exchange };
                _exchanges.Add(exchange.Configuration.Exchange, existingExchange);
            }
            if (exchange.HasCredentials && exchange.AuthenticatedWebSocket != null)
            {
                if (!existingExchange.SubscribedAuthenticated)
                {
                    exchange.AuthenticatedWebSocket.OrderUpdate += OrderStatusUpdate;
                    existingExchange.SubscribedAuthenticated = true;
                }
            }
            else
            {
                existingExchange.SubscribedAuthenticated = false;
            }
            if (exchange.PublicWebSocket != null)
            {
                if (!existingExchange.SubscribedPublic)
                {
                    exchange.PublicWebSocket.OnConnected += DataSocket_OnConnected;
                    exchange.PublicWebSocket.OnDisconnected += DataSocket_OnDisconnected;
                    exchange.PublicWebSocket.OrderBookUpdate += OrderBookUpdateEvent;
                    exchange.PublicWebSocket.TradeUpdate += TradeUpdateEvent;
                    exchange.PublicWebSocket.CandlestickUpdate += CandleUpdateEvent;
                    existingExchange.SubscribedPublic = true;
                }
            }
            else
            {
                existingExchange.SubscribedPublic = false;
            }
        }

        private void OrderStatusUpdate(CEOrder order)
        {
            if(order.OrderId == null || string.IsNullOrWhiteSpace(order.OrderId))
            {
                throw new ArgumentException("Order ID cannot be null or empty.", nameof(order.OrderId));
            }
            if (!_algorithmOrders.TryGetValue(order.OrderId, out DoyenAlgorithmOrder? algoOrder))
            {
                Console.WriteLine($"Order {order.OrderId} not found in algorithm orders.");
                return;
            }
            var updateOrderStatus = new OrderStatusUpdateMessage()
            {
                AlgoId = algoOrder.Algorithm.Id,
                Exchange = Converters.CeExchanges[order.Exchange],
                OrderId = order.OrderId,
                FilledQuantity = (double)order.SizeFilled,
                RemainingQuantity = (double)(algoOrder.Order.Size - order.SizeFilled),
                Status = Converters.GrpcOrderStatuses[order.Status],
                Timestamp = Timestamp.FromDateTime(order.TimeStamp.ToUniversalTime())
            };
            OrderStatusUpdateAck ack = new OrderStatusUpdateAck()
            {
                AlgoId = updateOrderStatus.AlgoId,
                MessageId = updateOrderStatus.MessageId,
            };
            try
            {
                if (_client == null)
                {
                    throw new InvalidOperationException("gRPC client is not initialized.");
                }
                ack = _client.OrderStatusUpdate(updateOrderStatus);
                algoOrder.Order.Status = order.Status;
                algoOrder.Order.Filled = order.SizeFilled;
                algoOrder.Order.LastUpdateTime = order.TimeStamp.ToUniversalTime();
                if (order.IsInTerminalStatus)
                {
                    algoOrder.Order.TerminalStatus = true;
                    algoOrder.Order.CompletedTime = order.TimeStamp.ToUniversalTime();
                    _algorithmOrders.Remove(order.OrderId);
                }
            }
            finally
            {
                algoOrder.Algorithm.OnUpdateOrder(algoOrder.Order, updateOrderStatus, ack);
            }
        }

        public async Task<InitializeAlgorithmResponse> InitializeAlgorithm(string name, InitializeAlgorithmRequest request, DoyenAlgorithm algo)
        {
            if (_client == null)
            {
                throw new InvalidOperationException("gRPC client is not initialized.");
            }
            var response = await _client.InitializeAlgorithmAsync(request);
            if(response.Success)
            {
                algo.Create(name, response); // Constructor initializes algo
                _algorithms.Add(response.AlgoId, algo);
            }
            else
            {
                response.Reason = $"{name} failed to initialize: {response.Reason}";
            }
            return response;
        }

        public override async Task<SymbolDataResponse> SubscribeSymbol(SymbolDataRequest request, ServerCallContext context)
        {
            bool success = false;
            string reason = string.Empty;
            if (string.IsNullOrWhiteSpace(request.Symbol))
            {
                throw new ArgumentException("Symbol cannot be null or empty.", nameof(request.Symbol));
            }
            CEExchangeType exchangeType = Converters.GrpcExchanges[request.Exchange];
            if (_algorithms.TryGetValue(request.AlgoId, out DoyenAlgorithm? algo) && _exchanges.TryGetValue(exchangeType, out var exchange) && exchange != null && exchange.Exchange != null && exchange.Exchange.Client != null)
            {
                if (exchange == null)
                {
                    throw new InvalidOperationException("Data socket is not initialized.");
                }

                if (exchange.Exchange.PublicWebSocket!.State != CEWebSocketState.Connected)
                {
                    await exchange.Exchange.PublicWebSocket.ConnectAsync();
                    await exchange.Exchange.PublicWebSocket.StartAsync();
                }

                algo.SetupDataSubscription(request);

                if (algo.ListenCandles)
                {
                    CECandlestickTimeFrame ceTimeframe = Converters.GrpcTimeframes[request.CandlesTimeframe];
                    int timeframeSeconds = GetTimeFrameSeconds(ceTimeframe);
                    if (request.GetHistorical)
                    {
                        await exchange.Exchange.Client.GetCandlestickDataAsync(request.Symbol, timeframeSeconds)
                            .ContinueWith(task =>
                            {
                                if (task.IsCompletedSuccessfully && task.Result != null)
                                {
                                    foreach (var candle in task.Result)
                                    {
                                        CandleUpdate(candle, true);
                                    }
                                }
                            });
                    }
                    bool requiresSubscription = false;
                    if (_candleListenersByPeriodBySymbol.TryGetValue(request.Symbol, out var candleSymbolListeners))
                    {
                        if (candleSymbolListeners.TryGetValue(ceTimeframe, out HashSet<DoyenAlgorithm>? algos) && algos != null)
                        {
                            algos.Add(algo);
                        }
                        else
                        {
                            algos = new HashSet<DoyenAlgorithm>() { algo };
                            candleSymbolListeners.Add(ceTimeframe, algos);
                            requiresSubscription = true;
                        }
                    }
                    else
                    {
                        _candleListenersByPeriodBySymbol.Add(request.Symbol, new Dictionary<CECandlestickTimeFrame, HashSet<DoyenAlgorithm>>()
                        {
                            { ceTimeframe, new HashSet<DoyenAlgorithm>() { algo } }
                        });
                        requiresSubscription = true;
                    }
                    if (requiresSubscription)
                    {
                        exchange.Exchange.CandlestickUpdateEvent += Exchange_CandlestickUpdateEvent;
                        await exchange.Exchange.SubscribeCandlesAsync(request.Symbol, timeframeSeconds);
                    }
                }
                if (algo.ListenTrades)
                {
                    if (request.GetHistorical)
                    {
                        await exchange.Exchange.Client.GetTimeAndSales(request.Symbol)
                            .ContinueWith(task =>
                            {

                                if (task.IsCompletedSuccessfully && task.Result != null)
                                {
                                    foreach (var trade in task.Result)
                                    {
                                        TradeUpdate(trade, true);
                                    }
                                 }
                            });
                    }
                    if (_tradesListenersBySymbol.TryGetValue(request.Symbol, out HashSet<DoyenAlgorithm>? algos) && algos != null)
                    {
                        algos.Add(algo);
                    }
                    else
                    {
                        algos = new HashSet<DoyenAlgorithm>() { algo };
                        _tradesListenersBySymbol.Add(request.Symbol, algos);
                        exchange.Exchange.RawTradeUpdateEvent += Exchange_TradeUpdateEvent;
                        await exchange.Exchange.SubscribeTradesAsync(request.Symbol);
                    }
                }
                if (algo.ListenDepthOfBook)
                {
                    if (_depthOfBookListenersBySymbol.TryGetValue(request.Symbol, out HashSet<DoyenAlgorithm>? algos) && algos != null)
                    {
                        algos.Add(algo);
                    }
                    else
                    {
                        _depthOfBookListenersBySymbol.Add(request.Symbol, new HashSet<DoyenAlgorithm>() { algo });
                        exchange.Exchange.OrderBookUpdateEvent += Exchange_OrderBookUpdateEvent;
                        await exchange.Exchange.SubscribeOrderBookAsync(request.Symbol);
                    }
                }

                algo.Subscriptions += $"{(string.IsNullOrWhiteSpace(algo.Subscriptions) ? string.Empty : ", ")}{request.Exchange}:{request.Symbol}" +
                    // (B:Y,T:Y,C:Y) => Book Yes, Trades Yes, Candles Yes
                    $"({(algo.ListenDepthOfBook ? "B" : "")}{(algo.ListenTrades ? "T" : "")}{(algo.ListenCandles ? "C" : "")}";
                success = true;
            }
            else
            {
                reason = $"{request.AlgoId} is not initialized.";
            }
            var response = new SymbolDataResponse
            {
                Success = success,
                AlgoId = request.AlgoId,
                Symbol = request.Symbol,
                Reason = reason
            };
            if (algo != null)
            {
                algo.DataSubscriptionCompleted(request, response);
            }
            return response;
        }

        private void Exchange_CandlestickUpdateEvent(CECandlestick candle)
        {
            if (candle.Symbol == null) return;
            if(_candleListenersByPeriodBySymbol.TryGetValue(candle.Symbol, out var timeframeListeners))
            {
                if(timeframeListeners.TryGetValue(candle.Timeframe, out var algos))
                {
                    foreach (var algo in algos)
                    {
                        List<AlgoCandlestickMessage>? update = algo.GetUpdatedCandlestickMessages(candle);
                        if (update != null && update.Any())
                        {
                            foreach (var message in update)
                            {
                                message.Message.Candlestick.Historical = false; // Historical is false for real-time updates
                                if (_client == null)
                                {
                                    throw new InvalidOperationException("gRPC client is not initialized.");
                                }
                                _client.CandlestickData(message.Message);
                            }
                        }
                    }
                }
            }
        }

        private void Exchange_TradeUpdateEvent(CETrade trade)
        {
            if(_tradesListenersBySymbol.TryGetValue(trade.Symbol, out var algos))
            {
                foreach (var algo in algos)
                {
                    TradeMessage? update = algo.GetUpdatedTradeMessage(trade);
                    if (update != null)
                    {
                        update.Historical = false; // Historical is false for real-time updates
                        if(_client == null)
                        {
                            throw new InvalidOperationException("gRPC client is not initialized.");
                        }
                        _client.TradeData(update);
                    }
                }
            }
        }

        private void Exchange_OrderBookUpdateEvent(CEBook book)
        {
            if (book == null || string.IsNullOrWhiteSpace(book.Symbol))
            {
                throw new ArgumentNullException(nameof(book), "Order book cannot be null or have an empty symbol.");
            }
            if (_depthOfBookListenersBySymbol.TryGetValue(book.Symbol, out var algos))
            {
                foreach (var algo in algos)
                {
                    List<AlgoDepthOfBookMessage>? update = algo.GetUpdatedDepthOfBookMessages(book);
                    if (update != null && update.Any())
                    {
                        foreach (AlgoDepthOfBookMessage message in update)
                        {
                            message.Message.Historical = false; // Historical is false for real-time updates
                            if(_client == null)
                            {
                                throw new InvalidOperationException("gRPC client is not initialized.");
                            }
                            _client.DepthOfBookData(message.Message);
                        }
                    }
                }
            }
        }

        public async Task<StartAlgorithmResponse> StartAlgorithm(StartAlgorithmRequest request)
        {
            if(_algorithms.TryGetValue(request.AlgoId, out DoyenAlgorithm? algo) && algo != null)
            {
                if (_client == null)
                {
                    throw new InvalidOperationException("gRPC client is not initialized.");
                }
                var response = await _client.StartAlgorithmAsync(request);
                if(response.Success)
                {
                    if(algo.Start(response).Success)
                    {
                        algo.Settings = request.OptionsJsonDataResponse;
                    }
                }
                return response;
            }
            return new StartAlgorithmResponse()
            {
                Success = false,
                Reason = $"{request.AlgoId} is not initialized"
            };
        }

        public async Task<PauseAlgorithmResponse> PauseAlgorithm(PauseAlgorithmRequest request)
        {
            if (_algorithms.TryGetValue(request.AlgoId, out DoyenAlgorithm? algo) && algo != null)
            {
                if (_client == null)
                {
                    throw new InvalidOperationException("gRPC client is not initialized.");
                }
                var response = await _client.PauseAlgorithmAsync(request);
                if (response.Success)
                {
                    algo.Pause(response);
                }
                return response;
            }
            return new PauseAlgorithmResponse()
            {
                Success = false,
                Reason = $"{request.AlgoId} is not initialized"
            };
        }

        public async Task<ResumeAlgorithmResponse> ResumeAlgorithm(ResumeAlgorithmRequest request)
        {
            if (_algorithms.TryGetValue(request.AlgoId, out DoyenAlgorithm? algo) && algo != null)
            {
                if (_client == null)
                {
                    throw new InvalidOperationException("gRPC client is not initialized.");
                }
                var response = await _client.ResumeAlgorithmAsync(request);
                if (response.Success)
                {
                    algo.Resume(response);
                }
                return response;
            }
            return new ResumeAlgorithmResponse()
            {
                Success = false,
                Reason = $"{request.AlgoId} is not initialized"
            };
        }

        public async Task<StopAlgorithmResponse> StopAlgorithm(StopAlgorithmRequest request)
        {
            if (_algorithms.TryGetValue(request.AlgoId, out DoyenAlgorithm? algo) && algo != null)
            {
                RemoveAlgoFromTables(algo);
                _algorithms.Remove(request.AlgoId);

                if (_client == null)
                {
                    throw new InvalidOperationException("gRPC client is not initialized.");
                }

                var response = await _client.StopAlgorithmAsync(request);
                if (response.Success)
                {
                    algo.Stop(response);
                }
                return response;
            }
            return new StopAlgorithmResponse()
            {
                Success = false,
                Reason = $"{request.AlgoId} is not initialized"
            };
        }

        public async Task<ListAvailableAlgorithmsResponse> GetAlgorithms(ListAvailableAlgorithmsRequest request)
        {
            if (_client == null)
            {
                throw new InvalidOperationException("gRPC client is not initialized.");
            }
            var response = await _client.ListAvailableAlgorithmsAsync(request);
            return response;
        }

        private void RemoveAlgoFromTables(DoyenAlgorithm algo)
        {
            foreach(var symbol in algo.CandlestickMessages.SelectMany(t => t.Value.Select(k => k.Message.Symbol)))
            {
                if (_candleListenersByPeriodBySymbol.TryGetValue(symbol, out var timeframes))
                {
                    foreach (var timeframe in timeframes)
                    {
                        timeframe.Value.Remove(algo);
                        if (timeframe.Value.Count == 0)
                        {
                            timeframes.Remove(timeframe.Key);
                        }
                    }
                    if (timeframes.Count == 0)
                    {
                        _candleListenersByPeriodBySymbol.Remove(symbol);
                    }
                }
            }
            foreach(var symbol in algo.TradeMessages.Select(k => k.Value.Symbol))
            {
                if (_tradesListenersBySymbol.TryGetValue(symbol, out var algos))
                {
                    algos.Remove(algo);
                    if (algos.Count == 0)
                    {
                        _tradesListenersBySymbol.Remove(symbol);
                    }
                }
            }

            foreach (var symbol in algo.DepthOfBookMessages.SelectMany(k => k.Value.Select(t => t.Message.Symbol)))
            {
                if (_depthOfBookListenersBySymbol.TryGetValue(symbol, out var algos))
                {
                    algos.Remove(algo);
                    if (algos.Count == 0)
                    {
                        _depthOfBookListenersBySymbol.Remove(symbol);
                    }
                }
            }
        }

        private void OrderBookUpdateEvent(CEBook book)
        {
            if (book == null || string.IsNullOrWhiteSpace(book.Symbol))
            {
                throw new ArgumentNullException(nameof(book), "Order book cannot be null or have an empty symbol.");
            }
            OrderBookUpdate(book);
        }

        private void OrderBookUpdate(CEBook book, bool historical = false)
        {
            if (book.Symbol == null || string.IsNullOrWhiteSpace(book.Symbol))
            {
                throw new ArgumentNullException(nameof(book.Symbol), "Order book symbol cannot be null or empty.");
            }
            if (_depthOfBookListenersBySymbol.TryGetValue(book.Symbol, out var algos))
            {
                if (_client == null)
                {
                    throw new InvalidOperationException("gRPC client is not initialized.");
                }
                foreach (var algo in algos)
                {
                    List<AlgoDepthOfBookMessage>? update = algo.GetUpdatedDepthOfBookMessages(book);
                    if (update != null && update.Any())
                    {
                        foreach (AlgoDepthOfBookMessage message in update)
                        {
                            message.Message.Historical = historical;
                            _client.DepthOfBookData(message.Message);
                        }
                    }
                }
            }
        }

        private void TradeUpdateEvent(CETrade trade)
        {
            TradeUpdate(trade);
        }

        private void TradeUpdate(CETrade trade, bool historical = false)
        {
            if (_client == null)
            {
                throw new InvalidOperationException("gRPC client is not initialized.");
            }
            if (_tradesListenersBySymbol.TryGetValue(trade.Symbol, out var algos))
            {
                foreach (var algo in algos)
                {
                    {
                        TradeMessage? update = algo.GetUpdatedTradeMessage(trade);
                        if (update != null)
                        {
                            update.Historical = historical;
                            _client.TradeData(update);
                        }
                    }
                }
            }
        }

        private void CandleUpdateEvent(CECandlestick candle)
        {
            if (candle == null || string.IsNullOrWhiteSpace(candle.Symbol))
            {
                throw new ArgumentNullException(nameof(candle), "Candlestick cannot be null or have an empty symbol.");
            }
            CandleUpdate(candle);
        }

        private void CandleUpdate(CECandlestick candle, bool historical = false)
        {
            if (candle.Symbol == null || string.IsNullOrWhiteSpace(candle.Symbol))
            {
                throw new ArgumentNullException(nameof(candle.Symbol), "Candlestick symbol cannot be null or empty.");
            }
            if (_client == null)
            {
                throw new InvalidOperationException("gRPC client is not initialized.");
            }
            if (_candleListenersByPeriodBySymbol.TryGetValue(candle.Symbol, out var timeframes))
            {
                if (timeframes.TryGetValue(candle.Timeframe, out var algos))
                {
                    foreach (var algo in algos)
                    {
                        List<AlgoCandlestickMessage>? update = algo.GetUpdatedCandlestickMessages(candle);
                        if (update != null && update.Any())
                        {
                            foreach (var message in update)
                            {
                                message.Message.Candlestick.Historical = historical;
                                _client.CandlestickData(message.Message);
                            }
                        }
                    }
                }
            }
        }

        // The script ALWAYS sends this data to us.
        public override async Task<SendOrderResponse> SendOrder(SendOrderRequest request, ServerCallContext context)
        {
            SendOrderResponse response = new SendOrderResponse
            {
                AlgoId = request.AlgoId,
                MessageId = request.MessageId,
                Result = SendOrderResultCode.OrderResultUnknownError
            };
            if (_exchanges.TryGetValue(Converters.GrpcExchanges[request.Exchange], out var exchange) && exchange != null && exchange.Exchange != null)
            {
                if (!_algorithms.TryGetValue(request.AlgoId, out var algo))
                {
                    response.Reason = $"{request.AlgoId} is not initialized.";
                    return response;
                }
                else if(algo.State != AlgoState.Running)
                {
                    response.Reason = $"{request.AlgoId} is {algo.State}.";
                    return response;
                }
                var order = new DoyenOrder()
                {
                    Symbol = request.Symbol,
                    OrderType = request.OrderType == OrderType.Limit ? "Limit" : "Limit",
                    Side = request.OrderSide == OrderSide.BuyOpen ? "Buy" : "Sell",
                    Price = (decimal)request.Price,
                    Size = (decimal)request.Quantity,
                    Value = (decimal)(request.Price * request.Quantity),
                    OrderTime = DateTime.UtcNow,
                    ExchangeType = Converters.GrpcExchanges[request.Exchange]
                };
                try
                {
                    var result = await exchange.Exchange.SendOrder(order, true);
                    if (result.Status == CEOrderStatus.Opening || result.Status == CEOrderStatus.Open)
                    {
                        order.OrderId = result.OrderId;
                        if (order.OrderId != null)
                        {
                            var algoOrder = new DoyenAlgorithmOrder() { Algorithm = algo, Exchange = order.ExchangeType, Order = order };
                            _algorithmOrders.Add(order.OrderId, algoOrder);
                            response.Result = SendOrderResultCode.OrderResultSuccess;
                            response.AlgoId = request.AlgoId;
                            response.OrderId = order.OrderId;
                            response.MessageId = request.MessageId;
                        }
                    }
                    else
                    {
                        order.Status = result.Status;
                        order.TerminalStatus = true; // If the order is not open, it is terminal.
                        response.Result = SendOrderResultCode.OrderResultExchangeRejected;
                        response.Reason = $"{response.AlgoId} failed to send order.";
                    }
                }
                catch (Exception ex)
                {
                    order.Status = CEOrderStatus.Rejected;
                    order.TerminalStatus = true;
                    response.Result = SendOrderResultCode.OrderResultUnknownError;
                    response.AlgoId = request.AlgoId;
                    response.Reason = $"{response.AlgoId} failed to send order: {ex.Message}";
                }
                algo.OnSendOrder(order, request, response);
                return response;
            }
            else
            {
                response.Reason = $"Exchange {request.Exchange} not found.";
                return response;
            }
        }

        public override async Task<CancelOrderResponse> CancelOrder(CancelOrderRequest request, ServerCallContext context)
        {
            CancelOrderResponse response = new CancelOrderResponse
            {
                AlgoId = request.AlgoId,
                OrderId = request.OrderId,
                Result = CancelOrderResultCode.CancelOrderResultUnknownError
            };

            if (_algorithmOrders.TryGetValue(request.OrderId, out var algoOrder))
            {
                if (_exchanges.TryGetValue(algoOrder.Exchange, out var exchange) && exchange != null && exchange.Exchange != null)
                {
                    try
                    {
                        await exchange.Exchange.CancelOrder(algoOrder.Order);

                        response.Result = CancelOrderResultCode.CancelOrderResultSuccess;
                        response.AlgoId = request.AlgoId;
                        return response;
                    }
                    finally
                    {
                        algoOrder.Algorithm.OnCancelOrder(algoOrder.Order, request, response);
                    }
                }
                else
                {
                    response.Result = CancelOrderResultCode.CancelOrderResultOrderNotFound;
                    response.Reason = $"Exchange {algoOrder.Exchange} not found.";
                    return response;
                }
            }
            else
            {
                response.Result = CancelOrderResultCode.CancelOrderResultOrderNotFound;
                response.Reason = $"Order {request.OrderId} not found.";
                return response;
            }
        }

        // We SOMETIMES handle this operation. If an algo needs a dead-stop, we can handle this and cease all data transfer. 
        public override Task<StopAlgorithmResponse> StopAlgorithm(StopAlgorithmRequest request, ServerCallContext context)
        {
            return Task.FromResult(new StopAlgorithmResponse { AlgoId = request.AlgoId, Success = true });
        }

        private int GetTimeFrameSeconds(CECandlestickTimeFrame timeframe)
        {
            try
            {
                return timeframe switch
                {
                    CECandlestickTimeFrame.OneMinute => 60,
                    CECandlestickTimeFrame.FiveMinutes => 300,
                    CECandlestickTimeFrame.FifteenMinutes => 900,
                    CECandlestickTimeFrame.OneHour => 3600,
                    CECandlestickTimeFrame.FourHours => 14400,
                    CECandlestickTimeFrame.OneDay => 86400,
                    _ => throw new ArgumentOutOfRangeException(nameof(timeframe), $"Unsupported timeframe: {timeframe}")
                };
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error getting timeframe seconds for {Timeframe}", timeframe);
                throw;
            }
        }

        private void DataSocket_OnConnected(ICEWebSocket obj)
        {
            Log.Information("WebSocket connected to {Exchange} ({Name})", obj.Exchange, obj.Name);
        }

        private void DataSocket_OnDisconnected(ICEWebSocket obj)
        {
            Log.Warning("WebSocket disconnected from {Exchange} ({Name})", obj.Exchange, obj.Name);
        }

        public async ValueTask DisposeAsync()
        {
            if (_server != null)
            {
                await _server.DisposeAsync();
            }
            if (_clientChannel != null)
            {
                await _clientChannel.ShutdownAsync();
            }
            foreach (var exchange in _exchanges)
            {
                if(exchange.Value == null || exchange.Value.Exchange == null)
                {
                    continue;
                }
                if (exchange.Value.SubscribedPublic && exchange.Value.Exchange.PublicWebSocket != null)
                {
                    exchange.Value.Exchange.PublicWebSocket.OnConnected -= DataSocket_OnConnected;
                    exchange.Value.Exchange.PublicWebSocket.OnDisconnected -= DataSocket_OnDisconnected;
                    exchange.Value.Exchange.PublicWebSocket.OrderBookUpdate -= OrderBookUpdateEvent;
                    exchange.Value.Exchange.PublicWebSocket.TradeUpdate -= TradeUpdateEvent;
                    exchange.Value.Exchange.PublicWebSocket.CandlestickUpdate -= CandleUpdateEvent;
                }
                if (exchange.Value.SubscribedAuthenticated && exchange.Value.Exchange.AuthenticatedWebSocket != null)
                {
                    exchange.Value.Exchange.AuthenticatedWebSocket.OrderUpdate -= OrderStatusUpdate;
                }
            }
            _algorithms.Clear();
            _algorithmOrders.Clear();
            _depthOfBookListenersBySymbol.Clear();
            _tradesListenersBySymbol.Clear();
            _candleListenersByPeriodBySymbol.Clear();
            _exchanges.Clear();
            _server = null;
            _clientChannel = null;
            _client = null;
        }
    }
}
