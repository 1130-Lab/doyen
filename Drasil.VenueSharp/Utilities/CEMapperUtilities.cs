/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Collections.ObjectModel;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Drasil.VenueSharp.Messages;

namespace Drasil.VenueSharp.Utilities
{
    public static class CEMapperUtilities
    {
        public static readonly ReadOnlyDictionary<CEExchangeType, byte> ExchangeMap = new(
            new Dictionary<CEExchangeType, byte>()
            {
                // Crypto
                { CEExchangeType.BinanceUS, (byte)WebsocketExchange.BinanceUS },
                { CEExchangeType.Kraken, (byte)WebsocketExchange.Kraken },
                { CEExchangeType.Gemini, (byte)WebsocketExchange.Gemini },
                { CEExchangeType.Coinbase, (byte)WebsocketExchange.Coinbase },
                { CEExchangeType.CryptoCom, (byte)WebsocketExchange.CryptoCom },
                // Stock
                { CEExchangeType.Lime, (byte)WebsocketExchange.Lime },
                { CEExchangeType.IBKR, (byte)WebsocketExchange.IBKR },
                { CEExchangeType.Schwab, (byte)WebsocketExchange.Schwab },
                // Mix
                { CEExchangeType.Cross, (byte)WebsocketExchange.Cross },
                { CEExchangeType.All, (byte)WebsocketExchange.All },
            }
        );

        public static readonly ReadOnlyDictionary<byte, CEExchangeType> ReverseExchangeMap = new(
            new Dictionary<byte, CEExchangeType>()
            {
                // Crypto
                { (byte)WebsocketExchange.BinanceUS, CEExchangeType.BinanceUS },
                { (byte)WebsocketExchange.Kraken, CEExchangeType.Kraken },
                { (byte)WebsocketExchange.Gemini, CEExchangeType.Gemini },
                { (byte)WebsocketExchange.Coinbase, CEExchangeType.Coinbase },
                { (byte)WebsocketExchange.CryptoCom, CEExchangeType.CryptoCom },
                // Stock
                { (byte)WebsocketExchange.Lime, CEExchangeType.Lime },
                { (byte)WebsocketExchange.IBKR, CEExchangeType.IBKR },
                { (byte)WebsocketExchange.Schwab, CEExchangeType.Schwab },
                // Mix
                { (byte)WebsocketExchange.Cross, CEExchangeType.Cross },
                { (byte)WebsocketExchange.All, CEExchangeType.All },
            }
        );

        // csharpier-ignore
        public static readonly ReadOnlyDictionary<CECandlestickTimeFrame, TimeframeType> CandlestickTimeFrameMap = new(
            new Dictionary<CECandlestickTimeFrame, TimeframeType>()
            {
                { CECandlestickTimeFrame.OneMinute, Drasil.VenueSharp.Messages.TimeframeType.OneMinute },
                { CECandlestickTimeFrame.FiveMinutes, Drasil.VenueSharp.Messages.TimeframeType.FiveMinutes },
                { CECandlestickTimeFrame.FifteenMinutes, Drasil.VenueSharp.Messages.TimeframeType.FifteenMinutes },
                { CECandlestickTimeFrame.OneHour, Drasil.VenueSharp.Messages.TimeframeType.OneHour },
                { CECandlestickTimeFrame.FourHours, Drasil.VenueSharp.Messages.TimeframeType.FourHours },
                { CECandlestickTimeFrame.OneDay, Drasil.VenueSharp.Messages.TimeframeType.OneDay },
            }
        );

        public static readonly ReadOnlyDictionary<CEOrderType, OrderType> OrderTypeMap = new(
            new Dictionary<CEOrderType, OrderType>()
            {
                { CEOrderType.Market, OrderType.Market },
                { CEOrderType.Limit, OrderType.Limit },
                { CEOrderType.StopMarket, OrderType.StopMarket },
                { CEOrderType.StopLimit, OrderType.StopLimit },
            }
        );

        public static readonly ReadOnlyDictionary<CEOrderStatus, OrderStatusType> OrderStatusMap =
            new(
                new Dictionary<CEOrderStatus, OrderStatusType>()
                {
                    { CEOrderStatus.Opening, OrderStatusType.Opening },
                    { CEOrderStatus.Open, OrderStatusType.Open },
                    { CEOrderStatus.PartiallyFilled, OrderStatusType.PartiallyFilled },
                    { CEOrderStatus.Filled, OrderStatusType.Filled },
                    { CEOrderStatus.Cancelling, OrderStatusType.Cancelling },
                    { CEOrderStatus.Cancelled, OrderStatusType.Cancelled },
                    { CEOrderStatus.Rejected, OrderStatusType.Rejected },
                    { CEOrderStatus.Expired, OrderStatusType.Expired },
                }
            );

        public static readonly ReadOnlyDictionary<CEOrderSide, OrderSideType> OrderSideMap = new(
            new Dictionary<CEOrderSide, OrderSideType>()
            {
                { CEOrderSide.BuyOpen, OrderSideType.BuyOpen },
                { CEOrderSide.SellClose, OrderSideType.SellClose },
            }
        );

        public static readonly ReadOnlyDictionary<CETradeSide, OrderSideType> TradeSideMap = new(
            new Dictionary<CETradeSide, OrderSideType>()
            {
                { CETradeSide.Buy, OrderSideType.BuyOpen },
                { CETradeSide.Sell, OrderSideType.SellClose },
            }
        );
    }
}
