/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;

namespace Drasil.VenueSharp.Utilities
{
    internal static class SymbolMapperUtilities
    {
        private static readonly Serilog.ILogger _logger = Serilog.Log.ForContext(
            typeof(SymbolMapperUtilities)
        );
        private static Dictionary<string, string> _exchangeToGlobalSymbols = new();
        private static Dictionary<string, string> _globalToExchangeSymbols = new();
        private static Dictionary<string, string> _exchangeToGlobalWebSocketSymbols = new();
        private static Dictionary<string, string> _globalToExchangeWebSocketSymbols = new();

        public static string GetWebsocketExchangeSymbol(
            ICrossExchangeClient client,
            string globalSymbol
        )
        {
            if (
                _globalToExchangeWebSocketSymbols.TryGetValue(
                    globalSymbol,
                    out string? exchangeSymbol
                )
            )
                return exchangeSymbol;
            exchangeSymbol = client.Exchange switch
            {
                CEExchangeType.Coinbase => globalSymbol,
                CEExchangeType.CryptoCom => globalSymbol.Replace('-', '_'),
                CEExchangeType.Kraken => globalSymbol.Replace('-', '/'),
                _ => globalSymbol.Replace("-", ""),
            };
            _globalToExchangeWebSocketSymbols.TryAdd(globalSymbol, exchangeSymbol);
            return exchangeSymbol;
        }

        public static async Task<string> GetWebsocketGlobalSymbol(
            ICrossExchangeClient client,
            string exchangeSymbol
        )
        {
            if (
                _exchangeToGlobalWebSocketSymbols.TryGetValue(
                    exchangeSymbol,
                    out string? globalSymbol
                )
            )
                return globalSymbol;
            globalSymbol = client.Exchange switch
            {
                CEExchangeType.Coinbase => exchangeSymbol,
                CEExchangeType.CryptoCom => exchangeSymbol.Replace('_', '-'),
                CEExchangeType.Kraken => exchangeSymbol.Replace('/', '-'),
                _ => GetValidatedSymbol(
                    await client.GetGlobalSymbolFromExchangeSymbol(exchangeSymbol)
                ),
            };
            _exchangeToGlobalWebSocketSymbols.TryAdd(exchangeSymbol, globalSymbol);
            return globalSymbol;
        }

        public static async Task<string> GetExchangeSymbol(
            ICrossExchangeClient client,
            string globalSymbol
        )
        {
            if (_globalToExchangeSymbols.TryGetValue(globalSymbol, out string? exchangeSymbol))
                return exchangeSymbol;
            exchangeSymbol = await client.GetExchangeSymbolFromGlobalSymbol(globalSymbol);
            if (exchangeSymbol == null)
                throw new InvalidDataException("Exchange symbol cannot be null");
            return exchangeSymbol;
        }

        public static async Task<string> GetGlobalSymbol(
            ICrossExchangeClient client,
            string exchangeSymbol
        )
        {
            if (_exchangeToGlobalSymbols.TryGetValue(exchangeSymbol, out string? globalSymbol))
                return globalSymbol;
            if (!IsGlobalSymbol(exchangeSymbol))
            {
                try
                {
                    globalSymbol = GetValidatedSymbol(
                        await client.GetGlobalSymbolFromExchangeSymbol(exchangeSymbol)
                    );
                }
                catch (ArgumentException ex)
                {
                    if (ex.Message.Contains(exchangeSymbol))
                    {
                        globalSymbol = await GetWebsocketGlobalSymbol(client, exchangeSymbol);
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            else
            {
                globalSymbol = exchangeSymbol;
            }
            if (globalSymbol == null)
                throw new InvalidDataException("Global symbol cannot be null");
            return globalSymbol;
        }

        private static bool IsGlobalSymbol(string symbol)
        {
            return symbol.Contains('-');
        }

        // CrossExchange remapping utilities

        private static Dictionary<string, Dictionary<string, string>> _symbolMappings =
            new Dictionary<string, Dictionary<string, string>>()
            {
                {
                    "Kraken",
                    new Dictionary<string, string>() { { "BTC", "XBT" } }
                },
            };

        public static string GetValidatedSymbol(string symbol)
        {
            string newSymbol = symbol.Trim().ToUpperInvariant();
            if (symbol.Contains("U-SD"))
            {
                newSymbol = symbol.Replace("U-SD", "-USD");
            }
            else if (symbol.Contains("E-UR"))
            {
                newSymbol = symbol.Replace("E-UR", "-EUR");
            }
            return newSymbol;
        }

        public static bool IsUSDSymbol(string symbol) => symbol.StartsWith("USD");

        public static string GetSymbolMapping(string exchange, string symbol)
        {
            if (_symbolMappings.TryGetValue(exchange, out Dictionary<string, string>? mappings))
            {
                if (mappings.TryGetValue(symbol, out string? mappedSymbol))
                {
                    return mappedSymbol;
                }
                else
                {
                    return symbol;
                }
            }
            else
            {
                return symbol;
            }
        }

        /// <summary>
        /// Pre-warms the bidirectional WS symbol cache. Call this at subscribe time when both
        /// forms are known so that WS message handlers can resolve to global symbol synchronously.
        /// </summary>
        public static void RegisterWebsocketSymbolPair(string globalSymbol, string exchangeSymbol)
        {
            _globalToExchangeWebSocketSymbols.TryAdd(globalSymbol, exchangeSymbol);
            _exchangeToGlobalWebSocketSymbols.TryAdd(exchangeSymbol, globalSymbol);
        }

        /// <summary>
        /// Translates a WS exchange symbol to its global symbol using the pre-warmed cache.
        /// Falls back to returning the input unchanged (correct for exchanges where the two forms
        /// are identical, e.g. Coinbase, and for global symbols passed directly).
        /// </summary>
        public static string GetCachedGlobalSymbol(string exchangeSymbol)
        {
            return _exchangeToGlobalWebSocketSymbols.TryGetValue(
                exchangeSymbol,
                out string? global
            )
                ? global
                : exchangeSymbol;
        }
    }
}
