using CrossExchange.Models;
using ExchangeSharp;

namespace CrossExchange.Crypto.Exchange
{
    public class ApolloXClient : CrossExchangeClientXS
    {
        public ApolloXClient(CEExchange configuration)
        {
            Configuration = configuration;
        }

        public override async Task<bool> Initialize()
        {
            try
            {
                _client = await ExchangeAPI.GetExchangeAPIAsync<ExchangeApolloXApi>();
                TryLoadAPIKeys();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
    }
}
