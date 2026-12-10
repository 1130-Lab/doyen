/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
namespace Doyen.Backtester.DrasilMessages
{
    public enum ExchangeType : ushort
    {
        Unknown = 0,
        CryptoWebSocket = 1,
        CryptoFix = 2,
        StockWebSocket = 10,
        StockFix = 11,
    }

    public enum WebsocketExchange : ushort
    {
        Unknown = 0,
        BinanceUS = 1,
        Kraken = 2,
        Gemini = 3,
        Coinbase = 4,
        CryptoCom = 5,

        // These are placeholders. They do not work yet.
        Lime = 100,
        IBKR = 101,
        Schwab = 102,

        Cross = 254,
        All = 255,
    }
}
