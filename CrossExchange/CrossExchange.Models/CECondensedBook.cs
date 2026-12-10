using CrossExchange.Models.BookCondensers;
using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public enum CondensedBookType
    {
        None = 0,
        PriceIncrement = 1,
        Asset = 2,
        Notional = 3
    }

    public class CECondensedBook
    {
        public CEExchangeType ExchangeType { get; private set; }
        public decimal LevelSize { get; private set; }
        public int BookDepth { get; private set; }
        private CondensedBookType _type;
        public CondensedBookType Type
        {
            get { return _type; }
            set
            {
                _type = value;
                switch (value)
                {
                    case CondensedBookType.Asset:
                        _selectedCondenser = _assetCondenser;
                        break;
                    case CondensedBookType.Notional:
                        _selectedCondenser = _notionalCondenser;
                        break;
                    case CondensedBookType.PriceIncrement:
                        _selectedCondenser = _priceCondenser;
                        break;
                    default:
                        throw new NotImplementedException();
                }
                BidLevels = _selectedCondenser.BidLevels;
                AskLevels = _selectedCondenser.AskLevels;
            }
        }

        public List<CEBookLevel> BidLevels { get; set; }
        public List<CEBookLevel> AskLevels { get; set; }

        private CECondenserBase _selectedCondenser;
        private readonly CEAssetSizeCondenser _assetCondenser;
        private readonly CENotionalCondenser _notionalCondenser;
        private readonly CEPriceCondenser _priceCondenser;

        public CECondensedBook(CEExchangeType exchange, CondensedBookType type, decimal levelSize, int bookDepth = 10)
        {
            LevelSize = levelSize;
            BookDepth = bookDepth > 0 ? bookDepth : int.MaxValue;
            ExchangeType = exchange;
            _assetCondenser = new CEAssetSizeCondenser(BookDepth, LevelSize);
            _notionalCondenser = new CENotionalCondenser(BookDepth, LevelSize);
            _priceCondenser = new CEPriceCondenser(BookDepth, LevelSize);
            Type = type;
        }

        public void UpdateSettings(int bookDepth, decimal levelSize)
        {
            BookDepth = bookDepth > 0 ? bookDepth : int.MaxValue;
            LevelSize = levelSize;
            _selectedCondenser.UpdateSettings(BookDepth, LevelSize);
        }

        public void CondenseBooks(CEBook book)
        {
            _selectedCondenser.CondenseBooks(book.Bids, book.Asks);
        }
    }
}
