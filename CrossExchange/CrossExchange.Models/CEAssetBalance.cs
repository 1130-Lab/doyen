namespace CrossExchange.Models
{
    public class CEAssetBalance
    {
        public decimal Available { get; set; }
        public decimal Locked { get; set; }
        public decimal Total => Available + Locked;
    }
}
