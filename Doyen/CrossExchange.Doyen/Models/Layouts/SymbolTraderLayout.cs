/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Collections.Generic;
using System.Text.Json;
using CrossExchange.Models;
using CrossExchange.Models.Enums;

namespace CrossExchange.Doyen.Models.Layouts
{
    public class SymbolTraderLayout : DoyenLayout
    {
        public string? Symbol { get; set; }
        public SymbolTraderDockLayout? SymbolTraderDockLayout { get; set; }
        public DepthOfBookLayout? DepthOfBookLayout { get; set; }
        public TimeAndSalesLayout? TimeAndSalesLayout { get; set; }
        public ChartLayout? ChartLayout { get; set; }
        public List<ChartLayout> AdditionalChartLayouts { get; set; } = new List<ChartLayout>();
        public OrderEntryLayout? OrderEntryLayout { get; set; }

        public SymbolTraderLayout()
        {
            Name = nameof(SymbolTraderLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class SymbolTraderDockLayout : BaseGridFilterLayout
    {
        public string? SerializedDock { get; set; }

        public SymbolTraderDockLayout()
        {
            Name = nameof(TimeAndSalesLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class DepthOfBookLayout : DoyenLayout
    {
        public BaseGridFilterLayout? BidGridLayout { get; set; }
        public BaseGridFilterLayout? AskGridLayout { get; set; }

        public string? CondenseType { get; set; }
        public decimal CondenseSize { get; set; }
        public int SelectedDepth { get; set; } = 1;

        public DepthOfBookLayout()
        {
            Name = nameof(DepthOfBookLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class TimeAndSalesLayout : BaseGridFilterLayout
    {
        public TimeAndSalesLayout()
        {
            Name = nameof(TimeAndSalesLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class ChartLayout : DoyenLayout
    {
        public required string Id { get; set; }
        public string? Title { get; set; }
        public string? Symbol { get; set; }
        public CEExchangeType SelectedExchange { get; set; }
        public CECandlestickTimeFrame SelectedTimeframe { get; set; }

        public ChartLayout()
        {
            Name = nameof(ChartLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class OrderEntryLayout : DoyenLayout
    {
        public string? Symbol { get; set; }
        public string? Price { get; set; }
        public string? Size { get; set; }
        public string? Exchange { get; set; }
        public string? OrderType { get; set; }

        public OrderEntryLayout()
        {
            Name = nameof(OrderEntryLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
