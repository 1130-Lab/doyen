using System;
using System.Collections.Generic;
using System.Text;
using Doyen.Backtester.DrasilMessages;
using Google.Protobuf;

namespace Doyen.Backtester.Data
{
    internal interface IDataReader
    {
        public string SourceAddress { get; }
        public int SourcePort { get; }
        // Processing helpers - convert raw payload bytes into typed messages
        public DepthOfBookMsg ProcessDepthOfBookMsg(byte[] bytes);
        public TradeMsg ProcessTradeMsg(byte[] bytes);
        public CandlestickMsg ProcessCandlestickMsg(byte[] bytes);
        public SubscribeSymbolRequestMsg ProcessSubscribeSymbolRequestMsg(byte[] bytes);
        public SubscribeSymbolResponseMsg ProcessSubscribeSymbolResponseMsg(byte[] bytes);
        public UnsubscribeSymbolRequestMsg ProcessUnsubscribeSymbolRequestMsg(byte[] bytes);
        public UnsubscribeSymbolResponseMsg ProcessUnsubscribeSymbolResponseMsg(byte[] bytes);

        // Events fired when messages are received and processed
        public event Action<MessageHeader, byte[]>? OnMessageHeaderReceived;
        public event Action<CandlestickMsg>? OnCandlestickMsgReceived;
        public event Action<DepthOfBookMsg>? OnDepthOfBookMsgReceived;
        public event Action<TradeMsg>? OnTradeMsgReceived;
        public event Action<SubscribeSymbolRequestMsg>? OnSubscribeSymbolRequestMsgReceived;
        public event Action<SubscribeSymbolResponseMsg>? OnSubscribeSymbolResponseMsgReceived;
        public event Action<UnsubscribeSymbolRequestMsg>? OnUnsubscribeSymbolRequestMsgReceived;
        public event Action<UnsubscribeSymbolResponseMsg>? OnUnsubscribeSymbolResponseMsgReceived;
    }
}
