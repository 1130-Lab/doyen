using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public class CECondensedBookLevel : IEquatable<CECondensedBookLevel>
    {
        public CEBookLevelSide Side { get; set; }
        public int Index { get; set; }
        public decimal StartValue { get; set; }
        public decimal EndValue { get; set; }

        private HashSet<CEBookLevel> _bookData = new HashSet<CEBookLevel>();
        private decimal _totalSize;
        private decimal _weightedPriceSum;
        private decimal _averagePrice;

        public IReadOnlyCollection<CEBookLevel> BookData => _bookData;

        public decimal Size => _totalSize;
        public decimal AveragePrice => _averagePrice;

        public bool TryGetBookLevel(CEBookLevel level, out CEBookLevel? result)
        {
            return _bookData.TryGetValue(level, out result);
        }

        public void Update()
        {
            RecalculateTotals();
        }

        public void SetBookData(IEnumerable<CEBookLevel> levels)
        {
            _bookData = new HashSet<CEBookLevel>(levels);
            RecalculateTotals();
        }

        public void AddBookLevels(List<CEBookLevel> levels)
        {
            foreach (var level in levels)
            {
                _bookData.Add(level);
            }
            RecalculateTotals();
        }

        public void AddBookLevel(CEBookLevel level)
        {
            if (_bookData.Add(level))
                RecalculateTotals();
        }

        public void RemoveBookLevel(CEBookLevel level)
        {
            if (_bookData.Remove(level))
                RecalculateTotals();
        }

        private void RecalculateTotals()
        {
            _totalSize = 0m;
            _weightedPriceSum = 0m;
            foreach (var x in _bookData)
            {
                _totalSize += x.Size;
                _weightedPriceSum += x.Size * x.Price;
            }
            _averagePrice = _totalSize > 0 ? _weightedPriceSum / _totalSize : 0m;
        }

        public bool Equals(CECondensedBookLevel? other)
        {
            return other != null && GetHashCode() == other.GetHashCode();
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Side, Index, StartValue, EndValue);
        }

        public static int GetHashcode(CEBookLevelSide side, int index, decimal startValue, decimal endValue)
        {
            return HashCode.Combine(side, index, startValue, endValue);
        }
    }
}
