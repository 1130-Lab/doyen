using CrossExchange.Models;
using ExchangeSharp;

namespace CrossExchange.Crypto.Exchange
{
    public class MEXCClient : CrossExchangeClientXS
    {
        public MEXCClient(CEExchange configuration)
        {
            Configuration = configuration;
        }

        public override async Task<bool> Initialize()
        {
            try
            {
                _client = await ExchangeAPI.GetExchangeAPIAsync<ExchangeMEXCAPI>();
                _client.LoadAPIKeysUnsecure(Configuration.PublicAPIKey, Configuration.PrivateAPIKey);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
    }
}
