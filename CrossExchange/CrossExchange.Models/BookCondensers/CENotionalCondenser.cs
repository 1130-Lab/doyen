using CrossExchange.Models.Enums;

namespace CrossExchange.Models.BookCondensers
{
    public class CENotionalCondenser : CECondenserBase
    {
        public CENotionalCondenser(int maxDepth, decimal levelSize)
            : base(maxDepth, levelSize)
        {
        }

        protected override void CondenseBook(CEBookLevelSide side, List<CEBookLevel> levels)
        {
            if (levels == null || levels.Count == 0)
            {
                AddOrUpdateLevel(side, 0);
                return;
            }
            _tempLevel.CopyFrom(levels[0]);
            _tempLevel.Size = 0;
            _tempLevel.Price = 0;
            int tempLevelsFilled = 0;
            for (int i = 0; i < levels.Count && tempLevelsFilled < MaxDepth; i++)
            {
                if (levels[i].Side != side)
                {
                    continue;
                }

                var level = levels[i];

                if (_tempLevel.Notional + level.Notional < LevelSize)
                {
                    _tempLevel.Price = (_tempLevel.Price * _tempLevel.Size + level.Price * level.Size) / (_tempLevel.Size + level.Size);
                    _tempLevel.Size += level.Size;
                }
                else if (_tempLevel.Notional + level.Notional == LevelSize)
                {
                    _tempLevel.Price = (_tempLevel.Price * _tempLevel.Size + level.Price * level.Size) / LevelSize;
                    _tempLevel.Size = LevelSize;
                    _tempCondensedLevels[tempLevelsFilled].CopyFrom(_tempLevel);
                    tempLevelsFilled++;
                    _tempLevel.Size = 0; // Reset for next level
                }
                else
                {
                    decimal remainingLevelSize = _tempLevel.Notional + level.Notional;
                    while (remainingLevelSize > LevelSize && tempLevelsFilled < MaxDepth)
                    {
                        decimal remainingNotional = LevelSize - _tempLevel.Notional;
                        decimal weightedSize = remainingNotional / level.Price;
                        decimal price = (level.Price * weightedSize + _tempLevel.Price * _tempLevel.Size) / (_tempLevel.Size + weightedSize);
                        _tempCondensedLevels[tempLevelsFilled].CopyFrom(level);
                        _tempCondensedLevels[tempLevelsFilled].Price = price;
                        _tempCondensedLevels[tempLevelsFilled].Size = LevelSize / price;
                        _tempLevel.Price = level.Price;
                        remainingLevelSize -= LevelSize;
                        _tempLevel.Size = remainingLevelSize / level.Price;
                        tempLevelsFilled++;
                    }
                }
            }

            if (_tempLevel.Size > 0 && tempLevelsFilled < MaxDepth)
            {
                _tempCondensedLevels[tempLevelsFilled].CopyFrom(_tempLevel);
                tempLevelsFilled++;
            }

            AddOrUpdateLevel(side, tempLevelsFilled);
        }
    }
}
