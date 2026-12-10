/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
namespace Doyen.Backtester.DrasilMessages
{
    public enum InstrumentType : ushort
    {
        Unknown = 0,
        Cryptocurrency = 1,
        Equity = 10,
        EquityOptionPut = 11,
        EquityOptionCall = 12,
        Future = 20,
    }

    public enum SubscriptionType : byte
    {
        Unknown = 0,
        OrderBook = 10,
        Trades = 20,
        Candlesticks_OneMinute = 60,
        Candlesticks_FiveMinutes = 65,
        Candlesticks_FifteenMinutes = 75,
        Candlesticks_OneHour = 120,
        Candlesticks_FourHours = 124,
        Candlesticks_OneDay = 200,
    }

    public enum TimeframeType : byte
    {
        Unknown = 0,
        OneMinute = 60,
        FiveMinutes = 65,
        FifteenMinutes = 75,
        OneHour = 120,
        FourHours = 124,
        OneDay = 200,
    }

    public enum OrderStatusType : byte
    {
        Unknown = 0,
        Opening = 1,
        Open = 2,
        PartiallyFilled = 10,
        Filled = 11,
        Cancelling = 20,
        Cancelled = 21,
        Rejected = 30,
        Expired = 40,
        HistoricalTrade = 128,
    }

    public enum OrderType : byte
    {
        Unknown = 0,
        Market = 1,
        Limit = 2,
        StopLimit = 3,
        StopMarket = 4,
    }

    public enum OrderSideType : byte
    {
        Unknown = 0,
        BuyOpen = 1,
        SellClose = 2,
    }
}
