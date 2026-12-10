using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public class CETopOfBook
    {
        public CEExchangeType Exchange { get; set; }
        public string Symbol { get; set; }
        public CEBookLevelSide Side { get; set; }
        public decimal Price { get; set; }
        public decimal Size { get; set; }   
    }
}
