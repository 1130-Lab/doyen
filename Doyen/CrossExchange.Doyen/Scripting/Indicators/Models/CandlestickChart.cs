/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Utilities;
using CrossExchange.Models.Enums;
using Doyen.gRPC.Indicators;
using ScottPlot;
using ScottPlot.Avalonia;
using ScottPlot.AxisPanels;
using ScottPlot.Plottables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace CrossExchange.Doyen.Scripting.Indicators.Models
{
    internal class CandlestickChart : IDoyenIndicatorChart
    {
        public IndicatorMessageType MessageType => IndicatorMessageType.MessageCandlestick;

        public CEExchangeType Exchange { get; }
        public AvaPlot AvaPlot { get; set; }
        public Dictionary<long, IndicatorData> CandlestickByStartTimeTable { get; set; }
        public TimeSpan Timespan { get; set; }
        public List<IPlottable> Plots { get; } = new List<IPlottable>();
        public SemaphoreSlim Lock { get; } = new SemaphoreSlim(1, 1);
        public DateTimeXAxis DateTimeXAxis { get; }
        private CandlestickPlot? _currentCandle = null;
        private OHLC _currentCandleData = new OHLC();
        private ScottPlot.Color? _upColor;
        private ScottPlot.Color? _downColor;

        public CandlestickChart(AvaPlot avaPlot, CEExchangeType exchange, Dictionary<long, IndicatorData> dataPointIdMap)
        {
            Exchange = exchange;
            AvaPlot = avaPlot;
            CandlestickByStartTimeTable = dataPointIdMap; 
            DateTimeXAxis = AvaPlot.Plot.Axes.GetXAxes().FirstOrDefault(axis => axis is ScottPlot.AxisPanels.DateTimeXAxis dateAxis) as DateTimeXAxis ?? throw new InvalidOperationException("AvaPlot must have a DateTimeXAxis.");
        }

        public void BatchUpdate(List<IndicatorData> data)
        {
            lock (AvaPlot.Plot.Sync)
            {
                _upColor = null;
                _downColor = null;
                List<OHLC> ohlcData = new List<OHLC>();
                for (int i = 0; i < data.Count; i++)
                {
                    var candleMessageData = data[i];
                    if(candleMessageData.CandlestickMessage.Open > candleMessageData.CandlestickMessage.Close && _downColor == null)
                    {
                        _downColor = ScottPlot.Color.FromColor(
                            System.Drawing.Color.FromArgb(candleMessageData.R, candleMessageData.G, candleMessageData.B)
                            );
                    }
                    else if(candleMessageData.CandlestickMessage.Open < candleMessageData.CandlestickMessage.Close && _upColor == null)
                    {
                        _upColor = ScottPlot.Color.FromColor(
                            System.Drawing.Color.FromArgb(candleMessageData.R, candleMessageData.G, candleMessageData.B)
                            );
                    }

                    DateTime startTime = candleMessageData.StartTimestamp.ToDateTimeOffset().LocalDateTime;
                    OHLC datapoint = new OHLC()
                    {
                        Open = candleMessageData.CandlestickMessage.Open,
                        High = candleMessageData.CandlestickMessage.High,
                        Low = candleMessageData.CandlestickMessage.Low,
                        Close = candleMessageData.CandlestickMessage.Close,
                        DateTime = startTime,
                        TimeSpan = Timespan
                    };
                    if (i > 0) datapoint.Open = ohlcData[i - 1].Close;
                    if (i == data.Count - 1)
                    {
                        _currentCandleData.Open = datapoint.Open;
                        _currentCandleData.High = datapoint.High;
                        _currentCandleData.Low = datapoint.Low;
                        _currentCandleData.Close = datapoint.Close;
                        _currentCandleData.DateTime = datapoint.DateTime;
                        _currentCandleData.TimeSpan = datapoint.TimeSpan;
                    }
                    else
                    {
                        ohlcData.Add(datapoint);
                    }
                }

                var candle = AvaPlot.Plot.Add.Candlestick(ohlcData.ToArray());
                Plots.Add(candle);
                _currentCandle = AvaPlot.Plot.Add.Candlestick(new OHLC[1] { _currentCandleData });
                if (_downColor != null)
                {
                    candle.FallingColor = _downColor.Value;
                    _currentCandle.FallingColor = _downColor.Value;
                }
                if (_upColor != null)
                {
                    candle.RisingColor = _upColor.Value;
                    _currentCandle.RisingColor = _upColor.Value;
                }
            }
        }

        public bool Update(IndicatorData data)
        {
            bool newPlot = false;
            Lock.Wait();
            try
            {
                lock (AvaPlot.Plot.Sync)
                {
                    if (Plots.Count == 0) return false;
                    DateTime startTime = data.StartTimestamp.ToDateTimeOffset().LocalDateTime;
                    OHLC datapoint = new OHLC()
                    {
                        Open = _currentCandle == null ? data.CandlestickMessage.Open : _currentCandleData.Open,
                        High = data.CandlestickMessage.High,
                        Low = data.CandlestickMessage.Low,
                        Close = data.CandlestickMessage.Close,
                        DateTime = startTime,
                        TimeSpan = Timespan
                    };
                    if (_currentCandle == null || !CandlestickByStartTimeTable.TryGetValue(data.StartTimestamp.Seconds, out var existingData))
                    {
                        CandlestickByStartTimeTable.Add(data.StartTimestamp.Seconds, data);
                        if (_currentCandle != null)
                        {
                            datapoint.Open = _currentCandle.Data.GetOHLCs()[0].Close;
                        }
                        _currentCandleData.Open = datapoint.Open;
                        _currentCandleData.High = datapoint.High;
                        _currentCandleData.Low = datapoint.Low;
                        _currentCandleData.Close = datapoint.Close;
                        _currentCandleData.DateTime = datapoint.DateTime;
                        _currentCandleData.TimeSpan = Timespan;
                        _currentCandle = AvaPlot.Plot.Add.Candlestick(new OHLC[1] { datapoint });
                        Plots.Add(_currentCandle);
                        newPlot = true;
                    }
                    else if(datapoint.DateTime == _currentCandleData.DateTime)
                    {
                        Plots.Remove(_currentCandle);
                        AvaPlot.Plot.Remove(_currentCandle);
                        _currentCandle = AvaPlot.Plot.Add.Candlestick(new OHLC[1] { datapoint });
                        CandlestickByStartTimeTable[data.StartTimestamp.Seconds] = data;
                        Plots.Add(_currentCandle);
                    }
                    if (_downColor != null)
                    {
                        _currentCandle.FallingColor = _downColor.Value;
                    }
                    if (_upColor != null)
                    {
                        _currentCandle.RisingColor = _upColor.Value;
                    }
                }
            }
            finally
            {
                Lock.Release();
                AvaPlot.Refresh();
            }
            return newPlot;
        }

        public void SetVisibleXRange(DateTime start, DateTime end)
        {
            List<double> tickVersions = DateTimeXAxis!
                        .ConvertToCoordinateSpace(new List<DateTime>() { start, end })
                        .ToList();
            double scottStart = tickVersions[0];
            double scottEnd = tickVersions[1];
            DateTimeXAxis.Range.Set(scottStart, scottEnd);
        }

        public void SetVisibleYRange(double low, double high)
        {
            AvaPlot.Plot.Axes.GetYAxes().First().Range.Set(low, high);
        }

        public (double start, double end) GetVisibleXRange(DateTime start, DateTime end)
        {
            List<double> tickVersions = DateTimeXAxis!
                        .ConvertToCoordinateSpace(new List<DateTime>() { start, end })
                        .ToList();
            return (tickVersions[0], tickVersions[1]);
        }

        public (double low, double high) GetVisibleYRange(double seconds, DateTime start, DateTime end)
        {
            double low = double.MaxValue;
            double high = double.MinValue;
            long startTimeSeconds = TimeframeHelper.GetSeconds(start.AddHours(TimeframeHelper.UtcOffset.TotalHours));
            long endTimeSeconds = TimeframeHelper.GetSeconds(end.AddHours(TimeframeHelper.UtcOffset.TotalHours));
            for(int i = CandlestickByStartTimeTable.Count -1; i >=0; i--)
            {
                var item = CandlestickByStartTimeTable.ElementAt(i).Value;
                if (item.StartTimestamp.Seconds < startTimeSeconds)
                    break;
                if (item.StartTimestamp.Seconds > endTimeSeconds)
                    continue;
                if(item.CandlestickMessage.Low < low)
                {
                    low = item.CandlestickMessage.Low;
                }
                if (item.CandlestickMessage.High > high)
                {
                    high = item.CandlestickMessage.High;
                }
            }
            if (low == double.MaxValue || high == double.MinValue)
            {
                low = 0;
                high = 0;
            }
            return (low, high);
        }
    }
}
