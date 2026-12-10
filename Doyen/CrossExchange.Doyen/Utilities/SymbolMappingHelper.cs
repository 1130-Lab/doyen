/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Media;
using System.Collections.Generic;

namespace CrossExchange.Doyen.Utilities
{
    internal class SymbolMappingHelper
    {
        private static Dictionary<string, Dictionary<string, string>> _symbolMappings = new Dictionary<string, Dictionary<string, string>>()
        {
            { "Kraken", new Dictionary<string, string>()
                {
                    { "BTC", "XBT" }
                }
            }
        };

        private static Dictionary<string, IBrush> _symbolColors = new Dictionary<string, IBrush>();

        internal static IBrush GetSymbolColor(string symbol)
        {
            if(_symbolColors.TryGetValue(symbol, out IBrush? color))
            {
                return color;
            }
            color = ColorUtility.GetColorFromString(symbol);
            _symbolColors.Add(symbol, color);
            return color;
        }

        internal static string GetValidatedSymbol(string symbol)
        {
            string newSymbol = symbol.Trim().ToUpperInvariant();
            if (symbol.Contains("U-SD"))
            {
                newSymbol = symbol.Replace("U-SD", "-USD");
            }
            else if(symbol.Contains("E-UR"))
            {
                newSymbol = symbol.Replace("E-UR", "-EUR");
            }
            return newSymbol;
        }

        internal static bool IsUSDSymbol(string symbol) => symbol.StartsWith("USD");

        internal static string GetSymbolMapping(string exchange, string symbol)
        {
            if(_symbolMappings.TryGetValue(exchange, out Dictionary<string, string>? mappings))
            {
                if(mappings.TryGetValue(symbol, out string? mappedSymbol))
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
    }
}
