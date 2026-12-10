using System.Net.WebSockets;
using System.Text.Json;
using CrossExchange.Crypto.Json.Kraken;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Models.Utility;
using CrossExchange.Websockets;
using Serilog;

namespace CrossExchange.Crypto.Websockets
{
    public class KrakenPublicWebSocket : CEWebSocketPublic
    {
        public KrakenPublicWebSocket(CEExchange krakenConfig)
            : base(krakenConfig, "wss://ws.kraken.com/v2")
        {
            IsSnapshotOnly = false;
            Depth = 10;
            if (ProcessDataEvents)
            {
                OnMessageReceived += CEKrakenWebSocket_OnMessageReceived;
            }
        }

        public override string GetSymbolFromGlobal(string symbol)
        {
            if (!ExchangeSymbolMapping.TryGetValue(symbol, out string? mappedSymbol))
            {
                mappedSymbol = symbol.Replace("-", "/");
                ExchangeSymbolMapping.Add(symbol, mappedSymbol);
            }
            return mappedSymbol;
        }

        public override async Task<WebsocketRequestResult> SubscribeCandlesticksAsync(
            string pair,
            int periodSeconds
        )
        {
            CECandlestickTimeFrame timeFrame = GetTimeframe(periodSeconds);
            int timeFrameMinutes = timeFrame switch
            {
                CECandlestickTimeFrame.OneMinute => 1,
                CECandlestickTimeFrame.FiveMinutes => 5,
                CECandlestickTimeFrame.FifteenMinutes => 15,
                CECandlestickTimeFrame.OneHour => 60,
                CECandlestickTimeFrame.FourHours => 240,
                CECandlestickTimeFrame.OneDay => 1440,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(periodSeconds),
                    periodSeconds,
                    null
                ),
            };
            var subscribeMessage = new
            {
                method = "subscribe",
                @params = new
                {
                    channel = "ohlc",
                    symbol = new string[] { pair },
                    interval = timeFrameMinutes,
                },
            };
            string message = JsonSerializer.Serialize(subscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Subscribed to Candlesticks for {pair}", pair);
            }
            return result;
        }

        public override async Task<WebsocketRequestResult> UnsubscribeCandlesticksAsync(
            string pair,
            int periodSeconds
        )
        {
            CECandlestickTimeFrame timeFrame = GetTimeframe(periodSeconds);
            int timeFrameMinutes = timeFrame switch
            {
                CECandlestickTimeFrame.OneMinute => 1,
                CECandlestickTimeFrame.FiveMinutes => 5,
                CECandlestickTimeFrame.FifteenMinutes => 15,
                CECandlestickTimeFrame.OneHour => 60,
                CECandlestickTimeFrame.FourHours => 240,
                CECandlestickTimeFrame.OneDay => 1440,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(periodSeconds),
                    periodSeconds,
                    null
                ),
            };
            var unsubscribeMessage = new
            {
                method = "unsubscribe",
                @params = new
                {
                    channel = "ohlc",
                    symbol = new string[] { pair },
                    interval = timeFrameMinutes,
                },
            };
            string message = JsonSerializer.Serialize(unsubscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Unsubscribed from Candlesticks for {pair}", pair);
            }
            return result;
        }

        public override async Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair)
        {
            BookLocks.AddOrUpdate(
                pair,
                new SemaphoreSlim(1, 1),
                (key, existingLock) =>
                {
                    existingLock.Dispose();
                    return new SemaphoreSlim(1, 1);
                }
            );

            TryClearBook(pair);

            var subscribeMessage = new
            {
                method = "subscribe",
                @params = new { channel = "book", symbol = new string[] { pair } },
            };

            string message = JsonSerializer.Serialize(subscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Subscribed to Order Book for {pair}", pair);
            }
            return result;
        }

        public override async Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair)
        {
            var unsubscribeMessage = new
            {
                method = "unsubscribe",
                @params = new { channel = "book", symbol = new string[] { pair } },
            };
            string message = JsonSerializer.Serialize(unsubscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Unsubscribed from Order Book for {pair}", pair);
            }
            return result;
        }

        public override async Task<WebsocketRequestResult> SubscribeTradesAsync(string pair)
        {
            var subscribeMessage = new
            {
                method = "subscribe",
                @params = new { channel = "trade", symbol = new string[] { pair } },
            };

            string message = JsonSerializer.Serialize(subscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Subscribed to Trades for {pair}", pair);
            }
            return result;
        }

        public override async Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair)
        {
            var unsubscribeMessage = new
            {
                method = "unsubscribe",
                @params = new { channel = "trade", symbol = new string[] { pair } },
            };
            string message = JsonSerializer.Serialize(unsubscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Unsubscribed from Trades for {pair}", pair);
            }
            return result;
        }

        private void CEKrakenWebSocket_OnMessageReceived(ICEWebSocket websocket, string text)
        {
            try
            {
                (int index, string? channel) = CEJson.FindStringValueInJson(text, "channel");
                if (channel == null)
                    return;
                (index, string? type) = CEJson.FindStringValueInJson(text, "type", index);
                if (type == null)
                    return;

                switch (channel)
                {
                    case "trade":
                        KrakenTradeMessage? tradeMessage =
                            JsonSerializer.Deserialize<KrakenTradeMessage>(text);
                        if (tradeMessage != null)
                        {
                            ProcessTradeMessage(tradeMessage);
                        }
                        break;
                    case "book":
                        KrakenOrderBookMessage? bookMessage =
                            JsonSerializer.Deserialize<KrakenOrderBookMessage>(text);
                        if (bookMessage != null)
                        {
                            ProcessOrderBookMessage(bookMessage);
                        }
                        break;
                    case "ohlc":
                        KrakenCandlestickMessage? candlestickMessage =
                            JsonSerializer.Deserialize<KrakenCandlestickMessage>(text);
                        if (candlestickMessage != null)
                        {
                            ProcessCandlestickMessage(candlestickMessage);
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.Logger.Error("{exchange}: Error parsing message: {ex}", Name, ex);
            }
        }

        private void ProcessCandlestickMessage(KrakenCandlestickMessage message)
        {
            CECandlestickTimeFrame timeFrame = GetTimeframe(message.Data[0].Interval * 60);
            foreach (var candle in message.Data)
            {
                CandlestickUpdate?.Invoke(
                    new CECandlestick
                    {
                        Symbol = candle.Symbol,
                        Exchange = CEExchangeType.Kraken,
                        ReceivedTimestamp = DateTimeOffset.UtcNow,
                        StartTime = candle.IntervalBegin,
                        EndTime = candle.IntervalBegin.AddMinutes(candle.Interval),
                        Timeframe = timeFrame,
                        Open = candle.Open,
                        High = candle.High,
                        Low = candle.Low,
                        Close = candle.Close,
                        BaseVolume = candle.Volume,
                        QuoteVolume = candle.Close * candle.Volume,
                    }
                );
            }
        }

        private void ProcessOrderBookMessage(KrakenOrderBookMessage message)
        {
            foreach (KrakenOrderBook book in message.Data)
            {
                AcquireOrderBookLock(book.Symbol);
                try
                {
                    if (!Bids.TryGetValue(book.Symbol, out var bids))
                    {
                        bids = new Dictionary<decimal, decimal>();
                        Bids.Add(book.Symbol, bids);
                    }
                    else
                    {
                        bids.Clear();
                        foreach (var bid in book.Bids)
                        {
                            bids.Add(bid.Price, bid.Quantity);
                        }
                    }
                    if (!Asks.TryGetValue(book.Symbol, out var asks))
                    {
                        asks = new Dictionary<decimal, decimal>();
                        Asks.Add(book.Symbol, asks);
                    }
                    else
                    {
                        asks.Clear();
                        foreach (var ask in book.Asks)
                        {
                            asks.Add(ask.Price, ask.Quantity);
                        }
                    }
                    bool hasUpdate = false;
                    CEBook updatedBook = GetCombinedBook(book.Symbol, bids, asks, ref hasUpdate);
                    if (hasUpdate)
                    {
                        OrderBookUpdate?.Invoke(updatedBook);
                    }
                }
                finally
                {
                    ReleaseOrderBookLock(book.Symbol);
                }
            }
        }

        private void ProcessTradeMessage(KrakenTradeMessage message)
        {
            foreach (KrakenTrade trade in message.Data)
            {
                TradeUpdate?.Invoke(
                    new CETrade
                    {
                        Exchange = CEConfiguration.Name,
                        Symbol = trade.Symbol,
                        Price = trade.Price,
                        Size = trade.Quantity,
                        Side = trade.Side == "buy" ? CETradeSide.Buy : CETradeSide.Sell,
                        Timestamp = trade.Timestamp,
                        ReceivedTimestamp = DateTimeOffset.UtcNow,
                    }
                );
            }
        }
    }
}
