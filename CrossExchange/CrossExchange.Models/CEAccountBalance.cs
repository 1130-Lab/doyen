using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public class CEAccountBalance
    {
        public DateTime Timestamp { get; set; }
        public CEExchangeType Exchange { get; set; }
        public Dictionary<string, CEAssetBalance> Balances { get; set; }
    }
}
