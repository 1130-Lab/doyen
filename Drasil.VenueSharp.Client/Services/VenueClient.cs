using System.Collections.Concurrent;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp.Client.Models;
using NetMQ;
using NetMQ.Sockets;
using Spectre.Console;

namespace Drasil.VenueSharp.Client.Services
{
    public class VenueClient : IAsyncDisposable
    {
        private readonly VenueConfiguration _config;
        private SubscriberSocket? _dataSubscriber;
        private DealerSocket? _dataDealer;
        private SubscriberSocket? _orderSubscriber;
        private DealerSocket? _orderDealer;

        private readonly NetMQPoller _poller = new NetMQPoller();

        private ulong? _sessionId;
        private readonly BlockingCollection<byte[]> _receivedMessages = new();

        public string Name => _config.Name;
        public string Exchange => _config.Exchange;
        public ulong? SessionId => _sessionId;
        public bool IsConnected { get; private set; }

        // Events for data
        public event Action<DepthOfBookMsg>? DepthOfBookReceived;
        public event Action<TradeMsg>? TradeReceived;
        public event Action<CandlestickMsg>? CandlestickReceived;
        public event Action<OrderMsg>? OrderUpdateReceived;
        public event Action<BalanceUpdateMsg>? BalanceUpdateReceived;

        // For request/response coordination
        private TaskCompletionSource<StartSessionResponseMsg>? _startSessionTcs;
        private TaskCompletionSource<EndSessionResponseMsg>? _endSessionTcs;
        private TaskCompletionSource<SubscribeSymbolResponseMsg>? _subscribeSymbolTcs;
        private TaskCompletionSource<UnsubscribeSymbolResponseMsg>? _unsubscribeSymbolTcs;

        public VenueClient(VenueConfiguration config)
        {
            _config = config;
        }

        public void Connect()
        {
            try
            {
                AnsiConsole
                    .Status()
                    .Start(
                        $"Connecting to venue {_config.Name}...",
                        ctx =>
                        {
                            // Data connections
                            _dataSubscriber = new SubscriberSocket();
                            _dataSubscriber.Connect(
                                $"tcp://{_config.DataPublisherAddress}:{_config.DataPublisherPort}"
                            );
                            _dataSubscriber.SubscribeToAnyTopic();
                            _dataSubscriber.ReceiveReady += _dataSubscriber_ReceiveReady;

                            _dataDealer = new DealerSocket();
                            _dataDealer.Connect(
                                $"tcp://{_config.DataRouterAddress}:{_config.DataRouterPort}"
                            );
                            _dataDealer.ReceiveReady += _dataDealer_ReceiveReady;
                            _poller.Add(_dataSubscriber);
                            _poller.Add(_dataDealer);

                            // Order connections
                            _orderSubscriber = new SubscriberSocket();
                            _orderSubscriber.Connect(
                                $"tcp://{_config.OrderPublisherAddress}:{_config.OrderPublisherPort}"
                            );
                            _orderSubscriber.SubscribeToAnyTopic();
                            _orderSubscriber.ReceiveReady += _orderSubscriber_ReceiveReady;

                            _orderDealer = new DealerSocket();
                            _orderDealer.Connect(
                                $"tcp://{_config.OrderRouterAddress}:{_config.OrderRouterPort}"
                            );
                            _orderDealer.ReceiveReady += _orderDealer_ReceiveReady;
                            _poller.Add(_orderSubscriber);
                            _poller.Add(_orderDealer);
                            _poller.RunAsync();
                        }
                    );

                IsConnected = true;
                AnsiConsole.MarkupLine($"[green]✓[/] Connected to {_config.Name}");
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]✗ Failed to connect: {ex.Message}[/]");
                throw;
            }
        }

        private void _dataDealer_ReceiveReady(object? sender, NetMQSocketEventArgs e)
        {
            try
            {
                var frames = new List<byte[]>();
                while (_dataDealer!.TryReceiveMultipartBytes(ref frames))
                {
                    // Response format: [routing_frame, header, payload]
                    if (frames.Count >= 2)
                    {
                        var responseHeader = MessageHeader.FromBytes(frames[0]);
                        if (
                            responseHeader.MsgType == MessageType.SubscribeSymbolResponse
                            && _subscribeSymbolTcs != null
                        )
                        {
                            var response = SubscribeSymbolResponseMsg.FromBytes(frames[1]);
                            _subscribeSymbolTcs.TrySetResult(response);
                        }
                        else if (
                            responseHeader.MsgType == MessageType.UnsubscribeSymbolResponse
                            && _unsubscribeSymbolTcs != null
                        )
                        {
                            var response = UnsubscribeSymbolResponseMsg.FromBytes(frames[1]);
                            _unsubscribeSymbolTcs.TrySetResult(response);
                        }
                    }
                    frames.Clear();
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine(
                    $"[red]Error processing data dealer response: {ex.Message}[/]"
                );
            }
        }

        private void _orderDealer_ReceiveReady(object? sender, NetMQSocketEventArgs e)
        {
            try
            {
                var frames = new List<byte[]>();
                while (_orderDealer!.TryReceiveMultipartBytes(ref frames))
                {
                    if (frames.Count >= 2)
                    {
                        var responseHeader = MessageHeader.FromBytes(frames[0]);
                        if (
                            responseHeader.MsgType == MessageType.StartSessionResponse
                            && _startSessionTcs != null
                        )
                        {
                            var response = StartSessionResponseMsg.FromBytes(frames[1]);
                            _startSessionTcs.TrySetResult(response);
                        }
                        else if (
                            responseHeader.MsgType == MessageType.EndSessionResponse
                            && _endSessionTcs != null
                        )
                        {
                            var response = EndSessionResponseMsg.FromBytes(frames[1]);
                            _endSessionTcs.TrySetResult(response);
                        }
                    }
                    frames.Clear();
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine(
                    $"[red]Error processing order dealer response: {ex.Message}[/]"
                );
            }
        }

        private void _dataSubscriber_ReceiveReady(object? sender, NetMQSocketEventArgs e)
        {
            try
            {
                var frames = new List<byte[]>();
                while (_dataSubscriber!.TryReceiveMultipartBytes(ref frames))
                {
                    if (frames != null && frames.Count >= 3)
                    {
                        // Frame 0: InstrumentId (4 bytes)
                        // Frame 1: MessageHeader
                        // Frame 2: Message payload
                        uint instrumentId = BitConverter.ToUInt32(frames[0], 0);
                        var header = MessageHeader.FromBytes(frames[1]);
                        switch (header.MsgType)
                        {
                            case MessageType.OrderBook:
                                var book = DepthOfBookMsg.FromBytes(frames[2]);
                                DepthOfBookReceived?.Invoke(book);
                                break;
                            case MessageType.Trade:
                                var trade = TradeMsg.FromBytes(frames[2]);
                                TradeReceived?.Invoke(trade);
                                break;
                            case MessageType.Candlestick:
                                var candle = CandlestickMsg.FromBytes(frames[2]);
                                CandlestickReceived?.Invoke(candle);
                                break;
                        }
                    }
                    frames.Clear();
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error processing data message: {ex.Message}[/]");
            }
        }

        private void _orderSubscriber_ReceiveReady(object? sender, NetMQSocketEventArgs e)
        {
            try
            {
                var frames = new List<byte[]>();
                while (_orderSubscriber!.TryReceiveMultipartBytes(ref frames))
                {
                    if (frames != null && frames.Count >= 3)
                    {
                        // Frame 0: SessionId (8 bytes)
                        // Frame 1: MessageHeader
                        // Frame 2: Message payload
                        ulong sessionId = BitConverter.ToUInt64(frames[0], 0);
                        var header = MessageHeader.FromBytes(frames[1]);
                        switch (header.MsgType)
                        {
                            case MessageType.OrderUpdate:
                                var update = OrderMsg.FromBytes(frames[2]);
                                OrderUpdateReceived?.Invoke(update);
                                break;
                            case MessageType.BalanceUpdate:
                                var balance = BalanceUpdateMsg.FromBytes(frames[2]);
                                BalanceUpdateReceived?.Invoke(balance);
                                break;
                        }
                    }
                    frames.Clear();
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error processing order message: {ex.Message}[/]");
            }
        }

        public void StartListening()
        {
            if (!IsConnected)
            {
                throw new InvalidOperationException("Not connected. Call Connect() first.");
            }
            AnsiConsole.MarkupLine($"[blue]ℹ[/] Started listening for messages");
        }

        public async Task<ulong?> StartSessionAsync(TimeSpan timeout)
        {
            if (!IsConnected)
                throw new InvalidOperationException("Not connected. Call Connect() first.");

            var exchangeType = Enum.Parse<WebsocketExchange>(_config.Exchange, true);
            var header = new MessageHeader
            {
                MsgType = MessageType.StartSessionRequest,
                MsgLength = (ushort)StartSessionRequestMsg.Size,
            };
            var request = new StartSessionRequestMsg { Exchange = (byte)exchangeType };

            _startSessionTcs = new TaskCompletionSource<StartSessionResponseMsg>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            _orderDealer!.SendMoreFrame(header.ToBytes()).SendFrame(request.ToBytes());

            using var cts = new CancellationTokenSource(timeout);
            using (cts.Token.Register(() => _startSessionTcs.TrySetCanceled()))
            {
                try
                {
                    var response = await _startSessionTcs.Task.ConfigureAwait(false);
                    if (response.Result == 0)
                    {
                        _sessionId = response.SessionId;
                        AnsiConsole.MarkupLine(
                            $"[green]✓[/] Session started: SessionId={_sessionId}"
                        );
                        return _sessionId;
                    }
                    else
                    {
                        AnsiConsole.MarkupLine(
                            $"[red]✗[/] Session start failed: Result={response.Result}"
                        );
                        return null;
                    }
                }
                catch (TaskCanceledException)
                {
                    AnsiConsole.MarkupLine($"[yellow]⚠[/] Session start timeout");
                    return null;
                }
            }
        }

        public async Task<bool> EndSessionAsync(TimeSpan timeout)
        {
            if (!_sessionId.HasValue)
            {
                AnsiConsole.MarkupLine($"[yellow]⚠[/] No active session");
                return false;
            }

            var header = new MessageHeader
            {
                MsgType = MessageType.EndSessionRequest,
                MsgLength = (ushort)EndSessionRequestMsg.Size,
            };
            var request = new EndSessionRequestMsg { SessionId = _sessionId.Value };

            _endSessionTcs = new TaskCompletionSource<EndSessionResponseMsg>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            _orderDealer!.SendMoreFrame(header.ToBytes()).SendFrame(request.ToBytes());

            using var cts = new CancellationTokenSource(timeout);
            using (cts.Token.Register(() => _endSessionTcs.TrySetCanceled()))
            {
                try
                {
                    var response = await _endSessionTcs.Task.ConfigureAwait(false);
                    if (response.Result == 0)
                    {
                        AnsiConsole.MarkupLine(
                            $"[green]✓[/] Session ended: SessionId={_sessionId}"
                        );
                        _sessionId = null;
                        return true;
                    }
                    else
                    {
                        AnsiConsole.MarkupLine(
                            $"[red]✗[/] Session end failed: Result={response.Result}"
                        );
                        return false;
                    }
                }
                catch (TaskCanceledException)
                {
                    AnsiConsole.MarkupLine($"[yellow]⚠[/] Session end timeout");
                    return false;
                }
            }
        }

        public async Task<uint?> SubscribeSymbolAsync(
            string symbol,
            TimeSpan timeout,
            params SubscriptionType[] subscriptionTypes
        )
        {
            // Default to all subscriptions if none specified
            if (subscriptionTypes == null || subscriptionTypes.Length == 0)
            {
                subscriptionTypes = new[]
                {
                    SubscriptionType.OrderBook,
                    SubscriptionType.Trades,
                    SubscriptionType.Candlesticks_OneMinute,
                };
            }

            var exchangeType = Enum.Parse<WebsocketExchange>(_config.Exchange, true);
            var header = new MessageHeader
            {
                MsgType = MessageType.SubscribeSymbolRequest,
                MsgLength = (ushort)SubscribeSymbolRequestMsg.Size,
            };

            var subsArray = new SubscriptionType[32];
            byte count = (byte)Math.Min(subscriptionTypes.Length, 32);
            for (int i = 0; i < count; i++)
            {
                subsArray[i] = subscriptionTypes[i];
            }

            var request = new SubscribeSymbolRequestMsg
            {
                Exchange = (byte)exchangeType,
                Symbol = symbol,
                SubscriptionCount = count,
                Subscriptions = subsArray,
            };

            _subscribeSymbolTcs = new TaskCompletionSource<SubscribeSymbolResponseMsg>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            _dataDealer!.SendMoreFrame(header.ToBytes()).SendFrame(request.ToBytes());

            using var cts = new CancellationTokenSource(timeout);
            using (cts.Token.Register(() => _subscribeSymbolTcs.TrySetCanceled()))
            {
                try
                {
                    var response = await _subscribeSymbolTcs.Task.ConfigureAwait(false);

                    // Check subscription results
                    bool allSucceeded = true;
                    for (int i = 0; i < response.SubscriptionCount; i++)
                    {
                        if (response.SubscriptionResults[i] != 0)
                        {
                            allSucceeded = false;
                            AnsiConsole.MarkupLine(
                                $"[yellow]⚠[/] Subscription type {subscriptionTypes[i]} failed with result {response.SubscriptionResults[i]}"
                            );
                        }
                    }

                    if (allSucceeded)
                    {
                        AnsiConsole.MarkupLine(
                            $"[green]✓[/] Subscribed to {symbol}: InstrumentId={response.InstrumentId} ({response.SubscriptionCount} subscription(s))"
                        );
                        return response.InstrumentId;
                    }
                    else
                    {
                        AnsiConsole.MarkupLine(
                            $"[yellow]⚠[/] Partial subscription to {symbol}: InstrumentId={response.InstrumentId}"
                        );
                        return response.InstrumentId;
                    }
                }
                catch (TaskCanceledException)
                {
                    AnsiConsole.MarkupLine($"[yellow]⚠[/] Subscription timeout");
                    return null;
                }
            }
        }

        public async Task<uint?> UnsubscribeSymbolAsync(uint instrumentId, TimeSpan timeout)
        {
            var exchangeType = Enum.Parse<WebsocketExchange>(_config.Exchange, true);
            var header = new MessageHeader
            {
                MsgType = MessageType.UnsubscribeSymbolRequest,
                MsgLength = UnsubscribeSymbolRequestMsg.Size,
            };
            var request = new UnsubscribeSymbolRequestMsg
            {
                Exchange = (byte)exchangeType,
                InstrumentId = instrumentId,
            };

            _unsubscribeSymbolTcs = new TaskCompletionSource<UnsubscribeSymbolResponseMsg>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            _dataDealer!.SendMoreFrame(header.ToBytes()).SendFrame(request.ToBytes());

            using var cts = new CancellationTokenSource(timeout);
            using (cts.Token.Register(() => _unsubscribeSymbolTcs.TrySetCanceled()))
            {
                try
                {
                    var response = await _unsubscribeSymbolTcs.Task.ConfigureAwait(false);

                    // Check unsubscription results
                    bool allSucceeded = true;
                    for (int i = 0; i < response.SubscriptionCount; i++)
                    {
                        if (response.SubscriptionResults[i] != 0)
                        {
                            allSucceeded = false;
                            AnsiConsole.MarkupLine(
                                $"[yellow]⚠[/] Unsubscription {i} failed with result {response.SubscriptionResults[i]}"
                            );
                        }
                    }

                    if (allSucceeded && response.SubscriptionCount > 0)
                    {
                        AnsiConsole.MarkupLine(
                            $"[green]✓[/] Unsubscribed from InstrumentId {instrumentId} ({response.SubscriptionCount} subscription(s))"
                        );
                        return instrumentId;
                    }
                    else if (response.SubscriptionCount == 0)
                    {
                        AnsiConsole.MarkupLine(
                            $"[yellow]⚠[/] No active subscriptions for InstrumentId {instrumentId}"
                        );
                        return instrumentId;
                    }
                    else
                    {
                        AnsiConsole.MarkupLine(
                            $"[yellow]⚠[/] Partial unsubscribe from InstrumentId {instrumentId}"
                        );
                        return null;
                    }
                }
                catch (TaskCanceledException)
                {
                    AnsiConsole.MarkupLine($"[yellow]⚠[/] Unsubscribe timeout");
                    return null;
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            _poller.Stop();
            _dataSubscriber?.Dispose();
            _dataDealer?.Dispose();
            _orderSubscriber?.Dispose();
            _orderDealer?.Dispose();
            _receivedMessages.Dispose();
            await Task.CompletedTask;
        }
    }
}
