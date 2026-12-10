using System;
using System.Collections.Generic;
using System.Text;
using Doyen.Backtester.DrasilMessages;
using Doyen.gRPC.Algorithms;
using Serilog;

namespace Doyen.Backtester.Data
{
    internal class GrpcDataReader : AlgorithmServer.AlgorithmServerBase, IDataReader
    {
        private readonly ILogger _logger = Log.ForContext<GrpcDataReader>();
        private readonly string _name;
        public string SourceAddress => string.Empty;
        public int SourcePort => 0;

        public event Action<MessageHeader, byte[]>? OnMessageHeaderReceived;
        public event Action<CandlestickMsg>? OnCandlestickMsgReceived;
        public event Action<DepthOfBookMsg>? OnDepthOfBookMsgReceived;
        public event Action<TradeMsg>? OnTradeMsgReceived;
        public event Action<SubscribeSymbolRequestMsg>? OnSubscribeSymbolRequestMsgReceived;
        public event Action<SubscribeSymbolResponseMsg>? OnSubscribeSymbolResponseMsgReceived;
        public event Action<UnsubscribeSymbolRequestMsg>? OnUnsubscribeSymbolRequestMsgReceived;
        public event Action<UnsubscribeSymbolResponseMsg>? OnUnsubscribeSymbolResponseMsgReceived;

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
    }
}
