using System.Collections.Concurrent;
using CrossExchange.Models;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Exchange;
using CrossExchange.Stocks.Json;
using CrossExchange.Websockets;
using SchwabApiCS;
using Serilog;
using static SchwabApiCS.Streamer;

namespace CrossExchange.Stocks.Websockets
{
    public class SchwabPublicWebSocket : CEWebSocketPublic
    {
        public readonly Streamer Streamer;

        private DateTime _lastTradeTime = DateTime.MinValue;
        private SemaphoreSlim _subscriptionLock = new SemaphoreSlim(1, 1);

        private ConcurrentDictionary<SchwabBook, bool> _activeBooks = new ConcurrentDictionary<
            SchwabBook,
            bool
        >(
            new Dictionary<SchwabBook, bool>()
            {
                { SchwabBook.NYSE_BOOK, false },
                { SchwabBook.NASDAQ_BOOK, false },
                { SchwabBook.OPTIONS_BOOK, false },
            }
        );

        public SchwabPublicWebSocket(CEExchange schwabConfig, SchwabClient client)
            : base(schwabConfig, "wss://stream.schwab.com/marketdata")
        {
            Streamer = new Streamer(client.Api);
            IsSnapshotOnly = false;
            Depth = 10;
        }

        public override async Task ConnectAsync()
        {
            while (!Streamer.IsLoggedIn)
            {
                await Task.Delay(100);
            }
        }

        public override Task DisconnectAsync()
        {
            Streamer.LogOut();
            return Task.FromResult(true);
        }

        public override string GetSymbolFromGlobal(string symbol)
        {
            return symbol;
        }

        public override async Task<WebsocketRequestResult> SubscribeCandlesticksAsync(
            string pair,
            int periodSeconds
        )
        {
            return await Task.FromResult(new WebsocketRequestResult() { Success = false });
        }

        public override async Task<WebsocketRequestResult> UnsubscribeCandlesticksAsync(
            string pair,
            int periodSeconds
        )
        {
            return await Task.FromResult(new WebsocketRequestResult() { Success = false });
        }

        public override async Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair)
        {
            await _subscriptionLock.WaitAsync();
            try
            {
                string[] pairSplit = pair.Split('-');
                string symbol = pairSplit[1];
                BookLocks.AddOrUpdate(
                    symbol,
                    new SemaphoreSlim(1, 1),
                    (key, existingLock) =>
                    {
                        existingLock.Dispose();
                        return new SemaphoreSlim(1, 1);
                    }
                );
                TryClearBook(pairSplit[1]);
                WebsocketRequestResult result = new WebsocketRequestResult() { Success = false };
                BookFields[] fieldsEnum =
                {
                    BookFields.Symbol,
                    BookFields.MarketSnapshotTime,
                    BookFields.BidSideLevels,
                    BookFields.AskSideLevels,
                };
                string fields = string.Join(",", fieldsEnum.Select(f => ((int)f).ToString()));
                switch (pairSplit[0])
                {
                    case "NYSE":
                        if (_activeBooks[SchwabBook.NYSE_BOOK])
                            Streamer.NyseBooks.Add(symbol);
                        else
                        {
                            _activeBooks[SchwabBook.NYSE_BOOK] = true;
                            Streamer.NyseBooks.Request(symbol, fields, OnBookReceived);
                        }
                        break;
                    case "NASDAQ":
                        if (_activeBooks[SchwabBook.NASDAQ_BOOK])
                            Streamer.NasdaqBooks.Add(symbol);
                        else
                        {
                            _activeBooks[SchwabBook.NASDAQ_BOOK] = true;
                            Streamer.NasdaqBooks.Request(symbol, fields, OnBookReceived);
                        }
                        break;
                    case "Options":
                        if (_activeBooks[SchwabBook.OPTIONS_BOOK])
                            Streamer.OptionsBooks.Add(symbol);
                        else
                        {
                            _activeBooks[SchwabBook.OPTIONS_BOOK] = true;
                            Streamer.OptionsBooks.Request(symbol, fields, OnBookReceived);
                        }
                        break;
                    default:
                        result.Success = false;
                        result.Exception = new Exception(
                            "Unsupported exchange for order book subscription."
                        );
                        break;
                }
                if (result.Success)
                {
                    Log.Logger.Information("Subscribed to Order Book for {pair}", pair);
                }
                return result;
            }
            finally
            {
                _subscriptionLock.Release();
            }
        }

        public void OnBookReceived(List<Book> data)
        {
            if (data == null || data.Count == 0)
                return;
            string symbol = data[0].Symbol;
            if (BookLocks.TryGetValue(symbol, out var bookLock))
            {
                bookLock.Wait();
                try
                {
                    bool hasUpdate = false;
                    foreach (var book in data)
                    {
                        CEBook updatedBook = GetCombinedBook(
                            data[0].Symbol,
                            book.BidSideLevels.ToDictionary(
                                t => (decimal)t.Price,
                                t => (decimal)t.AggregateSize
                            ),
                            book.AskSideLevels.ToDictionary(
                                t => (decimal)t.Price,
                                t => (decimal)t.AggregateSize
                            ),
                            ref hasUpdate
                        );
                        if (hasUpdate)
                        {
                            OrderBookUpdate?.Invoke(updatedBook);
                        }
                    }
                }
                finally
                {
                    bookLock.Release();
                }
            }
        }

        public override async Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair)
        {
            string[] pairSplit = pair.Split('-');
            WebsocketRequestResult result = new WebsocketRequestResult() { Success = false };
            string symbol = pairSplit[1];
            if (BookLocks.TryGetValue(symbol, out var bookLock))
            {
                bookLock.Wait();
                try
                {
                    switch (pairSplit[0])
                    {
                        case "NYSE":
                            Streamer.NyseBooks.Remove(symbol);
                            break;
                        case "NASDAQ":
                            Streamer.NasdaqBooks.Remove(symbol);
                            break;
                        case "Options":
                            Streamer.OptionsBooks.Remove(symbol);
                            break;
                        default:
                            result.Success = false;
                            result.Exception = new Exception(
                                "Unsupported exchange for order book subscription."
                            );
                            break;
                    }
                }
                finally
                {
                    bookLock.Release();
                }
            }
            if (result.Success)
            {
                BookLocks.AddOrUpdate(
                    pairSplit[1],
                    new SemaphoreSlim(1, 1),
                    (key, existingLock) =>
                    {
                        existingLock.Dispose();
                        return new SemaphoreSlim(1, 1);
                    }
                );
                TryClearBook(pairSplit[1]);
                Log.Logger.Information("Subscribed to Order Book for {pair}", pair);
            }
            return result;
        }

        public override async Task<WebsocketRequestResult> SubscribeTradesAsync(string pair)
        {
            LevelOneEquity.Fields[] fieldsEnum = new LevelOneEquity.Fields[]
            {
                LevelOneEquity.Fields.Symbol,
                LevelOneEquity.Fields.LastPrice,
                LevelOneEquity.Fields.LastSize,
                LevelOneEquity.Fields.TradeTime,
            };
            string fields = string.Join(',', fieldsEnum.Select(f => ((int)f).ToString()));
            WebsocketRequestResult result = new WebsocketRequestResult() { Success = false };
            var request = Streamer.LevelOneEquities.Request(pair, fields, OnL1Received);
            if (request.Count > 0)
            {
                result.Success = true;
                Log.Logger.Information("Subscribed to Trades for {pair}", pair);
            }
            ;
            return result;
        }

        public void OnL1Received(LevelOneEquity equity)
        {
            if (equity.TradeTime.HasValue && equity.TradeTime > _lastTradeTime)
            {
                _lastTradeTime = equity.TradeTime.Value;
                CETrade trade = new CETrade
                {
                    Symbol = equity.Symbol,
                    Price = (decimal)equity.LastPrice,
                    Size = (decimal)equity.LastSize,
                    Timestamp = equity.TradeTime.Value,
                };
                TradeUpdate?.Invoke(trade);
            }
        }

        public override async Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair)
        {
            WebsocketRequestResult result = new WebsocketRequestResult() { Success = false };
            var request = Streamer.LevelOneEquities.Remove(pair);
            if (request.Count > 0)
            {
                result.Success = true;
                Log.Logger.Information("Unsubscribed from Trades for {pair}", pair);
            }
            return result;
        }
    }
}
