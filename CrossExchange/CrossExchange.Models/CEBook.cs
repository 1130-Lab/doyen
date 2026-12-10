using System.Text.Json;
using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
    public class CEBook
    {
        private readonly Dictionary<decimal, CEBookLevel> _asksTable =
            new Dictionary<decimal, CEBookLevel>();
        private readonly Dictionary<decimal, CEBookLevel> _bidsTable =
            new Dictionary<decimal, CEBookLevel>();

        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

        public CEExchangeType Exchange { get; set; }
        public DateTime LastUpdate { get; set; }
        public string? Symbol { get; set; }
        public bool Subscribed { get; set; }
        public bool IsSnapshotOnly { get; set; }
        public bool AllowZeroedLevels { get; set; } = false;
        public int Depth { get; set; } = 10;
        private int DepthMemory { get; set; } = 100;

        public List<CEBookLevel> Asks { get; set; }
        public List<CEBookLevel> Bids { get; set; }

        public decimal BestAsk { get; private set; } = decimal.MaxValue;
        public decimal BestAsk2 { get; private set; } = decimal.MaxValue;
        public decimal BestBid { get; private set; } = decimal.MinValue;
        public decimal BestBid2 { get; private set; } = decimal.MinValue;

        public CEBook(CEExchangeType exchange)
        {
            Exchange = exchange;
            Asks = new List<CEBookLevel>();
            Bids = new List<CEBookLevel>();
        }

        public bool ContainsLevel(CEBookLevel level)
        {
            if (level.Side == CEBookLevelSide.Ask)
            {
                return _asksTable.ContainsKey(level.GetHashCode());
            }
            else
            {
                return _bidsTable.ContainsKey(level.GetHashCode());
            }
        }

        public void TruncateBook()
        {
            Asks.Sort();

            if (Asks.Count > 0)
            {
                BestAsk = Asks[0].Price;
                if (Asks.Count > 1)
                {
                    BestAsk2 = Asks[1].Price;
                }
                else
                {
                    BestAsk2 = decimal.MaxValue;
                }
            }
            else
            {
                BestAsk = decimal.MaxValue;
                BestAsk2 = decimal.MaxValue;
            }

            Bids.Sort();

            if (Bids.Count > 0)
            {
                BestBid = Bids[0].Price;
                if (Bids.Count > 1)
                {
                    BestBid2 = Bids[1].Price;
                }
                else
                {
                    BestBid2 = decimal.MinValue;
                }
            }
            else
            {
                BestBid = decimal.MinValue;
                BestBid2 = decimal.MinValue;
            }
        }

        public bool AddOrUpdateAsk(
            CEExchangeType exchange,
            string symbol,
            decimal price,
            decimal size
        )
        {
            if (AllowZeroedLevels && price == size && size == 0)
                return false;
            if (!_asksTable.TryGetValue(price, out CEBookLevel? level) && size > 0m)
            {
                level = new CEBookLevel()
                {
                    LastUpdate = DateTime.UtcNow,
                    Exchange = exchange,
                    Symbol = symbol,
                    Price = price,
                    Size = size,
                    Side = CEBookLevelSide.Ask,
                };
                Asks.Add(level);
                _asksTable.Add(price, level);
            }
            else if (level != null)
            {
                if (size == 0)
                {
                    _asksTable.Remove(price);
                    Asks.Remove(level);
                }
                else
                {
                    level.LastUpdate = DateTime.UtcNow;
                    level.Size = size;
                }
            }
            else
            {
                return false;
            }
            return true;
        }

        public bool AddOrUpdateBid(
            CEExchangeType exchange,
            string symbol,
            decimal price,
            decimal size
        )
        {
            if (AllowZeroedLevels && price == size && size == 0)
                return false;
            if (!_bidsTable.TryGetValue(price, out CEBookLevel? level) && size > 0m)
            {
                level = new CEBookLevel()
                {
                    LastUpdate = DateTime.UtcNow,
                    Exchange = exchange,
                    Symbol = symbol,
                    Price = price,
                    Size = size,
                    Side = CEBookLevelSide.Bid,
                };
                Bids.Add(level);
                _bidsTable.Add(price, level);
            }
            else if (level != null)
            {
                if (size == 0)
                {
                    _bidsTable.Remove(price);
                    Bids.Remove(level);
                }
                else
                {
                    level.LastUpdate = DateTime.UtcNow;
                    level.Size = size;
                }
            }
            else
            {
                return false;
            }
            return true;
        }

        public void AcquireLock()
        {
            _lock.Wait();
        }

        public void AcquireLockAsync()
        {
            _lock.WaitAsync();
        }

        public void ReleaseLock()
        {
            _lock.Release();
        }

        public void Clear()
        {
            Asks.Clear();
            Bids.Clear();
            _asksTable.Clear();
            _bidsTable.Clear();
            Subscribed = false;
            BestAsk = decimal.MaxValue;
            BestBid = decimal.MinValue;
            BestAsk2 = decimal.MaxValue;
            BestBid2 = decimal.MinValue;
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
