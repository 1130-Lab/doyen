namespace CrossExchange.Doyen.Models
{
    internal class AccountBalanceItem
    {
        internal string? Exchange { get; set; }
        internal string? Symbol { get; set; }
        internal string? Name { get; set; }
        internal decimal Amount { get; set; }
        internal decimal Value { get; set; }
    }
}
