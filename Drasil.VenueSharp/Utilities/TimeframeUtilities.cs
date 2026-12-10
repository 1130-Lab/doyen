/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models;
using Drasil.VenueSharp.Messages;

namespace Drasil.VenueSharp.Utilities
{
    internal static class TimeframeUtilities
    {
        public static CECandlestickTimeFrame GetCETimframeFromPeriodSeconds(int periodSeconds) =>
            periodSeconds switch
            {
                60 => CECandlestickTimeFrame.OneMinute,
                300 => CECandlestickTimeFrame.FiveMinutes,
                900 => CECandlestickTimeFrame.FifteenMinutes,
                3600 => CECandlestickTimeFrame.OneHour,
                14400 => CECandlestickTimeFrame.FourHours,
                86400 => CECandlestickTimeFrame.OneDay,
                _ => CECandlestickTimeFrame.None,
            };

        public static TimeframeType GetTimframeFromMs(long ms)
        {
            if (ms <= TimeSpan.MillisecondsPerMinute)
            {
                return TimeframeType.OneMinute;
            }
            if (ms <= TimeSpan.MillisecondsPerMinute * 5)
            {
                return TimeframeType.FiveMinutes;
            }
            if (ms <= TimeSpan.MillisecondsPerMinute * 15)
            {
                return TimeframeType.FifteenMinutes;
            }
            if (ms <= TimeSpan.MillisecondsPerHour)
            {
                return TimeframeType.OneHour;
            }
            if (ms <= TimeSpan.MillisecondsPerHour * 4)
            {
                return TimeframeType.FourHours;
            }
            if (ms <= TimeSpan.MillisecondsPerDay)
            {
                return TimeframeType.OneDay;
            }
            return TimeframeType.Unknown;
        }

        public static int GetSubscriptionPeriodSeconds(SubscriptionType subType) =>
            subType switch
            {
                SubscriptionType.Candlesticks_OneMinute => 60,
                SubscriptionType.Candlesticks_FiveMinutes => 300,
                SubscriptionType.Candlesticks_FifteenMinutes => 900,
                SubscriptionType.Candlesticks_OneHour => 3600,
                SubscriptionType.Candlesticks_FourHours => 14400,
                SubscriptionType.Candlesticks_OneDay => 86400,
                _ => 60,
            };
    }
}
