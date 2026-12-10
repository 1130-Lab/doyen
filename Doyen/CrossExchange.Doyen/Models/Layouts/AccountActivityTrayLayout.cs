/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Text.Json;

namespace CrossExchange.Doyen.Models.Layouts
{
    public class AccountActivityTrayLayout : DoyenLayout
    {
        public double TrayBounds { get; set; }

        public string? SerializedDock { get; set; }

        public OpenOrdersLayout? OpenOrdersLayout { get; set; }
        
        public OrderHistoryLayout? OrderHistoryLayout { get; set; }

        public TradeHistoryLayout? TradeHistoryLayout { get; set; }

        public AccountActivityTrayLayout()
        {
            Name = nameof(AccountActivityTrayLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class OpenOrdersLayout : BaseGridFilterLayout
    {
        public OpenOrdersLayout()
        {
            Name = nameof(OpenOrdersLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class OrderHistoryLayout : BaseGridFilterLayout
    {
        public OrderHistoryLayout()
        {
            Name = nameof(OrderHistoryLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class TradeHistoryLayout : BaseGridFilterLayout
    {
        public TradeHistoryLayout()
        {
            Name = nameof(TradeHistoryLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
