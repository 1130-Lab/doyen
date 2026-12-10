using System.Diagnostics;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using ExchangeSharp;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CrossExchange.Crypto.Exchange
{
    public class BinanceClient : CrossExchangeClientXS
    {
        private readonly HashSet<string> _validCombinations = new HashSet<string>();

        public BinanceClient()
        {
            Configuration = GetDefaultConfiguration();
        }

        public BinanceClient(CEExchange configuration)
        {
            Configuration = GetDefaultConfiguration();
            OrderIdIsClientOrderId = true;
            Configuration.Merge(configuration);
        }

        private CEExchange GetDefaultConfiguration()
        {
            return new CEExchange()
            {
                Name = CEExchangeType.BinanceUS,
                PairFormat = "{base}{quote}",
            };
        }

        public override async Task<bool> Initialize()
        {
            try
            {
                _client = await ExchangeAPI.GetExchangeAPIAsync<ExchangeBinanceUSAPI>();
                TryLoadAPIKeys();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public override async Task<(
            List<CEOrder> orders,
            List<CETrade> trades
        )> GetHistoricalOrdersAndTradesAsync(DateTime? afterDate = null)
        {
            List<ExchangeOrderResult> data = new List<ExchangeOrderResult>();
            var balances = await GetAvailableBalances();
            var combinations = await GetCombinations(balances);

            foreach (var symbol in combinations)
            {
                if (_validCombinations.Contains(symbol))
                {
                    continue;
                }
                try
                {
                    data.AddRange(
                        (await _client.GetCompletedOrderDetailsAsync(symbol, afterDate)).ToList()
                    );
                    _validCombinations.Add(symbol);
                }
                catch (ExchangeSharp.APIException exception)
                {
                    Logger.Debug(
                        $"Combination DNE fetching trades for {symbol}: {exception.Message}"
                    );
                }
            }

            return HistoricalOrdersAndTradesToTuple(data);
        }

        private async Task<HashSet<string>> GetCombinations(Dictionary<string, decimal> balances)
        {
            Dictionary<string, CEQuote> symbols = await GetSymbolsAsync();
            HashSet<string> combinations = new HashSet<string>();
            foreach (var baseSymbol in balances.Keys)
            {
                foreach (var quoteSymbol in balances.Keys)
                {
                    if (
                        quoteSymbol != baseSymbol
                        && !combinations.Contains($"{baseSymbol}{quoteSymbol}")
                        && !combinations.Contains($"{quoteSymbol}{baseSymbol}")
                    )
                    {
                        var symbol = $"{baseSymbol}{quoteSymbol}";
                        // Add both combinations to avoid duplicates
                        if (symbols.ContainsKey(symbol))
                        {
                            combinations.Add(symbol);
                        }
                    }
                }
            }
            return combinations;
        }

        public override ICEAuthenticatedWebSocket GetAuthenticatedWebsocket()
        {
            return new BinanceAuthenticatedWebSocket(Configuration);
        }

        public override ICEPublicWebSocket GetPublicWebsocket()
        {
            return new BinancePublicWebSocket(Configuration);
        }
    }
}
