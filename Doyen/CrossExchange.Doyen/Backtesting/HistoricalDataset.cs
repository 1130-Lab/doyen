/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CrossExchange.Doyen.Backtesting
{
    /// <summary>
    /// Represents a single candlestick entry as it appears in a historical JSON file.
    /// </summary>
    public class HistoricalCandle
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; } = string.Empty;

        [JsonPropertyName("open")]
        public decimal Open { get; set; }

        [JsonPropertyName("high")]
        public decimal High { get; set; }

        [JsonPropertyName("low")]
        public decimal Low { get; set; }

        [JsonPropertyName("close")]
        public decimal Close { get; set; }

        [JsonPropertyName("volume_base")]
        public decimal VolumeBase { get; set; }

        [JsonPropertyName("volume_quote")]
        public decimal VolumeQuote { get; set; }

        [JsonPropertyName("start_time")]
        public DateTimeOffset StartTime { get; set; }

        [JsonPropertyName("end_time")]
        public DateTimeOffset EndTime { get; set; }

        [JsonPropertyName("timeframe_seconds")]
        public int TimeframeSeconds { get; set; } = 60;

        internal CECandlestick ToCECandlestick()
        {
            return new CECandlestick
            {
                Symbol = Symbol,
                Open = Open,
                High = High,
                Low = Low,
                Close = Close,
                BaseVolume = VolumeBase,
                QuoteVolume = VolumeQuote,
                StartTime = StartTime,
                EndTime = EndTime,
                ReceivedTimestamp = StartTime,
                Exchange = CEExchangeType.Simulated,
            };
        }
    }

    /// <summary>
    /// Represents a single trade entry as it appears in a historical JSON file.
    /// </summary>
    public class HistoricalTrade
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; } = string.Empty;

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("size")]
        public decimal Size { get; set; }

        [JsonPropertyName("side")]
        public string Side { get; set; } = "Buy";

        [JsonPropertyName("timestamp")]
        public DateTimeOffset Timestamp { get; set; }

        internal CETrade ToCETrade()
        {
            return new CETrade
            {
                Symbol = Symbol,
                Price = Price,
                Size = Size,
                Side = string.Equals(Side, "Buy", StringComparison.OrdinalIgnoreCase)
                    ? CETradeSide.Buy
                    : CETradeSide.Sell,
                Timestamp = Timestamp,
                Exchange = CEExchangeType.Simulated,
            };
        }
    }

    /// <summary>
    /// Represents a single order-book level as it appears in a historical JSON file.
    /// </summary>
    public class HistoricalBookLevel
    {
        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("size")]
        public decimal Size { get; set; }
    }

    /// <summary>
    /// Represents a single order-book snapshot as it appears in a historical JSON file.
    /// </summary>
    public class HistoricalBook
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; } = string.Empty;

        [JsonPropertyName("timestamp")]
        public DateTimeOffset Timestamp { get; set; }

        [JsonPropertyName("bids")]
        public List<HistoricalBookLevel> Bids { get; set; } = new();

        [JsonPropertyName("asks")]
        public List<HistoricalBookLevel> Asks { get; set; } = new();

        internal CEBook ToCEBook()
        {
            var book = new CEBook(CEExchangeType.Simulated)
            {
                Symbol = Symbol,
                LastUpdate = Timestamp.UtcDateTime,
            };
            foreach (var bid in Bids)
                book.AddOrUpdateBid(CEExchangeType.Simulated, Symbol, bid.Price, bid.Size);
            foreach (var ask in Asks)
                book.AddOrUpdateAsk(CEExchangeType.Simulated, Symbol, ask.Price, ask.Size);
            return book;
        }
    }

    /// <summary>
    /// Top-level container for a historical data JSON file.
    /// Supports any mix of candles, trades, and book snapshots.
    /// </summary>
    public class HistoricalDataset
    {
        [JsonPropertyName("candles")]
        public List<HistoricalCandle> Candles { get; set; } = new();

        [JsonPropertyName("trades")]
        public List<HistoricalTrade> Trades { get; set; } = new();

        [JsonPropertyName("books")]
        public List<HistoricalBook> Books { get; set; } = new();
    }
}

