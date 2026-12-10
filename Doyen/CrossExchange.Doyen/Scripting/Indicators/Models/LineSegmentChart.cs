/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Media;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Models.Enums;
using Doyen.gRPC;
using Doyen.gRPC.Indicators;
using ScottPlot;
using ScottPlot.Avalonia;
using ScottPlot.AxisPanels;
using ScottPlot.Plottables;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Scripting.Indicators.Models
{
    internal class LineSegmentChart : IDoyenIndicatorChart
    {
        public IndicatorMessageType MessageType => IndicatorMessageType.MessageLine;

        private List<LineSegment> _lineSegments = new List<LineSegment>();
        private Scatter? _lineCurrentLatestPlot = null;
        private double[] _lineCurrentLatestXs = new double[2];
        private double[] _lineCurrentLatestYs = new double[2];

        public CEExchangeType Exchange { get; }

        public AvaPlot AvaPlot { get; set;  }

        public Dictionary<long, IndicatorData> CandlestickByStartTimeTable { get; set; }

        public TimeSpan Timespan { get; set; }
        public List<IPlottable> Plots { get; } = new List<IPlottable>();
        public SemaphoreSlim Lock { get; } = new SemaphoreSlim(1, 1);
        public DateTimeXAxis DateTimeXAxis { get; }

        public LineSegmentChart(AvaPlot avaPlot, CEExchangeType exchange, Dictionary<long, IndicatorData> dataPointIdMap)
        {
            AvaPlot = avaPlot;
            Exchange = exchange;
            CandlestickByStartTimeTable = dataPointIdMap;
            DateTimeXAxis = AvaPlot.Plot.Axes.GetXAxes().FirstOrDefault(axis => axis is ScottPlot.AxisPanels.DateTimeXAxis dateAxis) as DateTimeXAxis ?? throw new InvalidOperationException("AvaPlot must have a DateTimeXAxis.");
        }

        public void LoadTimespan(TimeSpan timespan)
        {
            Timespan = timespan;
        }

        public void BatchUpdate(List<IndicatorData> data)
        {
            foreach (var item in data)
            {
                DrawNewData(item, true, true);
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
                Lock.Release();
                AvaPlot.Refresh();
            }
        }

        private bool DrawNewData(IndicatorData data, bool ignoreDataPointId = false, bool historical = false)
        {
            bool newPlot = false;
            lock (AvaPlot.Plot.Sync)
            {
                if (!historical && Plots.Count == 0) return false;
                ScottPlot.Color scatterColor = ScottPlot.Color.FromColor(System.Drawing.Color.FromArgb(data.R, data.G, data.B));
                DateTime localTime = data.StartTimestamp.ToDateTimeOffset().LocalDateTime;
                double endX = localTime.Add(Timespan).ToOADate();
                double startX = localTime.ToOADate();
                double y = data.LineMessage.Value;
                LineSegment? previousSegment = _lineSegments.LastOrDefault();
                bool newSegment = true;

                if (CandlestickByStartTimeTable.TryGetValue(data.StartTimestamp.Seconds, out var existingData))
                {
                    if (!ignoreDataPointId)
                    {
                        newSegment = false;
                    }
                }
                else
                {
                    CandlestickByStartTimeTable.Add(data.StartTimestamp.Seconds, data);
                }

                // When a new x is processed (i.e new candlestick), we need to check if the previous segment is the same color.
                // If it is, add it to the line segment. Otherwise, create a new segment.
                if (previousSegment != null)
                {
                    if (!newSegment)
                    {
                        double lastX = previousSegment.XAxis.Last();
                        if(endX < lastX)
                            return false; // Ignore if the new x is before the last x of the previous segment
                        _lineCurrentLatestXs[0] = lastX;
                        _lineCurrentLatestXs[1] = endX;
                        _lineCurrentLatestYs[0] = previousSegment.YAxis.Last();
                        _lineCurrentLatestYs[1] = y;
                        if (_lineCurrentLatestPlot != null)
                        {
                            Plots.Remove(_lineCurrentLatestPlot);
                            AvaPlot.Plot.Remove(_lineCurrentLatestPlot);
                        }
                        _lineCurrentLatestPlot = AvaPlot.Plot.Add.Scatter(
                            _lineCurrentLatestXs,
                            _lineCurrentLatestYs,
                            scatterColor);
                        Plots.Add(_lineCurrentLatestPlot);
                    }
                    else
                    {
                        if (_lineCurrentLatestPlot != null)
                        {
                            AvaPlot.Plot.Remove(_lineCurrentLatestPlot);
                            Plots.Remove(_lineCurrentLatestPlot);
                        }
                        if (previousSegment.Color == scatterColor)
                        {
                            previousSegment.XAxis.Add(startX);
                            previousSegment.YAxis.Add(y);
                            if (previousSegment.CurrentPlot != null)
                            {
                                AvaPlot.Plot.Remove(previousSegment.CurrentPlot);
                                Plots.Remove(previousSegment.CurrentPlot);
                            }
                            previousSegment.CurrentPlot = AvaPlot.Plot.Add.Scatter(
                                previousSegment.XAxis.ToArray(),
                                previousSegment.YAxis.ToArray(),
                                color: previousSegment.Color);
                            Plots.Add(previousSegment.CurrentPlot);
                        }
                        else
                        {
                            LineSegment newLineSegment = new LineSegment()
                            {
                                Color = scatterColor,
                                XAxis = new List<double>() { previousSegment.XAxis.Last(), startX },
                                YAxis = new List<double>() { previousSegment.YAxis.Last(), y },
                            };
                            newLineSegment.CurrentPlot = AvaPlot.Plot.Add.Scatter(
                                newLineSegment.XAxis.ToArray(),
                                newLineSegment.YAxis.ToArray(),
                                color: scatterColor);
                            _lineSegments.Add(newLineSegment);
                            Plots.Add(newLineSegment.CurrentPlot);
                        }
                        newPlot = true;
                    }
                }
                else
                {
                    LineSegment newLineSegment = new LineSegment()
                    {
                        Color = scatterColor,
                        XAxis = new List<double>() { startX },
                        YAxis = new List<double>() { y },
                        CurrentPlot = AvaPlot.Plot.Add.Scatter(
                            new double[] { startX },
                            new double[] { y },
                            color: scatterColor)
                    };
                    _lineSegments.Add(newLineSegment);
                    Plots.Add(newLineSegment.CurrentPlot);                    
                    newPlot = true;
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
                if (item.LineMessage.Value < low)
                {
                    low = item.LineMessage.Value;
                }
                if (item.LineMessage.Value > high)
                {
                    high = item.LineMessage.Value;
                }
            }
            if (low == double.MaxValue || high == double.MinValue)
            {
                low = 0;
                high = 0;
            }
            return (low, high);
        }

        private class LineSegment
        {
            public required ScottPlot.Color Color { get; set; }
            public Scatter? CurrentPlot { get; set; }
            public List<double> XAxis { get; set; } = new List<double>();
            public List<double> YAxis { get; set; } = new List<double>();

            public bool TryReplace(double x, double y)
            {
                int index = XAxis.IndexOf(x);
                if (index >= 0)
                {
                    XAxis[index] = x;
                    YAxis[index] = y;
                    return true;
                }
                return false;
            }
        }

    }
}
