/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models.Enums;
using Doyen.gRPC.Indicators;
using ScottPlot;
using ScottPlot.Avalonia;
using ScottPlot.AxisPanels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Scripting.Indicators.Models
{
    public interface IDoyenIndicatorChart
    {
        public IndicatorMessageType MessageType { get; }

        public CEExchangeType Exchange { get; }

        public AvaPlot AvaPlot { get; set; }

        public List<IPlottable> Plots { get; }

        public SemaphoreSlim Lock { get; }

        public DateTimeXAxis DateTimeXAxis { get; }

        public Dictionary<long, IndicatorData> CandlestickByStartTimeTable { get; set; }

        public TimeSpan Timespan { get; set; }

        public void LoadTimespan(TimeSpan timespan)
        {
            Timespan = timespan;
        }

        public void LoadHistorical()
        {
            Lock.Wait();
            try
            {
                BatchUpdate(CandlestickByStartTimeTable.Values.ToList());
            }
            finally
            {
                Lock.Release();
                AvaPlot.Refresh();
            }
        }

        public void SetVisibleXRange(DateTime start, DateTime end);

        public void SetVisibleYRange(double low, double high);

        public (double start, double end) GetVisibleXRange(DateTime start, DateTime end);
        public (double low, double high) GetVisibleYRange(double seconds, DateTime start, DateTime end);

        public void BatchUpdate(List<IndicatorData> data);

        public bool Update(IndicatorData data);

        public void Clear()
        {
            Lock.Wait();
            try
            {
                lock (AvaPlot.Plot.Sync)
                {
                    foreach (var plot in Plots)
                    {
                        AvaPlot.Plot.Remove(plot);
                    }
                    Plots.Clear();
                    AvaPlot.Refresh();
                }
            }
            finally
            {
                Lock.Release();
            }
        }
    }
}
