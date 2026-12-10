using CrossExchange.Models.Enums;

namespace CrossExchange.Models.BookCondensers
{
    public abstract class CECondenserBase
    {
        protected CEBookLevel _tempLevel = new CEBookLevel();
        protected List<CEBookLevel> _tempCondensedLevels = new List<CEBookLevel>();

        protected int _bookDepth = 10;
        public int MaxDepth
        {
            get => _bookDepth;
            set
            {
                _bookDepth = value;
                _tempCondensedLevels.Clear();
                _tempCondensedLevels.Capacity = _bookDepth; // Preallocate space for both bids and asks
                for (int i = 0; i < value; i++)
                {
                    _tempCondensedLevels.Add(new CEBookLevel());
                }
            }
        }
        public decimal LevelSize { get; set; } = 1m;

        public List<CEBookLevel> BidLevels { get; private set; }
        public List<CEBookLevel> AskLevels { get; private set; }

        public CECondenserBase(int maxDepth, decimal levelSize)
        {
            BidLevels = new List<CEBookLevel>(maxDepth);
            AskLevels = new List<CEBookLevel>(maxDepth);
            MaxDepth = maxDepth;
            LevelSize = levelSize;
        }

        public void UpdateSettings(int maxDepth, decimal levelSize)
        {
            MaxDepth = maxDepth;
            LevelSize = levelSize;
        }

        public void CondenseBooks(List<CEBookLevel> bids, List<CEBookLevel> asks)
        {
            CondenseBook(CEBookLevelSide.Bid, bids);
            CondenseBook(CEBookLevelSide.Ask, asks);
        }

        protected abstract void CondenseBook(CEBookLevelSide side, List<CEBookLevel> levels);

        protected void AddOrUpdateLevel(CEBookLevelSide side, int count)
        {
            if (side == CEBookLevelSide.Bid)
            {
                FitList(BidLevels, count);
            }
            else
            {
                FitList(AskLevels, count);
            }
        }

        protected void FitList(List<CEBookLevel> list, int count)
        {
            if (list.Count > count)
            {
                list.RemoveRange(count, list.Count - count);
            }
            for (int i = 0; i < count; i++)
            {
                if (i >= list.Count)
                {
                    list.Add(new CEBookLevel());
                }
                list[i].CopyFrom(_tempCondensedLevels[i]);
            }
        }
    }
}
