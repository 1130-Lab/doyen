/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Runtime.InteropServices;
using System.Text;

namespace Doyen.Backtester.DrasilMessages
{
    public enum MessageType : byte
    {
        // Global
        Unknown = 0,
        Heartbeat = 1,
        BalanceUpdate = 2,

        // Session Management
        StartSessionRequest = 10,
        StartSessionResponse = 11,
        EndSessionRequest = 20,
        EndSessionResponse = 21,

        // Subscription Management
        SubscribeSymbolRequest = 30,
        SubscribeSymbolResponse = 31,
        UnsubscribeSymbolRequest = 40,
        UnsubscribeSymbolResponse = 41,

        // Order Management
        SendOrderRequest = 100,
        SendOrderResponse = 101,
        CancelOrderRequest = 106,
        CancelOrderResponse = 107,
        CancelAllOrdersRequest = 110,
        CancelAllOrdersResponse = 111,
        GetOrderRequest = 112,
        GetOrderResponse = 113,

        // Data
        OrderUpdate = 200,
        OrderBook = 210,
        Trade = 220,
        Candlestick = 230,
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct MessageHeader
    {
        public MessageType MsgType;
        public ushort MsgLength;
        public const int Size = sizeof(byte) + sizeof(ushort);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in MsgType);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte)), in MsgLength);
            return buffer.ToArray();
        }

        public static MessageHeader FromBytes(byte[] bytes)
        {
            MessageHeader header = new MessageHeader();
            int offset = 0;
            header.MsgType = MemoryMarshal.Read<MessageType>(bytes.AsSpan(offset, sizeof(byte)));
            offset += sizeof(byte);
            header.MsgLength = MemoryMarshal.Read<ushort>(bytes.AsSpan(offset, sizeof(ushort)));
            return header;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct HeartbeatMsg
    {
        public byte Exchange;
        public ulong LastSeqId;
        public long Timestamp;

        public const int Size = sizeof(byte) + sizeof(ulong) + sizeof(long);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Exchange);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte)), in LastSeqId);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte) + sizeof(ulong)), in Timestamp);
            return buffer.ToArray();
        }

        public static HeartbeatMsg FromBytes(byte[] bytes)
        {
            HeartbeatMsg msg = new HeartbeatMsg();
            int offset = 0;
            msg.Exchange = bytes[offset++];
            msg.LastSeqId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BalanceUpdateMsg
    {
        public byte Exchange;
        public uint InstrumentId;
        public ulong AvailableQuantity;
        public ulong LockedQuantity;
        public long Timestamp;

        public const int Size = sizeof(byte) + sizeof(uint) + sizeof(ulong) * 3;

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, Exchange);
            MemoryMarshal.Write(buffer, in InstrumentId);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte) + sizeof(uint)), in AvailableQuantity);
            MemoryMarshal.Write(
                buffer.Slice(sizeof(byte) + sizeof(uint) + sizeof(ulong)),
                in LockedQuantity
            );
            MemoryMarshal.Write(
                buffer.Slice(sizeof(byte) + sizeof(uint) + sizeof(ulong) * 2),
                in Timestamp
            );
            return buffer.ToArray();
        }

        public static BalanceUpdateMsg FromBytes(byte[] bytes)
        {
            BalanceUpdateMsg msg = new BalanceUpdateMsg();
            int offset = 0;
            msg.Exchange = bytes[offset++];
            msg.InstrumentId = MemoryMarshal.Read<uint>(bytes.AsSpan(offset, sizeof(uint)));
            offset += sizeof(uint);
            msg.AvailableQuantity = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.LockedQuantity = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SendOrderRequestMsg
    {
        public byte Exchange;
        public byte InstrumentCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public uint[] InstrumentIds;
        public ulong BaseQuantity;
        public ulong QuoteQuantity;
        public OrderType OrderType;
        public OrderSideType OrderSide;

        public const ushort Size = sizeof(byte) * 4 + sizeof(uint) * 8 + sizeof(ulong) * 2;

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Exchange);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte)), in InstrumentCount);
            for (int i = 0; i < 8; i++)
            {
                if (i >= InstrumentCount)
                {
                    MemoryMarshal.Write(buffer.Slice(sizeof(byte) * 2 + sizeof(uint) * i), 0u);
                    continue;
                }
                MemoryMarshal.Write(
                    buffer.Slice(sizeof(byte) + sizeof(uint) * i),
                    in InstrumentIds[i]
                );
            }
            MemoryMarshal.Write(buffer.Slice(sizeof(byte) + sizeof(uint) * 8), in BaseQuantity);
            MemoryMarshal.Write(
                buffer.Slice(sizeof(byte) + sizeof(uint) * 8 + sizeof(ulong)),
                in QuoteQuantity
            );
            MemoryMarshal.Write(
                buffer.Slice(sizeof(byte) + sizeof(uint) * 8 + sizeof(ulong) * 2),
                in OrderType
            );
            MemoryMarshal.Write(
                buffer.Slice(sizeof(byte) + sizeof(uint) * 8 + sizeof(ulong) * 2 + sizeof(byte)),
                in OrderSide
            );
            return buffer.ToArray();
        }

        public static SendOrderRequestMsg FromBytes(byte[] bytes)
        {
            SendOrderRequestMsg msg = new SendOrderRequestMsg();
            int offset = 0;
            msg.Exchange = bytes[offset++];
            msg.InstrumentCount = bytes[offset++];
            msg.InstrumentIds = new uint[8];
            for (int i = 0; i < 8; i++)
            {
                msg.InstrumentIds[i] = MemoryMarshal.Read<uint>(bytes.AsSpan(offset, sizeof(uint)));
                offset += sizeof(uint);
            }
            msg.BaseQuantity = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.QuoteQuantity = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.OrderType = (OrderType)bytes[offset++];
            msg.OrderSide = (OrderSideType)bytes[offset++];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SendOrderResponseMsg
    {
        public byte Exchange;
        public long Timestamp;
        public ulong OrderId;
        public byte Result;

        public const ushort Size = sizeof(byte) * 2 + sizeof(long) + sizeof(ulong);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Exchange);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte)), in Timestamp);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte) + sizeof(long)), in OrderId);
            MemoryMarshal.Write(
                buffer.Slice(sizeof(byte) + sizeof(long) + sizeof(ulong)),
                in Result
            );
            return buffer.ToArray();
        }

        public static SendOrderResponseMsg FromBytes(byte[] bytes)
        {
            SendOrderResponseMsg msg = new SendOrderResponseMsg();
            int offset = 0;
            msg.Exchange = bytes[offset++];
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.OrderId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Result = bytes[offset];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CancelOrderRequestMsg
    {
        public byte Exchange;
        public ulong OrderId;

        public const ushort Size = sizeof(ulong);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Exchange);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte)), in OrderId);
            return buffer.ToArray();
        }

        public static CancelOrderRequestMsg FromBytes(byte[] bytes)
        {
            CancelOrderRequestMsg msg = new CancelOrderRequestMsg();
            msg.Exchange = bytes[0];
            msg.OrderId = MemoryMarshal.Read<ulong>(bytes.AsSpan(1, sizeof(ulong)));
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CancelOrderResponseMsg
    {
        public long Timestamp;
        public ulong OrderId;
        public byte Result;

        public const ushort Size = sizeof(long) + sizeof(ulong) + sizeof(byte);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Timestamp);
            MemoryMarshal.Write(buffer.Slice(sizeof(long)), in OrderId);
            MemoryMarshal.Write(buffer.Slice(sizeof(long) + sizeof(ulong)), in Result);
            return buffer.ToArray();
        }

        public static CancelOrderResponseMsg FromBytes(byte[] bytes)
        {
            CancelOrderResponseMsg msg = new CancelOrderResponseMsg();
            int offset = 0;
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.OrderId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Result = bytes[offset];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CancelAllOrdersRequestMsg
    {
        public byte Exchange;
        public const ushort Size = 1;

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Exchange);
            return buffer.ToArray();
        }

        public static CancelAllOrdersRequestMsg FromBytes(byte[] bytes)
        {
            CancelAllOrdersRequestMsg msg = new CancelAllOrdersRequestMsg();
            msg.Exchange = bytes[0];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CancelAllOrdersResponseMsg
    {
        public byte Exchange;
        public long Timestamp;
        public ushort OrderCount;
        public byte Result;

        public const ushort Size = sizeof(byte) + sizeof(long) + sizeof(ushort) + sizeof(byte);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Exchange);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte)), in Timestamp);
            MemoryMarshal.Write(buffer.Slice(sizeof(byte) + sizeof(long)), in OrderCount);
            MemoryMarshal.Write(
                buffer.Slice(sizeof(byte) + sizeof(long) + sizeof(ushort)),
                in Result
            );
            return buffer.ToArray();
        }

        public static CancelAllOrdersResponseMsg FromBytes(byte[] bytes)
        {
            CancelAllOrdersResponseMsg msg = new CancelAllOrdersResponseMsg();
            int offset = 0;
            msg.Exchange = bytes[offset++];
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.OrderCount = MemoryMarshal.Read<ushort>(bytes.AsSpan(offset, sizeof(ushort)));
            offset += sizeof(ushort);
            msg.Result = bytes[offset];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct OrderMsg
    {
        public ulong SeqId;
        public byte Exchange;
        public long Timestamp;
        public ulong OrderId;
        public uint InstrumentId;
        public OrderSideType Side;
        public OrderStatusType Status;
        public ulong OrderQuantity;
        public ulong OrderPrice;
        public ulong RemainingQuantity;
        public ulong FilledQuantity;
        public ulong FilledPrice;

        public const ushort Size =
            sizeof(long) + 7 * sizeof(ulong) + 3 * sizeof(byte) + sizeof(uint);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            int offset = 0;
            MemoryMarshal.Write(buffer.Slice(offset), in SeqId);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in Exchange);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in Timestamp);
            offset += sizeof(long);
            MemoryMarshal.Write(buffer.Slice(offset), in OrderId);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in InstrumentId);
            offset += sizeof(uint);
            MemoryMarshal.Write(buffer.Slice(offset), in Side);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in Status);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in OrderQuantity);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in OrderPrice);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in RemainingQuantity);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in FilledQuantity);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in FilledPrice);
            return buffer.ToArray();
        }

        public static OrderMsg FromBytes(byte[] bytes)
        {
            OrderMsg msg = new OrderMsg();
            int offset = 0;
            msg.SeqId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Exchange = bytes[offset++];
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.OrderId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.InstrumentId = MemoryMarshal.Read<uint>(bytes.AsSpan(offset, sizeof(uint)));
            offset += sizeof(uint);
            msg.Side = (OrderSideType)bytes[offset++];
            msg.Status = (OrderStatusType)bytes[offset++];
            msg.OrderQuantity = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.OrderPrice = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.RemainingQuantity = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.FilledQuantity = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.FilledPrice = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct DepthOfBookMsg
    {
        public ulong SeqId;
        public long Timestamp;
        public uint InstrumentId;
        public byte Exchange;

        public byte BidCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 10)]
        public ulong[] BidPrice;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 10)]
        public ulong[] BidQuantity;

        public byte AskCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 10)]
        public ulong[] AskPrice;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 10)]
        public ulong[] AskQuantity;

        public const ushort Size =
            sizeof(ulong) + sizeof(long) + sizeof(uint) + sizeof(byte) * 3 + sizeof(ulong) * 40;

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            int offset = 0;
            MemoryMarshal.Write(buffer.Slice(offset), in SeqId);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in Timestamp);
            offset += sizeof(long);
            MemoryMarshal.Write(buffer.Slice(offset), in InstrumentId);
            offset += sizeof(uint);
            MemoryMarshal.Write(buffer.Slice(offset), in Exchange);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in BidCount);
            offset += sizeof(byte);
            for (int i = 0; i < 10; i++)
            {
                if (i >= BidCount)
                {
                    MemoryMarshal.Write(buffer.Slice(offset), 0ul);
                    offset += sizeof(ulong);
                    continue;
                }
                MemoryMarshal.Write(buffer.Slice(offset), in BidPrice[i]);
                offset += sizeof(ulong);
            }
            for (int i = 0; i < 10; i++)
            {
                if (i >= BidCount)
                {
                    MemoryMarshal.Write(buffer.Slice(offset), 0ul);
                    offset += sizeof(ulong);
                    continue;
                }
                MemoryMarshal.Write(buffer.Slice(offset), in BidQuantity[i]);
                offset += sizeof(ulong);
            }
            MemoryMarshal.Write(buffer.Slice(offset), in AskCount);
            offset += sizeof(byte);
            for (int i = 0; i < 10; i++)
            {
                if (i >= AskCount)
                {
                    MemoryMarshal.Write(buffer.Slice(offset), 0ul);
                    offset += sizeof(ulong);
                    continue;
                }
                MemoryMarshal.Write(buffer.Slice(offset), in AskPrice[i]);
                offset += sizeof(ulong);
            }
            for (int i = 0; i < 10; i++)
            {
                if (i >= AskCount)
                {
                    MemoryMarshal.Write(buffer.Slice(offset), 0ul);
                    offset += sizeof(ulong);
                    continue;
                }
                MemoryMarshal.Write(buffer.Slice(offset), in AskQuantity[i]);
                offset += sizeof(ulong);
            }
            return buffer.ToArray();
        }

        public static DepthOfBookMsg FromBytes(byte[] bytes)
        {
            DepthOfBookMsg msg = new DepthOfBookMsg();
            int offset = 0;
            msg.SeqId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.InstrumentId = MemoryMarshal.Read<uint>(bytes.AsSpan(offset, sizeof(uint)));
            offset += sizeof(uint);
            msg.Exchange = bytes[offset++];
            msg.BidCount = bytes[offset++];
            msg.BidPrice = new ulong[10];
            for (int i = 0; i < 10; i++)
            {
                msg.BidPrice[i] = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
                offset += sizeof(ulong);
            }
            msg.BidQuantity = new ulong[10];
            for (int i = 0; i < 10; i++)
            {
                msg.BidQuantity[i] = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
                offset += sizeof(ulong);
            }
            msg.AskCount = bytes[offset++];
            msg.AskPrice = new ulong[10];
            for (int i = 0; i < 10; i++)
            {
                msg.AskPrice[i] = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
                offset += sizeof(ulong);
            }
            msg.AskQuantity = new ulong[10];
            for (int i = 0; i < 10; i++)
            {
                msg.AskQuantity[i] = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
                offset += sizeof(ulong);
            }
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct TradeMsg
    {
        public ulong SeqId;
        public long Timestamp;
        public uint InstrumentId;
        public byte Exchange;
        public ulong Price;
        public ulong Quantity;
        public OrderSideType Side;

        public const ushort Size =
            sizeof(ulong) * 3 + sizeof(long) + sizeof(uint) + sizeof(byte) * 2;

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            int offset = 0;
            MemoryMarshal.Write(buffer.Slice(offset), in SeqId);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in Timestamp);
            offset += sizeof(long);
            MemoryMarshal.Write(buffer.Slice(offset), in InstrumentId);
            offset += sizeof(uint);
            MemoryMarshal.Write(buffer.Slice(offset), in Exchange);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in Price);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in Quantity);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in Side);
            return buffer.ToArray();
        }

        public static TradeMsg FromBytes(byte[] bytes)
        {
            TradeMsg msg = new TradeMsg();
            int offset = 0;
            msg.SeqId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.InstrumentId = MemoryMarshal.Read<uint>(bytes.AsSpan(offset, sizeof(uint)));
            offset += sizeof(uint);
            msg.Exchange = bytes[offset++];
            msg.Price = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Quantity = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Side = (OrderSideType)bytes[offset++];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CandlestickMsg
    {
        public ulong SeqId;
        public long Timestamp;
        public uint InstrumentId;
        public byte Exchange;
        public TimeframeType Timeframe;
        public long StartTime;
        public long EndTime;
        public ulong OpenPrice;
        public ulong HighPrice;
        public ulong LowPrice;
        public ulong ClosePrice;
        public ulong BaseVolume;
        public ulong QuoteVolume;

        public const ushort Size =
            sizeof(ulong) * 7 * +sizeof(long) * 3 + sizeof(uint) + sizeof(byte) * 2;

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            int offset = 0;
            MemoryMarshal.Write(buffer.Slice(offset), in SeqId);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in Timestamp);
            offset += sizeof(long);
            MemoryMarshal.Write(buffer.Slice(offset), in InstrumentId);
            offset += sizeof(uint);
            MemoryMarshal.Write(buffer.Slice(offset), in Exchange);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in Timeframe);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in StartTime);
            offset += sizeof(long);
            MemoryMarshal.Write(buffer.Slice(offset), in EndTime);
            offset += sizeof(long);
            MemoryMarshal.Write(buffer.Slice(offset), in OpenPrice);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in HighPrice);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in LowPrice);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in ClosePrice);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in BaseVolume);
            offset += sizeof(ulong);
            MemoryMarshal.Write(buffer.Slice(offset), in QuoteVolume);
            return buffer.ToArray();
        }

        public static CandlestickMsg FromBytes(byte[] bytes)
        {
            CandlestickMsg msg = new CandlestickMsg();
            int offset = 0;
            msg.SeqId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Timestamp = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.InstrumentId = MemoryMarshal.Read<uint>(bytes.AsSpan(offset, sizeof(uint)));
            offset += sizeof(uint);
            msg.Exchange = bytes[offset++];
            msg.Timeframe = (TimeframeType)bytes[offset++];
            msg.StartTime = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.EndTime = MemoryMarshal.Read<long>(bytes.AsSpan(offset, sizeof(long)));
            offset += sizeof(long);
            msg.OpenPrice = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.HighPrice = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.LowPrice = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.ClosePrice = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.BaseVolume = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.QuoteVolume = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SubscribeSymbolRequestMsg
    {
        public byte Exchange;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
        public string Symbol;

        public byte SubscriptionCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public SubscriptionType[] Subscriptions;

        public const ushort Size = sizeof(byte) + 16 + sizeof(byte) + 32; // 1 + 16 + 1 + 32 = 50

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            int offset = 0;
            MemoryMarshal.Write(buffer.Slice(offset), in Exchange);
            offset += sizeof(byte);
            if (!string.IsNullOrEmpty(Symbol))
            {
                Encoding.ASCII.GetBytes(Symbol.AsSpan(), buffer.Slice(offset, 16));
            }
            offset += 16;
            MemoryMarshal.Write(buffer.Slice(offset), in SubscriptionCount);
            offset += sizeof(byte);
            for (int i = 0; i < 32; i++)
            {
                if (i >= SubscriptionCount)
                {
                    MemoryMarshal.Write(buffer.Slice(offset), (byte)0);
                    offset += sizeof(byte);
                    continue;
                }
                MemoryMarshal.Write(buffer.Slice(offset), in Subscriptions[i]);
                offset += sizeof(byte);
            }
            return buffer.ToArray();
        }

        public static SubscribeSymbolRequestMsg FromBytes(byte[] bytes)
        {
            SubscribeSymbolRequestMsg msg = new SubscribeSymbolRequestMsg();
            int offset = 0;
            msg.Exchange = bytes[offset++];
            msg.Symbol = Encoding.ASCII.GetString(bytes, 1, 16).TrimEnd('\0');
            offset += 16;
            msg.SubscriptionCount = bytes[offset++];
            msg.Subscriptions = new SubscriptionType[32];
            for (int i = 0; i < 32; i++)
            {
                msg.Subscriptions[i] = (SubscriptionType)bytes[offset + i];
            }
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct SubscribeSymbolResponseMsg
    {
        public uint InstrumentId;
        public byte Exchange;
        public InstrumentType InstrumentType;

        public byte SubscriptionCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] SubscriptionResults;

        public const ushort Size = sizeof(uint) + sizeof(byte) * 35; // 4 + 1 + 1 + 1 + 32 = 39

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            int offset = 0;
            MemoryMarshal.Write(buffer.Slice(offset), in InstrumentId);
            offset += sizeof(uint);
            MemoryMarshal.Write(buffer.Slice(offset), in Exchange);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in InstrumentType);
            offset += sizeof(byte);
            MemoryMarshal.Write(buffer.Slice(offset), in SubscriptionCount);
            offset += sizeof(byte);
            for (int i = 0; i < 32; i++)
            {
                if (i >= SubscriptionCount || SubscriptionResults == null)
                {
                    MemoryMarshal.Write(buffer.Slice(offset), (byte)0);
                }
                else
                {
                    MemoryMarshal.Write(buffer.Slice(offset), in SubscriptionResults[i]);
                }
                offset += sizeof(byte);
            }
            return buffer.ToArray();
        }

        public static SubscribeSymbolResponseMsg FromBytes(byte[] bytes)
        {
            SubscribeSymbolResponseMsg msg = new SubscribeSymbolResponseMsg();
            int offset = 0;
            msg.InstrumentId = MemoryMarshal.Read<uint>(bytes.AsSpan(offset, sizeof(uint)));
            offset += sizeof(uint);
            msg.Exchange = bytes[offset++];
            msg.InstrumentType = (InstrumentType)bytes[offset++];
            msg.SubscriptionCount = bytes[offset++];
            msg.SubscriptionResults = new byte[32];
            for (int i = 0; i < 32; i++)
            {
                msg.SubscriptionResults[i] = bytes[offset + i];
            }
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct UnsubscribeSymbolRequestMsg
    {
        public uint InstrumentId;
        public byte Exchange;

        public const ushort Size = sizeof(uint) + sizeof(byte);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in InstrumentId);
            MemoryMarshal.Write(buffer.Slice(sizeof(uint)), in Exchange);
            return buffer.ToArray();
        }

        public static UnsubscribeSymbolRequestMsg FromBytes(byte[] bytes)
        {
            UnsubscribeSymbolRequestMsg msg = new UnsubscribeSymbolRequestMsg();
            int offset = 0;
            msg.InstrumentId = MemoryMarshal.Read<uint>(bytes.AsSpan(offset, sizeof(uint)));
            offset += sizeof(uint);
            msg.Exchange = bytes[offset];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct UnsubscribeSymbolResponseMsg
    {
        public byte SubscriptionCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] SubscriptionResults;

        public const ushort Size = sizeof(byte) + 32; // 1 + 32 = 33

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            int offset = 0;
            MemoryMarshal.Write(buffer.Slice(offset), in SubscriptionCount);
            offset += sizeof(byte);
            for (int i = 0; i < 32; i++)
            {
                if (i >= SubscriptionCount || SubscriptionResults == null)
                {
                    MemoryMarshal.Write(buffer.Slice(offset), (byte)0);
                }
                else
                {
                    MemoryMarshal.Write(buffer.Slice(offset), in SubscriptionResults[i]);
                }
                offset += sizeof(byte);
            }
            return buffer.ToArray();
        }

        public static UnsubscribeSymbolResponseMsg FromBytes(byte[] bytes)
        {
            UnsubscribeSymbolResponseMsg msg = new UnsubscribeSymbolResponseMsg();
            int offset = 0;
            msg.SubscriptionCount = bytes[offset++];
            msg.SubscriptionResults = new byte[32];
            for (int i = 0; i < 32; i++)
            {
                msg.SubscriptionResults[i] = bytes[offset + i];
            }
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct StartSessionRequestMsg
    {
        public byte Exchange;

        public const ushort Size = sizeof(byte);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Exchange);
            return buffer.ToArray();
        }

        public static StartSessionRequestMsg FromBytes(byte[] bytes)
        {
            StartSessionRequestMsg msg = new StartSessionRequestMsg();
            msg.Exchange = bytes[0];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct StartSessionResponseMsg
    {
        public ulong SessionId;
        public byte Result;

        public const ushort Size = sizeof(ulong) + sizeof(byte);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in SessionId);
            MemoryMarshal.Write(buffer.Slice(sizeof(ulong)), in Result);
            return buffer.ToArray();
        }

        public static StartSessionResponseMsg FromBytes(byte[] bytes)
        {
            StartSessionResponseMsg msg = new StartSessionResponseMsg();
            int offset = 0;
            msg.SessionId = MemoryMarshal.Read<ulong>(bytes.AsSpan(offset, sizeof(ulong)));
            offset += sizeof(ulong);
            msg.Result = bytes[offset];
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct EndSessionRequestMsg
    {
        public ulong SessionId;

        public const ushort Size = sizeof(ulong);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in SessionId);
            return buffer.ToArray();
        }

        public static EndSessionRequestMsg FromBytes(byte[] bytes)
        {
            EndSessionRequestMsg msg = new EndSessionRequestMsg();
            msg.SessionId = MemoryMarshal.Read<ulong>(bytes.AsSpan(0, sizeof(ulong)));
            return msg;
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct EndSessionResponseMsg
    {
        public byte Result;

        public const ushort Size = sizeof(byte);

        public byte[] ToBytes()
        {
            Span<byte> buffer = stackalloc byte[Size];
            MemoryMarshal.Write(buffer, in Result);
            return buffer.ToArray();
        }

        public static EndSessionResponseMsg FromBytes(byte[] bytes)
        {
            EndSessionResponseMsg msg = new EndSessionResponseMsg();
            msg.Result = bytes[0];
            return msg;
        }
    }
}
