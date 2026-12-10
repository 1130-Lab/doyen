using System.Text.Json;
using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public class CETrade
    {
        public CEExchangeType Exchange { get; set; }
        public string Symbol { get; set; }
        public decimal Size { get; set; }
        public decimal Price { get; set; }

        /// <summary>
        /// OrderId may be empty if the trade is not associated with an order
        /// </summary>
        public string OrderId { get; set; } = string.Empty;
        public CETradeSide Side { get; set; }
        public DateTimeOffset ReceivedTimestamp { get; set; }
        public DateTimeOffset Timestamp { get; set; }

        private long _unixTimestamp = -1;
        public long UnixTimestamp
        {
            get
            {
                if (_unixTimestamp == -1)
                {
                    _unixTimestamp = Timestamp.ToUnixTimeMilliseconds();
                }
                return _unixTimestamp;
            }
        }

        private int? _hashCode = null;

        public override bool Equals(object? obj)
        {
            var other = obj as CETrade;
            if (other == null)
                return false;
            return other.GetHashCode() == GetHashCode();
        }

        public override int GetHashCode()
        {
            if (_hashCode == null)
            {
                _hashCode = $"{Exchange}{Side}@{Symbol}_{Size}{Price}{UnixTimestamp}".GetHashCode();
            }
            return _hashCode.Value;
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this, Utility.CEJson.SerializerOptions);
        }
    }
}
