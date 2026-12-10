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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace CrossExchange.Doyen.Scripting.Indicators.Models
{
    internal class BarChart : IDoyenIndicatorChart
    {
        public IndicatorMessageType MessageType => IndicatorMessageType.MessageBar;

        public CEExchangeType Exchange { get; }
        public AvaPlot AvaPlot { get; set; }
        public Dictionary<long, IndicatorData> CandlestickByStartTimeTable { get; set; }
        public TimeSpan Timespan { get; set; }
        public List<IPlottable> Plots { get; } = new List<IPlottable>();
        public SemaphoreSlim Lock { get; } = new SemaphoreSlim(1, 1);
        public DateTimeXAxis DateTimeXAxis { get; }
        private ScottPlot.Plottables.BarPlot? _currentBar = null;
        private Bar _currentBarData = new Bar();

        public BarChart(AvaPlot avaPlot, CEExchangeType exchange, Dictionary<long, IndicatorData> dataPointIdMap)
        {
            AvaPlot = avaPlot;
            Exchange = exchange;
            CandlestickByStartTimeTable = dataPointIdMap;
            DateTimeXAxis = AvaPlot.Plot.Axes.GetXAxes().FirstOrDefault(axis => axis is ScottPlot.AxisPanels.DateTimeXAxis dateAxis) as DateTimeXAxis ?? throw new InvalidOperationException("AvaPlot must have a DateTimeXAxis.");
        }

        public void BatchUpdate(List<IndicatorData> data)
        {
            foreach (var item in data)
            {
                DrawNewData(item, true);
            }
        }

        public bool Update(IndicatorData data)
        {
            Lock.Wait();
            try
            {
                return DrawNewData(data);
            }
            finally
            {
                AvaPlot.Refresh();
                Lock.Release();
            }
        }

        private bool DrawNewData(IndicatorData data, bool historical = false)
        {
            bool newPlot = false;
            lock (AvaPlot.Plot.Sync)
            {
                if (!historical && Plots.Count == 0) return false;
                DateTime startTimestamp = data.StartTimestamp.ToDateTimeOffset().LocalDateTime;
                double oaBaseTime = startTimestamp.ToOADate();
                double oaOffsetTime = startTimestamp.Add(Timespan).ToOADate();
                var datapoint = new Bar()
                {
                    ValueBase = data.BarMessage.Bottom,
                    Value = data.BarMessage.Top,
                    Position = oaBaseTime,
                    Size = oaOffsetTime - oaBaseTime
                };
                if (_currentBar == null || !CandlestickByStartTimeTable.TryGetValue(data.StartTimestamp.Seconds, out var existingData))
                {
                    if (!historical)
                    {
                        CandlestickByStartTimeTable.Add(data.StartTimestamp.Seconds, data);
                    }
                    if(_currentBar != null)
                    {
                        datapoint.ValueBase = _currentBarData.Value;
                    }
                    _currentBarData.Value = datapoint.Value;
                    _currentBarData.ValueBase = datapoint.ValueBase;
                    _currentBarData.Position = datapoint.Position;
                    _currentBarData.Size = datapoint.Size;
                    _currentBar = AvaPlot.Plot.Add.Bar(datapoint);
                    _currentBar.Color = Color.FromColor(System.Drawing.Color.FromArgb(data.R, data.G, data.B));
                    Plots.Add(_currentBar);
                    newPlot = true;
                }
                else if (historical)
                {
                    _currentBar = AvaPlot.Plot.Add.Bar(datapoint);
                    _currentBar.Color = Color.FromColor(System.Drawing.Color.FromArgb(data.R, data.G, data.B));
                    Plots.Add(_currentBar);
                    newPlot = true;
                }
                else if (datapoint.Position == _currentBarData.Position && datapoint.Size == _currentBarData.Size)
                {
                    Plots.Remove(_currentBar);
                    AvaPlot.Plot.Remove(_currentBar);
                    _currentBar = AvaPlot.Plot.Add.Bar(datapoint);
                    _currentBar.Color = Color.FromColor(System.Drawing.Color.FromArgb(data.R, data.G, data.B));
                    Plots.Add(_currentBar);
                }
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
            for (int i = CandlestickByStartTimeTable.Count - 1; i >= 0; i--)
            {
                var item = CandlestickByStartTimeTable.ElementAt(i).Value;
                if (item.StartTimestamp.Seconds < startTimeSeconds)
                    break;
                if (item.StartTimestamp.Seconds > endTimeSeconds)
                    continue;
                if (item.BarMessage.Bottom < low)
                {
                    low = item.BarMessage.Bottom;
                }
                if (item.BarMessage.Top > high)
                {
                    high = item.BarMessage.Top;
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
