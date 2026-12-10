namespace CrossExchange.Models.Enums
{
    public enum CEOrderStatus
    {
        Unknown = 0,
        Opening = 1,
        Open = 2,
        PartiallyFilled = 3,
        Cancelling = 4,
        Amending = 5,
        Amended = 6,
        Cancelled = 7,
        Filled = 8,
        Expired = 9,
        Rejected = 10
    }
}
