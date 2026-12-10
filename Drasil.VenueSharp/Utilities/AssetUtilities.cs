/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
namespace Drasil.VenueSharp.Utilities
{
    internal static class AssetUtilities
    {
        // 10ns compared to ~28ns for string.Split
        public static (string baseAsset, string quoteAsset) SplitAssetFast(string asset)
        {
            int commaIdx = 0;
            for (int i = 0; i < asset.Length; i++)
            {
                if (asset[i] == ',')
                {
                    commaIdx = i;
                    break;
                }
            }
            return (asset.Substring(0, commaIdx), asset.Substring(commaIdx + 1));
        }
    }
}
