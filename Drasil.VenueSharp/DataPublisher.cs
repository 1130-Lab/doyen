/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp.Utilities;
using NetMQ;
using NetMQ.Sockets;
using Serilog;

namespace Drasil.VenueSharp
{
    internal class DataPublisher(
        string publisherAddress,
        int publisherPort,
        string routerAddress,
        int routerPort,
        DrasilExchange exchange
    )
    {
        private static readonly ILogger _logger = Log.ForContext<DataPublisher>();

        private readonly PublisherSocket _publisherSocket = new PublisherSocket();
        private readonly RouterSocket _routerSocket = new RouterSocket();
        private readonly DrasilExchange _exchange = exchange;
        private readonly NetMQPoller _poller = new NetMQPoller();

        private readonly SemaphoreSlim _tradeLock = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _orderBookLock = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _candleLock = new SemaphoreSlim(1, 1);

        // Track active subscriptions per symbol (key: symbol, value: list of active subscription types)
        private readonly Dictionary<string, HashSet<SubscriptionType>> _activeSubscriptions = new();
        private readonly object _subscriptionLock = new();

        private readonly byte[] _candlestickMsgHeaderBytes = new MessageHeader()
        {
            MsgType = MessageType.Candlestick,
            MsgLength = CandlestickMsg.Size,
        }.ToBytes();
        private readonly byte[] _orderBookMsgHeaderBytes = new MessageHeader()
        {
            MsgType = MessageType.OrderBook,
            MsgLength = DepthOfBookMsg.Size,
        }.ToBytes();
        private readonly byte[] _tradeMsgHeaderBytes = new MessageHeader()
        {
            MsgType = MessageType.Trade,
            MsgLength = TradeMsg.Size,
        }.ToBytes();

        public void Start()
        {
            string dataPublisherAddress = $"tcp://{publisherAddress}:{publisherPort}";
            string dataRouterAddress = $"tcp://{routerAddress}:{routerPort}";
            _publisherSocket.Bind(dataPublisherAddress);
            _routerSocket.Bind(dataRouterAddress);
            _poller.Add(_routerSocket);
            _logger.Information("Data Publisher: {Address}", dataPublisherAddress);
            _logger.Information("Data Router: {Address}", dataRouterAddress);

            _exchange.CandlestickUpdateEvent += _exchange_CandlestickUpdateEvent;
            _exchange.OrderBookUpdateEvent += _exchange_OrderBookUpdateEvent;
            _exchange.TradeUpdateEvent += _exchange_TradeUpdateEvent;

            _routerSocket.ReceiveReady += _routerSocket_ReceiveReady;
            _poller.RunAsync();
        }

        private void _exchange_TradeUpdateEvent(uint instrumentId, byte[] trade)
        {
            _tradeLock.Wait();
            try
            {
                _publisherSocket
                    .SendMoreFrame(Globals.GetInstrumentIdBytes(instrumentId))
                    .SendMoreFrame(_tradeMsgHeaderBytes)
                    .SendFrame(trade);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Error publishing trade update for instrument {InstrumentId}",
                    instrumentId
                );
            }
            finally
            {
                _tradeLock.Release();
            }
        }

        private void _exchange_OrderBookUpdateEvent(uint instrumentId, byte[] book)
        {
            _orderBookLock.Wait();
            try
            {
                _publisherSocket
                    .SendMoreFrame(Globals.GetInstrumentIdBytes(instrumentId))
                    .SendMoreFrame(_orderBookMsgHeaderBytes)
                    .SendFrame(book);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Error publishing order book update for instrument {InstrumentId}",
                    instrumentId
                );
            }
            finally
            {
                _orderBookLock.Release();
            }
        }

        private void _exchange_CandlestickUpdateEvent(uint instrumentId, byte[] candle)
        {
            _candleLock.Wait();
            try
            {
                _publisherSocket
                    .SendMoreFrame(Globals.GetInstrumentIdBytes(instrumentId))
                    .SendMoreFrame(_candlestickMsgHeaderBytes)
                    .SendFrame(candle);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Error publishing candlestick update for instrument {InstrumentId}",
                    instrumentId
                );
            }
            finally
            {
                _candleLock.Release();
            }
        }

        public async Task StopAsync()
        {
            _poller.Stop();
            _poller.Dispose();
            _publisherSocket.Dispose();
            _routerSocket.Dispose();
        }

        private void _routerSocket_ReceiveReady(object? sender, NetMQSocketEventArgs e)
        {
            var msg = e.Socket.ReceiveMultipartMessage();
            if (msg != null)
            {
                MessageHeader header = MessageHeader.FromBytes(msg[1].Buffer);
                switch (header.MsgType)
                {
                    case MessageType.SubscribeSymbolRequest:
                        SubscribeSymbolRequestMsg subscribeRequest =
                            SubscribeSymbolRequestMsg.FromBytes(msg[2].Buffer);

                        if (!Globals.IsMatchingExchange(subscribeRequest.Exchange, _exchange))
                        {
                            return;
                        }

                        Log.Information(
                            "Received SubscribeSymbolRequest: Symbol={Symbol}, Exchange={Exchange}, SubscriptionCount={Count}",
                            subscribeRequest.Symbol,
                            subscribeRequest.Exchange,
                            subscribeRequest.SubscriptionCount
                        );

                        // Process each subscription type
                        var subscriptionResults = new byte[32];

                        lock (_subscriptionLock)
                        {
                            if (!_activeSubscriptions.ContainsKey(subscribeRequest.Symbol))
                            {
                                _activeSubscriptions[subscribeRequest.Symbol] =
                                    new HashSet<SubscriptionType>();
                            }
                        }

                        for (byte i = 0; i < subscribeRequest.SubscriptionCount && i < 32; i++)
                        {
                            var subType = subscribeRequest.Subscriptions[i];
                            subscriptionResults[i] = 0; // Success by default

                            try
                            {
                                switch (subType)
                                {
                                    case SubscriptionType.OrderBook:
                                        _ = Task.Factory.StartNew(async () =>
                                            await _exchange.SubscribeOrderBookAsync(
                                                subscribeRequest.Symbol
                                            )
                                        );
                                        lock (_subscriptionLock)
                                        {
                                            _activeSubscriptions[subscribeRequest.Symbol]
                                                .Add(subType);
                                        }
                                        Log.Information(
                                            "Subscribed to order book for {Symbol}",
                                            subscribeRequest.Symbol
                                        );
                                        break;

                                    case SubscriptionType.Trades:
                                        _ = Task.Factory.StartNew(async () =>
                                            await _exchange.SubscribeTradesAsync(
                                                subscribeRequest.Symbol
                                            )
                                        );
                                        lock (_subscriptionLock)
                                        {
                                            _activeSubscriptions[subscribeRequest.Symbol]
                                                .Add(subType);
                                        }
                                        Log.Information(
                                            "Subscribed to trades for {Symbol}",
                                            subscribeRequest.Symbol
                                        );
                                        break;

                                    case SubscriptionType.Candlesticks_OneMinute:
                                    case SubscriptionType.Candlesticks_FiveMinutes:
                                    case SubscriptionType.Candlesticks_FifteenMinutes:
                                    case SubscriptionType.Candlesticks_OneHour:
                                    case SubscriptionType.Candlesticks_FourHours:
                                    case SubscriptionType.Candlesticks_OneDay:
                                        int periodSeconds =
                                            TimeframeUtilities.GetSubscriptionPeriodSeconds(
                                                subType
                                            );
                                        _ = Task.Factory.StartNew(async () =>
                                            await _exchange.SubscribeCandlesAsync(
                                                subscribeRequest.Symbol,
                                                periodSeconds
                                            )
                                        );
                                        lock (_subscriptionLock)
                                        {
                                            _activeSubscriptions[subscribeRequest.Symbol]
                                                .Add(subType);
                                        }
                                        Log.Information(
                                            "Subscribed to {Period}s candlesticks for {Symbol}",
                                            periodSeconds,
                                            subscribeRequest.Symbol
                                        );
                                        break;

                                    default:
                                        Log.Warning("Unknown subscription type: {Type}", subType);
                                        subscriptionResults[i] = 1; // Unknown type
                                        break;
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Error(
                                    ex,
                                    "Failed to subscribe to {Type} for {Symbol}",
                                    subType,
                                    subscribeRequest.Symbol
                                );
                                subscriptionResults[i] = 2; // Subscription failed
                            }
                        }

                        SubscribeSymbolResponseMsg response = new SubscribeSymbolResponseMsg
                        {
                            Exchange = subscribeRequest.Exchange,
                            InstrumentType = InstrumentType.Cryptocurrency,
                            InstrumentId = Globals.GetInstrumentId(subscribeRequest.Symbol),
                            SubscriptionCount = subscribeRequest.SubscriptionCount,
                            SubscriptionResults = subscriptionResults,
                        };

                        MessageHeader responseHeader = new MessageHeader
                        {
                            MsgType = MessageType.SubscribeSymbolResponse,
                            MsgLength = SubscribeSymbolResponseMsg.Size,
                        };

                        Log.Information(
                            "Sending SubscribeSymbolResponse: Symbol={Symbol}, InstrumentId={InstrumentId}, Exchange={Exchange}",
                            subscribeRequest.Symbol,
                            response.InstrumentId,
                            response.Exchange
                        );

                        e.Socket.SendMoreFrame(msg[0].Buffer) // routing frame
                            .SendMoreFrame(responseHeader.ToBytes())
                            .SendFrame(response.ToBytes());
                        break;
                    case MessageType.UnsubscribeSymbolRequest:
                        UnsubscribeSymbolRequestMsg unsubscribeRequest =
                            UnsubscribeSymbolRequestMsg.FromBytes(msg[2].Buffer);

                        if (!Globals.IsMatchingExchange(unsubscribeRequest.Exchange, _exchange))
                        {
                            return;
                        }

                        string symbol = Globals.GetSymbol(unsubscribeRequest.InstrumentId);

                        Log.Information(
                            "Received UnsubscribeSymbolRequest: Symbol={Symbol}, InstrumentId={InstrumentId}",
                            symbol,
                            unsubscribeRequest.InstrumentId
                        );

                        // Get active subscriptions for this symbol
                        HashSet<SubscriptionType>? activeSubscriptions;
                        lock (_subscriptionLock)
                        {
                            if (!_activeSubscriptions.TryGetValue(symbol, out activeSubscriptions) && activeSubscriptions != null)
                            {
                                activeSubscriptions = new HashSet<SubscriptionType>();
                            }
                        }

                        // Unsubscribe from all active subscription types
                        var unsubscribeResults = new byte[32];
                        byte unsubCount = 0;

                        if (activeSubscriptions != null)
                        {
                            foreach (var subType in activeSubscriptions)
                            {
                                if (unsubCount >= 32)
                                    break;

                                unsubscribeResults[unsubCount] = 0; // Success by default

                                try
                                {
                                    switch (subType)
                                    {
                                        case SubscriptionType.OrderBook:
                                            _ = Task.Factory.StartNew(async () =>
                                                await _exchange.UnsubscribeOrderBookAsync(symbol)
                                            );
                                            Log.Information(
                                                "Unsubscribed from order book for {Symbol}",
                                                symbol
                                            );
                                            break;

                                        case SubscriptionType.Trades:
                                            _ = Task.Factory.StartNew(async () =>
                                                await _exchange.UnsubscribeTradesAsync(symbol)
                                            );
                                            Log.Information(
                                                "Unsubscribed from trades for {Symbol}",
                                                symbol
                                            );
                                            break;

                                        case SubscriptionType.Candlesticks_OneMinute:
                                        case SubscriptionType.Candlesticks_FiveMinutes:
                                        case SubscriptionType.Candlesticks_FifteenMinutes:
                                        case SubscriptionType.Candlesticks_OneHour:
                                        case SubscriptionType.Candlesticks_FourHours:
                                        case SubscriptionType.Candlesticks_OneDay:
                                            int periodSeconds =
                                                TimeframeUtilities.GetSubscriptionPeriodSeconds(
                                                    subType
                                                );
                                            _ = Task.Factory.StartNew(async () =>
                                                await _exchange.UnsubscribeCandlesAsync(
                                                    symbol,
                                                    periodSeconds
                                                )
                                            );
                                            Log.Information(
                                                "Unsubscribed from {Period}s candlesticks for {Symbol}",
                                                periodSeconds,
                                                symbol
                                            );
                                            break;

                                        default:
                                            Log.Warning(
                                                "Unknown subscription type during unsubscribe: {Type}",
                                                subType
                                            );
                                            unsubscribeResults[unsubCount] = 1; // Unknown type
                                            break;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Log.Error(
                                        ex,
                                        "Failed to unsubscribe from {Type} for {Symbol}",
                                        subType,
                                        symbol
                                    );
                                    unsubscribeResults[unsubCount] = 2; // Unsubscribe failed
                                }

                                unsubCount++;
                            }
                        }

                        // Clear the active subscriptions for this symbol
                        lock (_subscriptionLock)
                        {
                            _activeSubscriptions.Remove(symbol);
                        }

                        UnsubscribeSymbolResponseMsg unsubscribeResponse =
                            new UnsubscribeSymbolResponseMsg
                            {
                                SubscriptionCount = unsubCount,
                                SubscriptionResults = unsubscribeResults,
                            };

                        MessageHeader unsubscribeResponseHeader = new MessageHeader
                        {
                            MsgType = MessageType.UnsubscribeSymbolResponse,
                            MsgLength = UnsubscribeSymbolResponseMsg.Size,
                        };

                        Log.Information(
                            "Sending UnsubscribeSymbolResponse: Symbol={Symbol}, InstrumentId={InstrumentId}, UnsubscribedCount={Count}",
                            symbol,
                            unsubscribeRequest.InstrumentId,
                            unsubCount
                        );

                        e.Socket.SendMoreFrame(msg[0].Buffer) // routing frame
                            .SendMoreFrame(unsubscribeResponseHeader.ToBytes())
                            .SendFrame(unsubscribeResponse.ToBytes());
                        break;
                }
            }
        }
    }
}
