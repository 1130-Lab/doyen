using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Stocks.Exchange;
using CrossExchange.Stocks.Websockets;
using IBApi;
using Microsoft.Extensions.Configuration;
using SchwabApiCS;

namespace SimpleSpreadTrader
{
    internal class Program
    {
        private static string _location = AppDomain.CurrentDomain.BaseDirectory;
        private static CEConfiguration _config;
        private static SchwabClient _client;

        static async Task Main(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile($"{_location}/Settings/Config.json")
                .Build();

            _config = new CEConfiguration(configuration);
            _client = new SchwabClient(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Schwab)
            );

            var tokens = new SchwabTokens(_location + "/Settings/SchwabTokens.json");
            _client.LoadSchwabTokens(tokens);

            await _client.Initialize();
            await _client.SetAccount();

            SchwabPublicWebSocket dataSocket = new SchwabPublicWebSocket(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Schwab),
                _client
            );
            SchwabAuthenticatedWebSocket tradingbSocket = new SchwabAuthenticatedWebSocket(
                _config.Exchanges.Find(t => t.Name == CEExchangeType.Schwab),
                _client,
                dataSocket.Streamer
            );

            SpreadTrader trader = new SpreadTrader(
                _client,
                dataSocket,
                tradingbSocket,
                "USFR",
                1,
                1,
                0,
                0
            );
            await trader.Start();
            while (true)
            {
                await Task.Delay(1000);
            }
        }
    }
}
