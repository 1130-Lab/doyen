/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Backtesting
{
    /// <summary>
    /// Loads historical market data from a JSON file for use in backtesting.
    ///
    /// Expected JSON format (all sections are optional):
    /// <code>
    /// {
    ///   "candles": [
    ///     { "symbol": "BTC-USD", "open": 50000, "high": 51000, "low": 49000, "close": 50500,
    ///       "volume_base": 10.5, "volume_quote": 525000, "start_time": "2024-01-01T00:00:00Z",
    ///       "end_time": "2024-01-01T00:01:00Z", "timeframe_seconds": 60 }
    ///   ],
    ///   "trades": [
    ///     { "symbol": "BTC-USD", "price": 50100, "size": 0.1, "side": "Buy",
    ///       "timestamp": "2024-01-01T00:00:30Z" }
    ///   ],
    ///   "books": [
    ///     { "symbol": "BTC-USD", "timestamp": "2024-01-01T00:00:00Z",
    ///       "bids": [{ "price": 50000, "size": 1.0 }],
    ///       "asks": [{ "price": 50100, "size": 0.5 }] }
    ///   ]
    /// }
    /// </code>
    /// </summary>
    public static class HistoricalDataLoader
    {
        private static readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        };

        /// <summary>
        /// Loads and parses a historical data JSON file, returning a <see cref="ParsedHistoricalDataset"/>
        /// whose <c>Trades</c>, <c>Books</c>, and <c>Candles</c> lists are populated and ready to
        /// feed into <see cref="Doyen.Backtester.DoyenBacktest"/>.
        /// </summary>
        public static async Task<ParsedHistoricalDataset> LoadAsync(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Historical data file not found.", filePath);

            string json = await File.ReadAllTextAsync(filePath);
            var raw = JsonSerializer.Deserialize<HistoricalDataset>(json, _options)
                ?? throw new InvalidDataException("Failed to deserialize historical data file.");

            return new ParsedHistoricalDataset
            {
                Candles = raw.Candles.Select(c => c.ToCECandlestick()).ToList(),
                Trades  = raw.Trades.Select(t => t.ToCETrade()).ToList(),
                Books   = raw.Books.Select(b => b.ToCEBook()).ToList(),
            };
        }
    }

    /// <summary>
    /// Parsed historical data ready to be pushed into a <c>DoyenBacktest</c>.
    /// </summary>
    public class ParsedHistoricalDataset
    {
        public List<CECandlestick> Candles { get; init; } = new();
        public List<CETrade>       Trades  { get; init; } = new();
        public List<CEBook>        Books   { get; init; } = new();
    }
}

