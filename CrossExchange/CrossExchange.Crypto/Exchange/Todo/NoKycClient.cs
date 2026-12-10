using System.Security.Cryptography;
using System.Text;

namespace CrossExchange.Crypto.Exchange
{
    public class NoKycClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiUrl = "https://api.nonkyc.io/api/v2";
        private readonly string _websocketUrl = "wss://api.nonkyc.io";
    }
}
