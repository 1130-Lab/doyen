using System.Text.Json;
using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public class CEBookLevel : IEquatable<CEBookLevel>, IComparable<CEBookLevel>
    {
        public DateTime LastUpdate { get; set; }
        public CEExchangeType Exchange { get; set; }
        public string? Symbol { get; set; }
        public decimal Price { get; set; }
        public decimal Size { get; set; }
        public decimal Notional => Price * Size;
        public CEBookLevelSide Side { get; set; }
        private int? _hashCode = null;

        public CEBookLevel() { }

        public CEBookLevel(CEBookLevel source)
        {
            CopyFrom(source);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }

        public override bool Equals(object? obj)
        {
            return obj == null || (obj is CEBookLevel otherBook && Equals(otherBook));
        }

        public bool Equals(CEBookLevel? other)
        {
            return other == null || GetHashCode() == other.GetHashCode();
        }

        public override int GetHashCode()
        {
            if (_hashCode == null)
            {
                if (Symbol == null) return -1;
                else _hashCode = CEBookLevel.GetHashcode(Exchange, Symbol, Price, Side);
            }
            return _hashCode.Value;
        }

        public static int GetHashcode(
            CEExchangeType exchange,
            string symbol,
            decimal price,
            CEBookLevelSide side
        )
        {
            return HashCode.Combine(exchange, symbol, price, side);
        }

        public void CopyFrom(CEBookLevel other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            Exchange = other.Exchange;
            Symbol = other.Symbol;
            Price = other.Price;
            Size = other.Size;
            Side = other.Side;
        }

        public CEBookLevel Copy(CEBookLevel other)
        {
            return new CEBookLevel(other);
        }

        public int CompareTo(CEBookLevel? other)
        {
            if (ReferenceEquals(this, other))
                return 0;
            if (other is null)
                return 1;
            return Side == CEBookLevelSide.Bid
                ? other.Price.CompareTo(Price)
                : Price.CompareTo(other.Price);
        }
    }
}
