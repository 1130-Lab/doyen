using CrossExchange.Models.Enums;
using System;
namespace CrossExchange.Models.BookCondensers
{
    public class CEPriceCondenser : CECondenserBase
    {
        public CEPriceCondenser(int maxDepth, decimal levelSize)
            : base(maxDepth, levelSize)
        {
        }

        override protected void CondenseBook(CEBookLevelSide side, List<CEBookLevel> levels)
        {
            if (levels == null || levels.Count == 0)
            {
                AddOrUpdateLevel(side, 0);
                return;
            }
            decimal minPrice = levels[0].Price + (side == CEBookLevelSide.Ask ? 0 : -LevelSize);
            decimal maxPrice = levels[0].Price + (side == CEBookLevelSide.Ask ? LevelSize : 0);
            _tempLevel.CopyFrom(levels[0]);
            int tempLevelsFilled = 0;
            for (int i = 1; i < levels.Count && tempLevelsFilled < MaxDepth; i++)
            {
                if (levels[i].Side != side)
                {
                    continue;
                }
                if (levels[i].Price < maxPrice && levels[i].Price > minPrice)
                {
                    _tempLevel.Price = (_tempLevel.Price * _tempLevel.Size + levels[i].Price * levels[i].Size) / (_tempLevel.Size + levels[i].Size);
                    _tempLevel.Size += levels[i].Size;
                }
                else
                {
                    _tempCondensedLevels[tempLevelsFilled].CopyFrom(_tempLevel);
                    _tempLevel.CopyFrom(levels[i]);
                    minPrice = levels[i].Price + (side == CEBookLevelSide.Ask ? 0 : -LevelSize);
                    maxPrice = levels[i].Price + (side == CEBookLevelSide.Ask ? LevelSize : 0);
                    tempLevelsFilled++;
                }
            }

            if (tempLevelsFilled < MaxDepth)
            {
                _tempCondensedLevels[tempLevelsFilled].CopyFrom(_tempLevel);
                tempLevelsFilled++;
            }

            AddOrUpdateLevel(side, tempLevelsFilled);
        }
    }
}
