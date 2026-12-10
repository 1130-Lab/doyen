using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Crypto.Websockets;
using ExchangeSharp;

namespace CrossExchange.Crypto.Exchange
{
    public class GeminiClient : CrossExchangeClientXS
    {
        public GeminiClient()
        {
            Configuration = GetDefaultConfiguration();
        }

        public GeminiClient(CEExchange configuration)
        {
            Configuration = GetDefaultConfiguration();
            Configuration.Merge(configuration);
        }

        private CEExchange GetDefaultConfiguration()
        {
            return new CEExchange()
            {
                Name = CEExchangeType.Gemini,
                PairFormat = "{base}{quote}"
            };
        }

        public override async Task<bool> Initialize()
        {
            try
            {
                _client = await ExchangeAPI.GetExchangeAPIAsync<ExchangeGeminiAPI>();
                _client.LoadAPIKeysUnsecure(Configuration.PublicAPIKey, Configuration.PrivateAPIKey);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public override ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
        {
            var authSocket = new GeminiAuthenticatedWebSocket(Configuration);
            authSocket.OrderUpdate += async (order) => await authSocket.GetBalancesAsync(this);
            authSocket.TradeUpdate += async (trade) => await authSocket.GetBalancesAsync(this);
            return authSocket;
        }

        public override ICEPublicWebSocket GetPublicWebsocket()
        {
            return new GeminiPublicWebSocket(Configuration);
        }
    }
}
