using CrossExchange.Models.Enums;

namespace CrossExchange.Models
{
  public class CEExchange
  {
    public CEExchangeType Name { get; set; }
    public CEAssetType AssetType { get; set; } = CEAssetType.Crypto;
    public string? PublicAPIKey { get; set; }
    public string? PrivateAPIKey { get; set; }
    public string? WebSocketPairFormat { get; set; }
    public string? PairFormat { get; set; }

    public decimal TradeFee { get; set; }

    public List<CEWithdrawlFee>? WithrdrawlFees { get; set; }

    public List<CEAlias> Aliases { get; private set; } = [];

    public void Merge(CEExchange otherExchange)
    {
      if (otherExchange.Name != CEExchangeType.Unknown)
      {
        Name = otherExchange.Name;
      }
      if (!string.IsNullOrEmpty(otherExchange.PublicAPIKey))
      {
        PublicAPIKey = otherExchange.PublicAPIKey;
      }
      if (!string.IsNullOrEmpty(otherExchange.PrivateAPIKey))
      {
        PrivateAPIKey = otherExchange.PrivateAPIKey;
      }
      if (!string.IsNullOrEmpty(otherExchange.WebSocketPairFormat))
      {
        WebSocketPairFormat = otherExchange.WebSocketPairFormat;
      }
      if (!string.IsNullOrEmpty(otherExchange.PairFormat))
      {
        PairFormat = otherExchange.PairFormat;
      }
      if (otherExchange.TradeFee != 0)
      {
        TradeFee = otherExchange.TradeFee;
      }
      if (WithrdrawlFees == null)
      {
        WithrdrawlFees = otherExchange.WithrdrawlFees ?? [];
      }
      else if (otherExchange.WithrdrawlFees != null)
      {
        foreach (var withdrawlFee in WithrdrawlFees)
        {
          var existingWithdrawlFee = otherExchange.WithrdrawlFees.Find(e =>
              e.Symbol == withdrawlFee.Symbol
          );
          if (existingWithdrawlFee != null)
          {
            withdrawlFee.Fee = existingWithdrawlFee.Fee;
          }
        }
      }
      if (Aliases == null)
      {
        Aliases = otherExchange.Aliases ?? [];
      }
      else if (otherExchange.Aliases != null)
      {
        foreach (var alias in Aliases)
        {
          var existingAlias = otherExchange.Aliases.Find(e => e.Name == alias.Name);
          if (existingAlias != null)
          {
            alias.Alias = existingAlias.Alias;
          }
        }
      }
    }
  }
}
