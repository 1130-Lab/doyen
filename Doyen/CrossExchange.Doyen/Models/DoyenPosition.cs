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
