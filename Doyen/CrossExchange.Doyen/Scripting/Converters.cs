/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Doyen.gRPC.Algorithms;
using Doyen.gRPC.Common;
using System.Collections.Generic;

namespace CrossExchange.Doyen.Scripting
{
    internal class Converters
    {
        public static Dictionary<int, Timeframe> CeTimeframesBySeconds = new Dictionary<int, Timeframe>()
        {
            { 60, Timeframe.OneMinute },
            { 60 * 5, Timeframe.FiveMinutes },
            { 60 * 15, Timeframe.FifteenMinutes },
            { 60 * 60, Timeframe.OneHour },
            { 60 * 60 * 4, Timeframe.FourHour },
            { 60 * 60 * 24, Timeframe.OneDay }
        };

        public static Dictionary<CECandlestickTimeFrame, Timeframe> CeTimeframesByEnum = new Dictionary<CECandlestickTimeFrame, Timeframe>()
        {
            { CECandlestickTimeFrame.OneMinute, Timeframe.OneMinute },
            { CECandlestickTimeFrame.FiveMinutes, Timeframe.FiveMinutes },
            { CECandlestickTimeFrame.FifteenMinutes, Timeframe.FifteenMinutes },
            { CECandlestickTimeFrame.OneHour, Timeframe.OneHour },
            { CECandlestickTimeFrame.FourHours, Timeframe.FourHour },
            { CECandlestickTimeFrame.OneDay, Timeframe.OneDay }
        };

        public static Dictionary<Timeframe, CECandlestickTimeFrame> GrpcTimeframes = new Dictionary<Timeframe, CECandlestickTimeFrame>()
        {
            { Timeframe.OneMinute, CECandlestickTimeFrame.OneMinute },
            { Timeframe.FiveMinutes, CECandlestickTimeFrame.FiveMinutes },
            { Timeframe.FifteenMinutes, CECandlestickTimeFrame.FifteenMinutes },
            { Timeframe.OneHour, CECandlestickTimeFrame.OneHour },
            { Timeframe.FourHour, CECandlestickTimeFrame.FourHours },
            { Timeframe.OneDay, CECandlestickTimeFrame.OneDay }
        };

        public static Dictionary<DoyenExchange, CEExchangeType> GrpcExchanges = new Dictionary<DoyenExchange, CEExchangeType>()
        {
            { DoyenExchange.ExchangeBinanceus, CEExchangeType.BinanceUS },
            { DoyenExchange.ExchangeKraken, CEExchangeType.Kraken },
            { DoyenExchange.ExchangeGemini, CEExchangeType.Gemini },
            { DoyenExchange.ExchangeCoinbase, CEExchangeType.Coinbase },
            { DoyenExchange.ExchangeCryptocom, CEExchangeType.CryptoCom },
            { DoyenExchange.ExchangeAll, CEExchangeType.All }
        };

        public static Dictionary<CEExchangeType, DoyenExchange> CeExchanges = new Dictionary<CEExchangeType, DoyenExchange>()
        {
            { CEExchangeType.BinanceUS, DoyenExchange.ExchangeBinanceus },
            { CEExchangeType.Kraken, DoyenExchange.ExchangeKraken },
            { CEExchangeType.Gemini, DoyenExchange.ExchangeGemini },
            { CEExchangeType.Coinbase , DoyenExchange.ExchangeCoinbase },
            { CEExchangeType.CryptoCom , DoyenExchange.ExchangeCryptocom },
            { CEExchangeType.All , DoyenExchange.ExchangeAll }
        };

        public static Dictionary<CEOrderStatus, OrderStatus> GrpcOrderStatuses = new Dictionary<CEOrderStatus, OrderStatus>()
        {
            { CEOrderStatus.Open, OrderStatus.Open },
            { CEOrderStatus.PartiallyFilled, OrderStatus.PartialFilled },
            { CEOrderStatus.Filled, OrderStatus.Filled },
            { CEOrderStatus.Cancelled, OrderStatus.Cancelled },
            { CEOrderStatus.Rejected, OrderStatus.Rejected }
        };
    }
}
