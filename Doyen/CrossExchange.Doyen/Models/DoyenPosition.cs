/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models.Enums;
using System;

namespace CrossExchange.Doyen.Models
{
    public class DoyenPosition
    {
        internal string? Symbol { get; set; }
        internal CEExchangeType Exchange { get; set; }
        internal decimal Quantity { get; set; }
        internal decimal AveragePrice { get; set; }
        internal decimal CostBasis { get; set; }
        internal decimal UnrealizedPnL { get; set; }
        internal decimal RealizedPnL { get; set; }
        internal DateTime OpenTime { get; set; }
        internal DateTime CloseTime { get; set; }
        internal string? Status { get; set; }

        public override string ToString()
        {
            return $"{Symbol} - Quantity: {Quantity}, Average Price: {AveragePrice}, Cost Basis: {CostBasis}, Unrealized PnL: {UnrealizedPnL}, Realized PnL: {RealizedPnL}, Status: {Status}";
        }
    }
}
