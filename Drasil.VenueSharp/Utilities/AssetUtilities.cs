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
