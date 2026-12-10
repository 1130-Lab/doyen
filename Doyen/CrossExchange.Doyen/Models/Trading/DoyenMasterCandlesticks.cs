/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace CrossExchange.Doyen.Models
{
    internal class DoyenMasterCandlestickTable
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenMasterCandlestickTable>();
        
        internal enum AddOrUpdateResult
        {
            Unknown,
            Added,
            Updated,
            Unchanged
        }
        internal Dictionary<DateTimeOffset, CECandlestick> Candles { get; }

        internal DoyenMasterCandlestickTable(string symbol, CEExchangeType exchange)
        {
            Candles = new Dictionary<DateTimeOffset, CECandlestick>();
            _logger.Debug("Created candlestick table for {Symbol} on {Exchange}", symbol, exchange);
        }

        internal AddOrUpdateResult AddOrUpdate(CECandlestick candle)
        {
            if(candle.Open == 0 || candle.Close == 0 || candle.High == 0 || candle.Low == 0)
            {
                return AddOrUpdateResult.Unchanged;
            }
            if (Candles.TryGetValue(candle.StartTime, out var existingCandle))
            {
                existingCandle.Open = candle.Open;
                existingCandle.Close = candle.Close;
                existingCandle.High = candle.High;
                existingCandle.Low = candle.Low;
                existingCandle.ReceivedTimestamp = candle.ReceivedTimestamp;
                existingCandle.QuoteVolume = candle.QuoteVolume;
                existingCandle.BaseVolume = candle.BaseVolume;
                return AddOrUpdateResult.Updated;
            }
            else
            {
                Candles.Add(candle.StartTime, candle);
                return AddOrUpdateResult.Added;
            }
        }

        internal CECandlestick? GetCandle(DateTimeOffset startTime)
        {
            if (Candles.TryGetValue(startTime, out var candle))
            {
                return candle;
            }
            return null;
        }
    }

    internal class DoyenMasterCandlesticks
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenMasterCandlesticks>();
        
        internal event CandlestickUpdate? CandlestickUpdateEvent;
        internal delegate void CandlestickUpdate(CECandlestick data);

        internal event RequestReloadHistoricalCandles? RequestReloadHistoricalCandlesEvent;
        internal delegate void RequestReloadHistoricalCandles(string symbol, CECandlestickTimeFrame timeframe);

        private SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        private HashSet<DateTimeOffset> _historicalCandleTimes { get; } = new HashSet<DateTimeOffset>();
        private Dictionary<DateTimeOffset, CECandlestick> _averagedCandlesticks = new Dictionary<DateTimeOffset, CECandlestick>();
        private readonly string _symbol;
        private readonly SymbolSettings _symbolSettings;
        private readonly CECandlestickTimeFrame _timeframe;
        internal Dictionary<CEExchangeType, DoyenMasterCandlestickTable> CandlesticksByExchangeTable { get; }
        internal DateTimeOffset LatestCandleTime { get; private set; } = DateTimeOffset.MinValue;
        internal string HashKey { get; }
        internal DoyenMasterCandlesticks(string symbol, CECandlestickTimeFrame timeframe)
        {
            CandlesticksByExchangeTable = new Dictionary<CEExchangeType, DoyenMasterCandlestickTable>();
            HashKey = GetHashKey(symbol, timeframe);
            _symbol = symbol;
            if(ConfigurationController.Instance.SymbolConfiguration == null)
            {
                _logger.Error("ConfigurationController.Instance.SymbolConfiguration is null when creating DoyenMasterCandlesticks for {Symbol}", symbol);
                throw new InvalidOperationException("Symbol configuration is not initialized.");
            }
            _symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(symbol);
            _symbolSettings.SymbolSettingsChanged += _symbolSettings_SymbolSettingsChanged;
            _timeframe = timeframe;
            _logger.Debug("Created DoyenMasterCandlesticks for {Symbol} with timeframe {Timeframe}", symbol, timeframe);
        }

        private void _symbolSettings_SymbolSettingsChanged(SymbolSettings settings)
        {
            RequestReloadHistoricalCandlesEvent?.Invoke(_symbol, _timeframe);
        }

        internal static string GetHashKey(string symbol, CECandlestickTimeFrame timeframe)
        {
            return $"{symbol}_{timeframe}";
        }

        internal void Update(CECandlestick candle)
        {
            AcquireLock();
            try
            {
                if (candle == null)
                {
                    _logger.Error("DoyenMasterCandlesticks.Update called with null candle for symbol {Symbol}", _symbol);
                    return;
                }
                if (candle.Symbol != _symbol)
                {
                    _logger.Error("DoyenMasterCandlesticks.Update called with candle for symbol {CandleSymbol} but expected {ExpectedSymbol}", candle.Symbol, _symbol);
                    return;
                }
                if (!CandlesticksByExchangeTable.TryGetValue(candle.Exchange, out DoyenMasterCandlestickTable? data) || data == null)
                {
                    data = new DoyenMasterCandlestickTable(candle.Symbol, candle.Exchange);
                    CandlesticksByExchangeTable.Add(candle.Exchange, data);
                    _logger.Debug("Added new candlestick table for exchange {Exchange} on symbol {Symbol}", candle.Exchange, _symbol);
                }

                if(data.AddOrUpdate(candle) == DoyenMasterCandlestickTable.AddOrUpdateResult.Added)
                {
                    _historicalCandleTimes.Add(candle.StartTime);
                }

                if (candle.StartTime > LatestCandleTime)
                {
                    LatestCandleTime = candle.StartTime;
                }
            }
            finally
            {
                ReleaseLock();
                CandlestickUpdateEvent?.Invoke(candle);
            }
        }

        internal List<CECandlestick> GetAveragedCandlesticks()
        {
            AcquireLock();
            try
            {
                _averagedCandlesticks.Clear();
                var candlesticks = new List<CECandlestick>();
                CECandlestick averagedCandle = new CECandlestick()
                {
                    Exchange = CEExchangeType.All,
                    Symbol = _symbol,
                    Timeframe = _timeframe
                };
                foreach (var time in _historicalCandleTimes)
                {
                    if(_averagedCandlesticks.TryGetValue(time, out var existingCandle))
                    {
                        candlesticks.Add(existingCandle);
                        continue;
                    }
                    averagedCandle.StartTime = time;
                    averagedCandle.EndTime = time.AddSeconds(TimeframeHelper.GetTimeFrameSeconds(_timeframe));
                    averagedCandle.Open = 0;
                    averagedCandle.Close = 0;
                    averagedCandle.High = 0;
                    averagedCandle.Low = 0;
                    averagedCandle.BaseVolume = 0;
                    averagedCandle.QuoteVolume = 0;
                    averagedCandle.ReceivedTimestamp = averagedCandle.EndTime.AddSeconds(-1);
                    int ohlcs = 0;
                    int volumes = 0;
                    foreach (var exchangeCandleTable in CandlesticksByExchangeTable.Values)
                    {
                        CECandlestick? exchangeCandle = exchangeCandleTable.GetCandle(time);
                        if (exchangeCandle != null)
                        {
                            if (exchangeCandle.Open > 0 && exchangeCandle.Close > 0 && exchangeCandle.High > 0 && exchangeCandle.Low > 0)
                            {
                                ohlcs++;
                                averagedCandle.Open += exchangeCandle.Open;
                                averagedCandle.Close += exchangeCandle.Close;
                                if (_symbolSettings.AverageHighLowCandles)
                                {
                                    averagedCandle.High += exchangeCandle.High;
                                    averagedCandle.Low += exchangeCandle.Low;
                                }
                                else
                                {
                                    if (exchangeCandle.Close > averagedCandle.High || averagedCandle.High == 0)
                                        averagedCandle.High = exchangeCandle.High;
                                    if (exchangeCandle.Close < averagedCandle.Low || averagedCandle.Low == 0)
                                        averagedCandle.Low = exchangeCandle.Low;
                                }
                            }
                            if (exchangeCandle.BaseVolume > 0 && exchangeCandle.QuoteVolume > 0)
                            {
                                volumes++;
                                averagedCandle.BaseVolume += exchangeCandle.BaseVolume;
                                averagedCandle.QuoteVolume += exchangeCandle.QuoteVolume;
                            }
                        }
                    }
                    decimal ohlcDivisor = ohlcs > 0 ? ohlcs : 1.0m;
                    averagedCandle.Open /= ohlcDivisor;
                    averagedCandle.Close /= ohlcDivisor;
                    if(_symbolSettings.AverageHighLowCandles)
                    {
                        averagedCandle.High /= ohlcDivisor;
                        averagedCandle.Low /= ohlcDivisor;
                    }

                    decimal volumeDivisor = volumes > 0 ? volumes : 1.0m;
                    averagedCandle.BaseVolume /= volumeDivisor;
                    averagedCandle.QuoteVolume /= volumeDivisor;
                    if (averagedCandle.Open == 0 || averagedCandle.Close == 0) continue;
                    var candleClone = averagedCandle.Clone();
                    candlesticks.Add(candleClone);
                    _averagedCandlesticks[time] = candleClone;
                }
                return candlesticks.OrderBy(t => t.StartTime).ToList();
            }
            finally
            {
                ReleaseLock();
            }
        }

        internal CECandlestick GetAveragedCandlestick(DateTimeOffset startTime)
        {
            AcquireLock();
            try
            {
                if(!_averagedCandlesticks.TryGetValue(startTime, out var existingCandle))
                {
                    existingCandle = new CECandlestick()
                    {
                        Exchange = CEExchangeType.All,
                        Symbol = _symbol,
                        Timeframe = _timeframe
                    };
                    _averagedCandlesticks[startTime] = existingCandle;
                }
                existingCandle.StartTime = startTime;
                existingCandle.EndTime = startTime.AddSeconds(TimeframeHelper.GetTimeFrameSeconds(_timeframe));
                existingCandle.Open = 0;
                existingCandle.Close = 0;
                existingCandle.High = 0;
                existingCandle.Low = 0;
                existingCandle.BaseVolume = 0;
                existingCandle.QuoteVolume = 0;
                existingCandle.ReceivedTimestamp = DateTime.UtcNow;
                int ohlcs = 0;
                int volumes = 0;
                foreach (var exchangeCandleTable in CandlesticksByExchangeTable.Values)
                {
                    CECandlestick? exchangeCandle = exchangeCandleTable.GetCandle(startTime);
                    if (exchangeCandle != null)
                    {
                        if (exchangeCandle.Open > 0 && exchangeCandle.Close > 0 && exchangeCandle.High > 0 && exchangeCandle.Low > 0)
                        {
                            ohlcs++;
                            existingCandle.Open += exchangeCandle.Open;
                            existingCandle.Close += exchangeCandle.Close;
                            if (_symbolSettings.AverageHighLowCandles)
                            {
                                existingCandle.High += exchangeCandle.High;
                                existingCandle.Low += exchangeCandle.Low;
                            }
                            else
                            {
                                if (exchangeCandle.Close > existingCandle.High || existingCandle.High == 0)
                                    existingCandle.High = exchangeCandle.High;
                                if (exchangeCandle.Close < existingCandle.Low || existingCandle.Low == 0)
                                    existingCandle.Low = exchangeCandle.Low;
                            }
                        }
                        if (exchangeCandle.BaseVolume > 0 && exchangeCandle.QuoteVolume > 0)
                        {
                            volumes++;
                            existingCandle.BaseVolume += exchangeCandle.BaseVolume;
                            existingCandle.QuoteVolume += exchangeCandle.QuoteVolume;
                        }
                    }
                }
                decimal ohlcDivisor = ohlcs > 0 ? ohlcs : 1.0m;
                existingCandle.Open /= ohlcDivisor;
                existingCandle.Close /= ohlcDivisor;
                if (_symbolSettings.AverageHighLowCandles)
                {
                    existingCandle.High /= ohlcDivisor;
                    existingCandle.Low /= ohlcDivisor;
                }

                decimal volumeDivisor = volumes > 0 ? volumes : 1.0m;
                existingCandle.BaseVolume /= volumeDivisor;
                existingCandle.QuoteVolume /= volumeDivisor;

                return existingCandle;
            }
            finally
            {
                ReleaseLock();
            }
        }

        public void Clear()
        {
            AcquireLock();
            try
            {
                CandlesticksByExchangeTable.Clear();
                _historicalCandleTimes.Clear();
                _averagedCandlesticks.Clear();
                LatestCandleTime = DateTime.MinValue;
                _logger.Debug("Cleared all candlestick data for {Symbol}", _symbol);
            }
            finally
            {
                ReleaseLock();
            }
        }

        internal void AcquireLock()
        {
            _lock.Wait();
        }

        internal void ReleaseLock()
        {
            _lock.Release();
        }
    }
}
