using CrossExchange.Models;
using ExchangeSharp;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using Serilog;

namespace CrossExchange.Crypto.Exchange
{
  public class KrakenClient : CrossExchangeClientXS
  {
    public KrakenClient()
    {
      Configuration = GetDefaultConfiguration();
    }

    public KrakenClient(CEExchange configuration)
    {
      Configuration = GetDefaultConfiguration();
      Configuration.Merge(configuration);
    }

    private static CEExchange GetDefaultConfiguration()
    {
      var config = new CEExchange()
      {
        Name = CEExchangeType.Kraken,
        PairFormat = "{base}{quote}",
        TradeFee = 0.0025m,
        WebSocketPairFormat = "{base}/{quote}",
        WithrdrawlFees =
                [
                    new CEWithdrawlFee()
                    {
                        Symbol = "USDT",
                        Fee = 1.0m
                    }
                ]
      };
      config.Aliases.Add(new CEAlias()
      {
        Name = "BTC",
        Alias = "XBT"
      });
      return config;
    }

    public override async Task<bool> Initialize()
    {
      try
      {
        _client = await ExchangeAPI.GetExchangeAPIAsync<ExchangeKrakenAPI>();
        _client.LoadAPIKeysUnsecure(Configuration.PublicAPIKey, Configuration.PrivateAPIKey);
        return true;
      }
      catch (Exception ex)
      {
        Log.Logger.Error("Exception initializing Kraken client: {ex}", ex);
        return false;
      }
    }

    public override ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
    {
      return new KrakenAuthenticatedWebSocket(Configuration);
    }

    public override ICEPublicWebSocket GetPublicWebsocket()
    {
      return new KrakenPublicWebSocket(Configuration);
    }
  }
}
