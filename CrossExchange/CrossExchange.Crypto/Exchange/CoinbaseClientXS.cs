using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Crypto.Websockets;
using ExchangeSharp;
using ExchangeSharp.Coinbase;

namespace CrossExchange.Crypto.Exchange
{
    public class CoinbaseClientXS : CrossExchangeClientXS
    {
        public CoinbaseClientXS()
        {
            Configuration = GetDefaultConfiguration();
        }

        public CoinbaseClientXS(CEExchange configuration)
        {
            Configuration = GetDefaultConfiguration();
            Configuration.Merge(configuration);
        }

        private CEExchange GetDefaultConfiguration()
        {
            return new CEExchange()
            {
                Name = CEExchangeType.Coinbase,
                PairFormat = "{base}-{quote}"
            };
        }

        public override async Task<bool> Initialize()
        {
            try
            {
                _client = await ExchangeAPI.GetExchangeAPIAsync<ExchangeCoinbaseAPI>();
                _client.LoadAPIKeysUnsecure(Configuration.PublicAPIKey, Configuration.PrivateAPIKey);
                return true;
            }
            catch(Exception ex)
            {
                return false;
            }
        }

        public override ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
        {
            return new CoinbaseAuthenticatedWebSocket(Configuration);
        }

        public override ICEPublicWebSocket GetPublicWebsocket()
        {
            return new CoinbasePublicWebSocket(Configuration);
        }
    }
}
