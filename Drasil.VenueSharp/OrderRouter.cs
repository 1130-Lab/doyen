/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Collections.Concurrent;
using CrossExchange.Models;
using Drasil.VenueSharp.Messages;
using NetMQ;
using NetMQ.Sockets;
using Serilog;

namespace Drasil.VenueSharp
{
    public class OrderRouter(
        string routerAddress,
        int routerPort,
        string publisherAddress,
        int publisherPort,
        DrasilExchange exchange
    )
    {
        private ulong _lastSessionId = 0;
        private ulong _lastOrderId = 0;

        // Session management
        private readonly byte[] _publicBroadcastSessionId = new byte[8];
        private readonly Dictionary<ulong, ulong> _sessionSeqIds = new Dictionary<ulong, ulong>();
        private readonly Dictionary<ulong, HashSet<ulong>> _sessionOrders =
            new Dictionary<ulong, HashSet<ulong>>();
        private readonly Dictionary<ulong, byte[]> _sessionIdToBytesTable =
            new Dictionary<ulong, byte[]>();
        private readonly SemaphoreSlim _sessionIdBytesLock = new SemaphoreSlim(1, 1);

        // Order ID mapping (bidirectional for efficient lookups)
        private readonly Dictionary<string, ulong> _ceToDrasilOrderIdMap =
            new Dictionary<string, ulong>();
        private readonly Dictionary<ulong, string> _drasilToCeOrderIdMap =
            new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, ulong> _drasilOrderToSessionMap =
            new Dictionary<ulong, ulong>();

        // Order state tracking (reusing DrasilOrder objects)
        private readonly Dictionary<ulong, OrderMsg> _activeOrders =
            new Dictionary<ulong, OrderMsg>();

        // Message processing
        private readonly BlockingCollection<NetMQMessage> _messageQueue =
            new BlockingCollection<NetMQMessage>();
        private CancellationTokenSource? _processingCts;
        private Task? _processingTask;

        private readonly PublisherSocket _publisherSocket = new PublisherSocket();
        private readonly RouterSocket _routerSocket = new RouterSocket();
        private readonly DrasilExchange _exchange = exchange;

        private readonly NetMQPoller _poller = new NetMQPoller();

        private readonly byte[] _orderUpdateHeader = new MessageHeader
        {
            MsgType = MessageType.OrderUpdate,
            MsgLength = OrderMsg.Size,
        }.ToBytes();

        private readonly byte[] _accountBalanceHeader = new MessageHeader
        {
            MsgType = MessageType.BalanceUpdate,
            MsgLength = BalanceUpdateMsg.Size,
        }.ToBytes();

        private readonly byte[] _startSessionResponseHeader = new MessageHeader
        {
            MsgType = MessageType.StartSessionResponse,
            MsgLength = StartSessionResponseMsg.Size,
        }.ToBytes();

        private readonly byte[] _sendOrderResponseHeader = new MessageHeader
        {
            MsgType = MessageType.SendOrderResponse,
            MsgLength = SendOrderResponseMsg.Size,
        }.ToBytes();

        private readonly byte[] _cancelOrderResponseHeader = new MessageHeader
        {
            MsgType = MessageType.CancelOrderResponse,
            MsgLength = CancelOrderResponseMsg.Size,
        }.ToBytes();

        private readonly byte[] _cancelAllOrdersResponseHeader = new MessageHeader
        {
            MsgType = MessageType.CancelAllOrdersResponse,
            MsgLength = CancelAllOrdersResponseMsg.Size,
        }.ToBytes();

        public void Start()
        {
            string orderPublisherAddress = $"tcp://{publisherAddress}:{publisherPort}";
            string orderRouterAddress = $"tcp://{routerAddress}:{routerPort}";
            _publisherSocket.Bind(orderPublisherAddress);
            _routerSocket.Bind(orderRouterAddress);
            _poller.Add(_routerSocket);
            _routerSocket.ReceiveReady += _routerSocket_ReceiveReady;
            _exchange.UserOrderUpdatedEvent += _exchange_UserOrderUpdatedEvent;
            _exchange.AccountBalancesUpdatedEvent += _exchange_AccountBalancesUpdatedEvent1;
            Log.Information("Order Publisher: {Address}", orderPublisherAddress);
            Log.Information("Order Router: {Address}", orderRouterAddress);

            // Start message processing task
            _processingCts = new CancellationTokenSource();
            _processingTask = Task.Run(() => ProcessMessages(_processingCts.Token));
            _poller.RunAsync();
        }

        private void _exchange_AccountBalancesUpdatedEvent1(byte[] balance)
        {
            _publisherSocket
                .SendMoreFrame(_publicBroadcastSessionId)
                .SendMoreFrame(_accountBalanceHeader)
                .SendFrame(balance);
        }

        private void _exchange_UserOrderUpdatedEvent(ulong orderId, byte[] order)
        {
            ulong sessionId = 0;
            if (_drasilOrderToSessionMap.TryGetValue(orderId, out ulong sid))
            {
                sessionId = sid;
            }
            _publisherSocket
                .SendMoreFrame(GetSessionIdBytes(sessionId))
                .SendMoreFrame(_orderUpdateHeader)
                .SendFrame(order);
        }

        public async Task StopAsync()
        {
            if (_processingCts != null)
            {
                await _processingCts.CancelAsync();
                _processingCts.Dispose();
            }

            _messageQueue.CompleteAdding();
            _publisherSocket.Dispose();
            _routerSocket.Dispose();
        }

        private void _routerSocket_ReceiveReady(object? sender, NetMQSocketEventArgs e)
        {
            var msg = e.Socket.ReceiveMultipartMessage();
            _messageQueue.Add(msg);
        }

        private void HandleStartSessionRequest(byte[] sender, byte[] payload)
        {
            StartSessionRequestMsg request = StartSessionRequestMsg.FromBytes(payload);
            Log.Information("Received StartSessionRequest");

            StartSessionResponseMsg response;
            if ((byte)_exchange.Configuration.Exchange == request.Exchange)
            {
                ulong sessionId = Interlocked.Increment(ref _lastSessionId);
                _sessionSeqIds[sessionId] = 0;
                _sessionOrders[sessionId] = new HashSet<ulong>();
                GetSessionIdBytes(sessionId);

                response = new StartSessionResponseMsg
                {
                    SessionId = sessionId,
                    Result = 0, // Success
                };
                Log.Information(
                    "Sending StartSessionResponse: SessionId={SessionId}, Result=0 (Success)",
                    sessionId
                );
            }
            else
            {
                response = new StartSessionResponseMsg
                {
                    SessionId = 0,
                    Result = 1, // Failure - wrong exchange
                };
                Log.Information("Sending StartSessionResponse: SessionId=0, Result=1 (Failure)");
            }

            _routerSocket
                .SendMoreFrame(sender)
                .SendMoreFrame(_startSessionResponseHeader)
                .SendFrame(response.ToBytes());
        }

        private void HandleEndSessionRequest(byte[] sender, byte[] payload)
        {
            EndSessionRequestMsg request = EndSessionRequestMsg.FromBytes(payload);
            Log.Information("Received EndSessionRequest: SessionId={SessionId}", request.SessionId);

            MessageHeader responseHeader = new MessageHeader
            {
                MsgType = MessageType.EndSessionResponse,
                MsgLength = (ushort)EndSessionResponseMsg.Size,
            };

            EndSessionResponseMsg response;
            if (_sessionSeqIds.ContainsKey(request.SessionId))
            {
                // Clean up session resources
                if (_sessionOrders.TryGetValue(request.SessionId, out var orderIds))
                {
                    foreach (var orderId in orderIds)
                    {
                        // Remove order mappings
                        if (_drasilToCeOrderIdMap.TryGetValue(orderId, out string? ceOrderId))
                        {
                            _ceToDrasilOrderIdMap.Remove(ceOrderId);
                            _drasilToCeOrderIdMap.Remove(orderId);
                        }
                        _drasilOrderToSessionMap.Remove(orderId);
                        _activeOrders.Remove(orderId);
                    }
                }

                _sessionOrders.Remove(request.SessionId);
                _sessionSeqIds.Remove(request.SessionId);
                _sessionIdToBytesTable.Remove(request.SessionId);

                response = new EndSessionResponseMsg { Result = 0 }; // Success
                Log.Information(
                    "Sending EndSessionResponse: SessionId={SessionId}, Result=0 (Success)",
                    request.SessionId
                );
            }
            else
            {
                response = new EndSessionResponseMsg { Result = 1 }; // Failure - session not found
                Log.Information(
                    "Sending EndSessionResponse: SessionId={SessionId}, Result=1 (Failure)",
                    request.SessionId
                );
            }

            _routerSocket
                .SendMoreFrame(sender)
                .SendMoreFrame(responseHeader.ToBytes())
                .SendFrame(response.ToBytes());
        }

        private async Task ProcessMessages(CancellationToken cancelToken)
        {
            while (!cancelToken.IsCancellationRequested)
            {
                try
                {
                    if (_messageQueue.TryTake(out var msg, 100, cancelToken))
                    {
                        await ProcessMessage(msg);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Log error but continue processing
                    Console.WriteLine($"Error processing message: {ex.Message}");
                }
            }
        }

        private async Task ProcessMessage(NetMQMessage msg)
        {
            if (msg.FrameCount == 3)
            {
                MessageHeader header = MessageHeader.FromBytes(msg[1].Buffer);
                switch (header.MsgType)
                {
                    case MessageType.StartSessionRequest:
                        Log.Information("Received StartSessionRequest (raw)");
                        HandleStartSessionRequest(msg[0].Buffer, msg[2].Buffer);
                        break;
                    case MessageType.EndSessionRequest:
                        Log.Information("Received EndSessionRequest (raw)");
                        HandleEndSessionRequest(msg[0].Buffer, msg[2].Buffer);
                        break;
                }
            }
            else if (msg.FrameCount == 4)
            {
                ulong sessionId = BitConverter.ToUInt64(msg[1].Buffer, 0);
                MessageHeader header = MessageHeader.FromBytes(msg[2].Buffer);
                switch (header.MsgType)
                {
                    case MessageType.SendOrderRequest:
                        Log.Information(
                            "Received SendOrderRequest: SessionId={SessionId}",
                            sessionId
                        );
                        await HandleSendOrderRequest(msg[0].Buffer, sessionId, msg[3].Buffer);
                        break;
                    case MessageType.CancelOrderRequest:
                        Log.Information(
                            "Received CancelOrderRequest: SessionId={SessionId}",
                            sessionId
                        );
                        await HandleCancelOrderRequest(msg[0].Buffer, sessionId, msg[3].Buffer);
                        break;
                    case MessageType.CancelAllOrdersRequest:
                        Log.Information(
                            "Received CancelAllOrdersRequest: SessionId={SessionId}",
                            sessionId
                        );
                        await HandleCancelAllOrdersRequest(msg[0].Buffer, sessionId);
                        break;
                    case MessageType.GetOrderRequest:
                        Log.Information(
                            "Received GetOrderRequest: SessionId={SessionId}",
                            sessionId
                        );
                        HandleGetOrderRequest(msg[0].Buffer, sessionId, msg[3].Buffer);
                        break;
                    case MessageType.Heartbeat:
                        Log.Information("Received Heartbeat: SessionId={SessionId}", sessionId);
                        HandleHeartbeat(msg[0].Buffer, sessionId, msg[3].Buffer);
                        break;
                }
            }
        }

        private async Task HandleSendOrderRequest(byte[] sender, ulong sessionId, byte[] payload)
        {
            SendOrderRequestMsg request = SendOrderRequestMsg.FromBytes(payload);
            Log.Information(
                "Processing SendOrderRequest: SessionId={SessionId}, InstrumentId={InstrumentId}, BaseQty={BaseQty}, QuoteQty={QuoteQty}",
                sessionId,
                request.InstrumentIds[0],
                request.BaseQuantity,
                request.QuoteQuantity
            );

            try
            {
                CEOrder result = await _exchange.SendOrder(request);
                SendOrderResponseMsg response;

                if (result.OrderId == null)
                {
                    response = new SendOrderResponseMsg
                    {
                        Exchange = (byte)_exchange.Configuration.Exchange,
                        OrderId = 0,
                        Result = 1, // Failure
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    Log.Information(
                        "Sending SendOrderResponse: SessionId={SessionId}, OrderId=0, Result=1 (Failure)",
                        sessionId
                    );
                }
                else
                {
                    ulong drasilOrderId = Interlocked.Increment(ref _lastOrderId);
                    _ceToDrasilOrderIdMap[result.OrderId] = drasilOrderId;
                    _drasilToCeOrderIdMap[drasilOrderId] = result.OrderId;
                    _drasilOrderToSessionMap[drasilOrderId] = sessionId;
                    if (!_sessionOrders.ContainsKey(sessionId))
                    {
                        _sessionOrders[sessionId] = new HashSet<ulong>();
                    }
                    _sessionOrders[sessionId].Add(drasilOrderId);
                    if (!_activeOrders.ContainsKey(drasilOrderId))
                    {
                        _activeOrders[drasilOrderId] = new OrderMsg()
                        {
                            OrderId = drasilOrderId,
                            Exchange = (byte)_exchange.Configuration.Exchange,
                            OrderQuantity = request.BaseQuantity,
                            OrderPrice = request.QuoteQuantity,
                            RemainingQuantity = request.BaseQuantity,
                            InstrumentId = request.InstrumentIds[0],
                            Side = request.OrderSide,
                            Status = OrderStatusType.Opening,
                            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        };
                    }
                    response = new SendOrderResponseMsg
                    {
                        Exchange = (byte)_exchange.Configuration.Exchange,
                        OrderId = drasilOrderId,
                        Result = 0, // Success
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    Log.Information(
                        "Sending SendOrderResponse: SessionId={SessionId}, OrderId={OrderId}, Result=0 (Success)",
                        sessionId,
                        drasilOrderId
                    );
                }

                _routerSocket
                    .SendMoreFrame(sender)
                    .SendMoreFrame(_sendOrderResponseHeader)
                    .SendFrame(response.ToBytes());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending order: {ex.Message}");
                SendOrderResponseMsg errorResponse = new SendOrderResponseMsg
                {
                    Exchange = (byte)_exchange.Configuration.Exchange,
                    OrderId = 0,
                    Result = 1, // Failure
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                Log.Information(
                    "Sending SendOrderResponse: SessionId={SessionId}, OrderId=0, Result=1 (Exception)",
                    sessionId
                );
                _routerSocket
                    .SendMoreFrame(sender)
                    .SendMoreFrame(GetSessionIdBytes(sessionId))
                    .SendMoreFrame(_sendOrderResponseHeader)
                    .SendFrame(errorResponse.ToBytes());
            }
        }

        private async Task HandleCancelOrderRequest(byte[] sender, ulong sessionId, byte[] payload)
        {
            CancelOrderRequestMsg request = CancelOrderRequestMsg.FromBytes(payload);
            Log.Information(
                "Processing CancelOrderRequest: SessionId={SessionId}, OrderId={OrderId}",
                sessionId,
                request.OrderId
            );

            CancelOrderResponseMsg response;

            if (_activeOrders.TryGetValue(request.OrderId, out OrderMsg order))
            {
                try
                {
                    await _exchange.CancelOrder(request);
                    order.Status = OrderStatusType.Cancelling;
                    response = new CancelOrderResponseMsg
                    {
                        OrderId = request.OrderId,
                        Result = 0, // Success
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    Log.Information(
                        "Sending CancelOrderResponse: SessionId={SessionId}, OrderId={OrderId}, Result=0 (Success)",
                        sessionId,
                        request.OrderId
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error canceling order: {ex.Message}");
                    response = new CancelOrderResponseMsg
                    {
                        OrderId = request.OrderId,
                        Result = 1, // Failure
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    Log.Information(
                        "Sending CancelOrderResponse: SessionId={SessionId}, OrderId={OrderId}, Result=1 (Failure)",
                        sessionId,
                        request.OrderId
                    );
                }
            }
            else
            {
                response = new CancelOrderResponseMsg
                {
                    OrderId = request.OrderId,
                    Result = 2, // Not found
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                Log.Information(
                    "Sending CancelOrderResponse: SessionId={SessionId}, OrderId={OrderId}, Result=2 (NotFound)",
                    sessionId,
                    request.OrderId
                );
            }

            _routerSocket
                .SendMoreFrame(sender)
                .SendMoreFrame(_cancelOrderResponseHeader)
                .SendFrame(response.ToBytes());
        }

        public async Task HandleCancelAllOrdersRequest(byte[] sender, ulong sessionId)
        {
            Log.Information("Processing CancelAllOrdersRequest: SessionId={SessionId}", sessionId);
            CancelAllOrdersResponseMsg response;
            if (_sessionOrders.TryGetValue(sessionId, out var orderIds))
            {
                int successCount = 0;
                foreach (var orderId in orderIds)
                {
                    if (_activeOrders.TryGetValue(orderId, out OrderMsg order))
                    {
                        try
                        {
                            await _exchange.CancelOrder(
                                new CancelOrderRequestMsg()
                                {
                                    Exchange = (byte)_exchange.Configuration.Exchange,
                                    OrderId = orderId,
                                }
                            );
                            successCount++;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error canceling order {orderId}: {ex.Message}");
                        }
                    }
                }
                response = new CancelAllOrdersResponseMsg
                {
                    Exchange = (byte)_exchange.Configuration.Exchange,
                    OrderCount = (ushort)successCount,
                    Result = 0, // Success
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                Log.Information(
                    "Sending CancelAllOrdersResponse: SessionId={SessionId}, CanceledCount={CanceledCount}, Result=0 (Success)",
                    sessionId,
                    successCount
                );
            }
            else
            {
                response = new CancelAllOrdersResponseMsg
                {
                    Exchange = (byte)_exchange.Configuration.Exchange,
                    OrderCount = 0,
                    Result = 1, // Failure - session not found
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                Log.Information(
                    "Sending CancelAllOrdersResponse: SessionId={SessionId}, CanceledCount=0, Result=1 (Failure)",
                    sessionId
                );
            }
            _routerSocket
                .SendMoreFrame(sender)
                .SendMoreFrame(_cancelAllOrdersResponseHeader)
                .SendFrame(response.ToBytes());
        }

        private void HandleGetOrderRequest(byte[] sender, ulong sessionId, byte[] payload)
        {
            // TODO: Implement get order status request if needed
        }

        private void HandleHeartbeat(byte[] sender, ulong sessionId, byte[] payload)
        {
            HeartbeatMsg request = HeartbeatMsg.FromBytes(payload);
            Log.Information(
                "Processing Heartbeat: SessionId={SessionId}, LastSeqId={LastSeqId}",
                sessionId,
                request.LastSeqId
            );

            MessageHeader responseHeader = new MessageHeader
            {
                MsgType = MessageType.Heartbeat,
                MsgLength = (ushort)HeartbeatMsg.Size,
            };

            HeartbeatMsg response = new HeartbeatMsg
            {
                Exchange = (byte)_exchange.Configuration.Exchange,
                LastSeqId = _sessionSeqIds.ContainsKey(sessionId) ? _sessionSeqIds[sessionId] : 0,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };
            Log.Information(
                "Sending Heartbeat response: SessionId={SessionId}, LastSeqId={LastSeqId}",
                sessionId,
                response.LastSeqId
            );
            _routerSocket
                .SendMoreFrame(sender)
                .SendMoreFrame(responseHeader.ToBytes())
                .SendFrame(response.ToBytes());
        }

        private byte[] GetSessionIdBytes(ulong sessionId)
        {
            _sessionIdBytesLock.Wait();
            try
            {
                if (!_sessionIdToBytesTable.TryGetValue(sessionId, out byte[]? bytes))
                {
                    bytes = BitConverter.GetBytes(sessionId);
                    _sessionIdToBytesTable[sessionId] = bytes;
                }
                return bytes;
            }
            finally
            {
                _sessionIdBytesLock.Release();
            }
        }
    }
}
