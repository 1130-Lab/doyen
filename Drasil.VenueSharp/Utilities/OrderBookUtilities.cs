/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */

namespace Drasil.VenueSharp.Utilities
{
    public static class OrderBookUtilities
    {
        public const int MaxLevels = 10;

        // Update one side in-place. prices/qtys length must be >= MaxLevels.
        // count is current number of valid levels (0..MaxLevels).
        // isBid: true => sort descending (best/highest first). false => ascending.
        public static void UpdateLevel(
            ulong[] prices,
            ulong[] qtys,
            ref byte count,
            ulong price,
            ulong quantity,
            bool isBid
        )
        {
            // quick sanity
            if (prices == null || qtys == null)
                return;

            int found = -1;

            // 1) find existing price (linear scan is fine for 10 entries)
            for (int i = 0; i < count; i++)
            {
                if (prices[i] == price)
                {
                    found = i;
                    break;
                }
            }

            if (quantity == 0)
            {
                // delete if present
                if (found >= 0)
                {
                    // shift left everything after found
                    for (int s = found + 1; s < count; s++)
                    {
                        prices[s - 1] = prices[s];
                        qtys[s - 1] = qtys[s];
                    }
                    count--;
                }
                return;
            }

            if (found >= 0)
            {
                // update existing level quantity (no reordering needed because price unchanged)
                qtys[found] = quantity;
                return;
            }

            // not found -> insertion
            int insert = count; // default append at end
            for (int i = 0; i < count; i++)
            {
                bool before;
                if (isBid)
                {
                    // bids sorted desc: new price > prices[i] means insert before i
                    before = price > prices[i];
                }
                else
                {
                    // asks sorted asc: new price < prices[i] means insert before i
                    before = price < prices[i];
                }
                if (before)
                {
                    insert = i;
                    break;
                }
            }

            if (insert >= MaxLevels)
            {
                // insertion point beyond capacity -> ignore
                return;
            }

            // shift right from end down to insertion point
            if (count < MaxLevels)
            {
                // room to grow - shift from count-1 down to insert
                for (int i = count; i > insert; i--)
                {
                    prices[i] = prices[i - 1];
                    qtys[i] = qtys[i - 1];
                }
                count++;
            }
            else
            {
                // at capacity - shift from MaxLevels-2 down to insert (drop last)
                for (int i = MaxLevels - 1; i > insert; i--)
                {
                    prices[i] = prices[i - 1];
                    qtys[i] = qtys[i - 1];
                }
            }

            // place new level
            prices[insert] = price;
            qtys[insert] = quantity;
        }
    }
}
