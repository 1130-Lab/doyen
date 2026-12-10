/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.ComponentModel;
using System.Linq;
using ScottPlot;

namespace CrossExchange.Doyen.Models
{
    internal class DoyenLine
    {
        internal string? Symbol { get; set; }
        internal DateTime Timestamp { get; set; }
        internal double Value { get; set; }

        internal void Load(DateTime timestamp, double value)
        {
            Timestamp = timestamp;
            Value = value;
        }

        internal void SetBestMidpoint(DoyenMasterDepthOfBook book)
        {
            decimal averageBid = book.BooksByExchangeTable.Average(x => x.Value.BestBid);
            decimal averageAsk = book.BooksByExchangeTable.Average(x => x.Value.BestAsk);

            double midpointAverage = (double)((averageBid + averageAsk) / 2m);

            Timestamp = DateTime.UtcNow;
            Value = midpointAverage;
        }

        internal void SetBestBid(DoyenMasterDepthOfBook book)
        {
            double averageBid = (double)book.BooksByExchangeTable.Average(x => x.Value.BestBid);

            Timestamp = DateTime.UtcNow;
            Value = averageBid;
        }

        internal void SetBestAsk(DoyenMasterDepthOfBook book)
        {
            double averageAsk = (double)book.BooksByExchangeTable.Average(x => x.Value.BestAsk);

            Timestamp = DateTime.UtcNow;
            Value = averageAsk;
        }
    }

    internal class DoyenChartCandlestick : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private OHLC _dataPoint;
        internal OHLC DataPoint
        {
            get => _dataPoint;
            set
            {
                _dataPoint = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataPoint)));
            }
        }
        internal string? Symbol { get; set; }
        internal DateTime StartTime { get; set; }
        internal DateTime EndTime { get; set; }
        internal double Duration { get; set; }
        internal bool IsClosed => (EndTime - StartTime).TotalSeconds >= Duration;

        internal void Load(decimal open, decimal high, decimal low, decimal close, DateTime startTime, DateTime endTime)
        {
            TimeSpan elapsed = endTime - startTime;
            DataPoint = new OHLC((double)open, (double)high, (double)low, (double)close, startTime, elapsed);
            StartTime = startTime;
            EndTime = endTime;
            Duration = elapsed.TotalSeconds;
        }

        internal void UpdateBestMidpoint(DoyenMasterDepthOfBook book)
        {
            decimal averageBid = book.BooksByExchangeTable.Average(x => x.Value.BestBid);
            decimal averageAsk = book.BooksByExchangeTable.Average(x => x.Value.BestAsk);

            double midpointAverage = (double)((averageBid + averageAsk) / 2m);

            if(midpointAverage > DataPoint.High)
            {
                DataPoint = DataPoint.WithHigh(DataPoint.High);
            }
            else if(midpointAverage < DataPoint.Low)
            {
                DataPoint = DataPoint.WithLow(midpointAverage);
            }
            DataPoint = DataPoint.WithClose(midpointAverage);
        }

        internal void UpdateBestBid(DoyenMasterDepthOfBook book)
        {
            double averageBid = (double)book.BooksByExchangeTable.Average(x => x.Value.BestBid);

            if (averageBid > DataPoint.High)
            {
                DataPoint = DataPoint.WithHigh(DataPoint.High);
            }
            else if (averageBid < DataPoint.Low)
            {
                DataPoint = DataPoint.WithLow(averageBid);
            }
            DataPoint = DataPoint.WithClose(averageBid);
        }

        internal void UpdateBestAsk(DoyenMasterDepthOfBook book)
        {
            double averageAsk = book.BooksByExchangeTable.Average(x => (double)x.Value.BestAsk);

            if (averageAsk > DataPoint.High)
            {
                DataPoint = DataPoint.WithHigh(DataPoint.High);
            }
            else if (averageAsk < DataPoint.Low)
            {
                DataPoint = DataPoint.WithLow(averageAsk);
            }
            DataPoint = DataPoint.WithClose(averageAsk);
        }
    }
}
