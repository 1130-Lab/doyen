using CrossExchange.Crypto.Exchange;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CrossExchange.Test
{
    [TestClass]
    public class SymbolTests
    {
        [TestMethod]
        public async Task TestGetNormalizedSymbol()
        {
            var kraken = new KrakenClient();
            await kraken.Initialize();
            var symbol = "BTC-USD";
            var normalizedKrakenSymbol = kraken.GetNormalizedSymbol(symbol);
            Assert.AreEqual("BTCUSD", normalizedKrakenSymbol);

            var binance = new BinanceClient();
            await binance.Initialize();
            var normalizedBinanceSymbol = binance.GetNormalizedSymbol(symbol);
            Assert.AreEqual("BTCUSD", normalizedBinanceSymbol);

            var cryptoCom = new CryptoComClient();
            await cryptoCom.Initialize();
            var normalizedCryptoComSymbol = cryptoCom.GetNormalizedSymbol(symbol);
            Assert.AreEqual("BTC_USD", normalizedCryptoComSymbol);

            var gemini = new GeminiClient();
            await gemini.Initialize();
            var normalizedGeminiSymbol = gemini.GetNormalizedSymbol(symbol);
            Assert.AreEqual("btcusd", normalizedGeminiSymbol);
        }

        [TestMethod]
        public async Task TestGlobalToExchangeSymbol()
        {
            var symbol = "BTC-USD";

            var kraken = new KrakenClient();
            await kraken.Initialize();
            var normalizedKrakenSymbol = await kraken.GetExchangeSymbolFromGlobalSymbol(symbol);
            Assert.AreEqual("XXBTZUSD", normalizedKrakenSymbol);

            var binance = new BinanceClient();
            await binance.Initialize();
            var normalizedBinanceSymbol = await binance.GetExchangeSymbolFromGlobalSymbol(symbol);
            Assert.AreEqual("BTCUSD", normalizedBinanceSymbol);

            var cryptoCom = new CryptoComClient();
            await cryptoCom.Initialize();
            var normalizedCryptoComSymbol = await cryptoCom.GetExchangeSymbolFromGlobalSymbol(symbol);
            Assert.AreEqual("BTC_USD", normalizedCryptoComSymbol);

            var gemini = new GeminiClient();
            await gemini.Initialize();
            var normalizedGeminiSymbol = await gemini.GetExchangeSymbolFromGlobalSymbol(symbol);
            Assert.AreEqual("btcusd", normalizedGeminiSymbol);
        }

        [TestMethod]
        public async Task TestExchangeToGlobalSymbol()
        {
            var kraken = new KrakenClient();
            await kraken.Initialize();
            var normalizedKrakenSymbol = await kraken.GetGlobalSymbolFromExchangeSymbol("XBTUSD");
            Assert.AreEqual("BTC-USD", normalizedKrakenSymbol);

            var binance = new BinanceClient();
            await binance.Initialize();
            var normalizedBinanceSymbol = await binance.GetGlobalSymbolFromExchangeSymbol("BTCUSD");
            Assert.AreEqual("BTC-USD", normalizedBinanceSymbol);

            var cryptoCom = new CryptoComClient();
            await cryptoCom.Initialize();
            var normalizedCryptoComSymbol = await cryptoCom.GetGlobalSymbolFromExchangeSymbol("BTC_USD");
            Assert.AreEqual("BTC-USD", normalizedCryptoComSymbol);

            var gemini = new GeminiClient();
            await gemini.Initialize();
            var normalizedGeminiSymbol = await gemini.GetGlobalSymbolFromExchangeSymbol("btcusd");
            Assert.AreEqual("BTC-USD", normalizedGeminiSymbol);
        }
    }
}
