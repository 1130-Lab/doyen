using CrossExchange.Models.Enums;
using ExchangeSharp;

namespace CrossExchange.Crypto.Exchange
{
    public static class CEBookUtility
    {
        public static Dictionary<string, CEExchangeType> ExchangeNameTable = new Dictionary<string, CEExchangeType>
        {
            { ExchangeAPI.GetExchangeAPIAsync(typeof(ExchangeBinanceUSAPI)).Result.Name, CEExchangeType.BinanceUS },
            { ExchangeAPI.GetExchangeAPIAsync(typeof(ExchangeCoinbaseAPI)).Result.Name, CEExchangeType.Coinbase },
            { ExchangeAPI.GetExchangeAPIAsync(typeof(ExchangeGeminiAPI)).Result.Name, CEExchangeType.Gemini },
            { ExchangeAPI.GetExchangeAPIAsync(typeof(ExchangeKrakenAPI)).Result.Name, CEExchangeType.Kraken },
        };
    }
}
