using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public class CEQuote
    {
        public CEExchangeType Exchange { get; set; }
        public string Symbol { get; set; }
        public decimal Ask { get; set; }
        public decimal Bid { get; set; }
        public decimal Last { get; set; }
    }
}
