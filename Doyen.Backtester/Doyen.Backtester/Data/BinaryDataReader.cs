using System;
using System.Collections.Generic;
using System.Text;
using Doyen.Backtester.DrasilMessages;
using NetMQ;
using NetMQ.Sockets;

namespace Doyen.Backtester.Data
{
    internal class BinaryDataReader : IDataReader
    {
        private readonly SubscriberSocket _subscriberSocket;
        private readonly NetMQPoller _poller;

        public event Action<MessageHeader, byte[]>? OnMessageHeaderReceived;
        public event Action<CandlestickMsg>? OnCandlestickMsgReceived;
        public event Action<DepthOfBookMsg>? OnDepthOfBookMsgReceived;
        public event Action<TradeMsg>? OnTradeMsgReceived;
        public event Action<SubscribeSymbolRequestMsg>? OnSubscribeSymbolRequestMsgReceived;
        public event Action<SubscribeSymbolResponseMsg>? OnSubscribeSymbolResponseMsgReceived;
        public event Action<UnsubscribeSymbolRequestMsg>? OnUnsubscribeSymbolRequestMsgReceived;
        public event Action<UnsubscribeSymbolResponseMsg>? OnUnsubscribeSymbolResponseMsgReceived;

        public string SourceAddress { get; }

        public int SourcePort { get; }

        public BinaryDataReader(string sourceAddress, int sourcePort)
        {
            SourceAddress = sourceAddress;
            SourcePort = sourcePort;
            _subscriberSocket = new SubscriberSocket();
            _subscriberSocket.ReceiveReady += _subscriberSocket_ReceiveReady;
            // subscribe to all topics by default
            _subscriberSocket.Subscribe("");
            _subscriberSocket.Connect($"tcp://{SourceAddress}:{SourcePort}");
            _poller = new NetMQPoller();
            _poller.Add(_subscriberSocket);
            _poller.RunAsync();
        }

        private void _subscriberSocket_ReceiveReady(object? sender, NetMQSocketEventArgs e)
        {
            try
            {
                try
                {
                    var frames = new List<byte[]>();
                    while (_subscriberSocket!.TryReceiveMultipartBytes(ref frames))
                    {
                        if (frames != null && frames.Count >= 3)
                        {
                            // Frame 0: InstrumentId (4 bytes)
                            // Frame 1: MessageHeader
                            // Frame 2: Message payload
                            uint instrumentId = BitConverter.ToUInt32(frames[0], 0);
                            var header = MessageHeader.FromBytes(frames[1]);
                            var payload = frames[2];

                            OnMessageHeaderReceived?.Invoke(header, payload);
                            switch (header.MsgType)
                            {
                                case MessageType.Candlestick:
                                    var c = ProcessCandlestickMsg(payload);
                                    OnCandlestickMsgReceived?.Invoke(c);
                                    break;
                                case MessageType.OrderBook:
                                    var d = ProcessDepthOfBookMsg(payload);
                                    OnDepthOfBookMsgReceived?.Invoke(d);
                                    break;
                                case MessageType.Trade:
                                    var t = ProcessTradeMsg(payload);
                                    OnTradeMsgReceived?.Invoke(t);
                                    break;
                                case MessageType.SubscribeSymbolRequest:
                                    var ssr = ProcessSubscribeSymbolRequestMsg(payload);
                                    OnSubscribeSymbolRequestMsgReceived?.Invoke(ssr);
                                    break;
                                case MessageType.SubscribeSymbolResponse:
                                    var sresp = ProcessSubscribeSymbolResponseMsg(payload);
                                    OnSubscribeSymbolResponseMsgReceived?.Invoke(sresp);
                                    break;
                                case MessageType.UnsubscribeSymbolRequest:
                                    var usr = ProcessUnsubscribeSymbolRequestMsg(payload);
                                    OnUnsubscribeSymbolRequestMsgReceived?.Invoke(usr);
                                    break;
                                case MessageType.UnsubscribeSymbolResponse:
                                    var uresp = ProcessUnsubscribeSymbolResponseMsg(payload);
                                    OnUnsubscribeSymbolResponseMsgReceived?.Invoke(uresp);
                                    break;
                                default:
                                    // unknown or unhandled message types are ignored for now
                                    break;
                            }
                        }
                    }
                    frames.Clear();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error dispatching message: " + ex);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("ReceiveReady error: " + ex);
            }
        }

        public CandlestickMsg ProcessCandlestickMsg(byte[] bytes)
        {
            return CandlestickMsg.FromBytes(bytes);
        }

        public DepthOfBookMsg ProcessDepthOfBookMsg(byte[] bytes)
        {
            return DepthOfBookMsg.FromBytes(bytes);
        }

        public SubscribeSymbolRequestMsg ProcessSubscribeSymbolRequestMsg(byte[] bytes)
        {
            return SubscribeSymbolRequestMsg.FromBytes(bytes);
        }

        public SubscribeSymbolResponseMsg ProcessSubscribeSymbolResponseMsg(byte[] bytes)
        {
            return SubscribeSymbolResponseMsg.FromBytes(bytes);
        }

        public TradeMsg ProcessTradeMsg(byte[] bytes)
        {
            return TradeMsg.FromBytes(bytes);
        }

        public UnsubscribeSymbolRequestMsg ProcessUnsubscribeSymbolRequestMsg(byte[] bytes)
        {
            return UnsubscribeSymbolRequestMsg.FromBytes(bytes);
        }

        public UnsubscribeSymbolResponseMsg ProcessUnsubscribeSymbolResponseMsg(byte[] bytes)
        {
            return UnsubscribeSymbolResponseMsg.FromBytes(bytes);
        }

        public void Dispose()
        {
            try
            {
                _poller?.Stop();
                _subscriberSocket?.Close();
                _subscriberSocket?.Dispose();
                _poller?.Dispose();
            }
            catch { }
        }
    }
}
