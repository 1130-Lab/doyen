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
