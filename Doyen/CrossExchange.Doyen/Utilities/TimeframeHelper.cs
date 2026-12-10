/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models;
using System;

namespace CrossExchange.Doyen.Utilities
{
    internal class TimeframeHelper
    {
        internal static TimeSpan UtcOffset { get; } = DateTime.UtcNow - DateTime.Now;
        private static long _epochTicks = new DateTime(1970, 1, 1).Ticks;

        internal static long GetSeconds(DateTime dt)
        {
            return (dt.Ticks - _epochTicks) / TimeSpan.TicksPerSecond;
        }

        internal static int GetTimeFrameSeconds(CECandlestickTimeFrame timeframe)
        {
            return timeframe switch
            {
                CECandlestickTimeFrame.OneMinute => 60,
                CECandlestickTimeFrame.FiveMinutes => 300,
                CECandlestickTimeFrame.FifteenMinutes => 900,
                CECandlestickTimeFrame.OneHour => 3600,
                CECandlestickTimeFrame.FourHours => 14400,
                CECandlestickTimeFrame.OneDay => 86400,
                _ => throw new ArgumentOutOfRangeException(nameof(timeframe), $"Unsupported timeframe: {timeframe}"),
            };
        }
    }
}
