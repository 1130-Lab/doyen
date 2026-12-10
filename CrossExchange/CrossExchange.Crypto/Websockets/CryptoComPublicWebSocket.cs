using System.Text.Json;
using CrossExchange.Crypto.Json;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Models.Utility;
using CrossExchange.Websockets;
using Serilog;

namespace CrossExchange.Crypto.Websockets
{
    public class CryptoComPublicWebSocket : CEWebSocketPublic
    {
        private int _id = 1;
        public int Id
        {
            get { return Interlocked.Increment(ref _id); }
        }

        private Dictionary<string, int> _timeframeMap = new Dictionary<string, int>()
        {
            { "1m", 60 },
            { "5m", 300 },
            { "15m", 900 },
            { "30m", 1800 },
            { "1h", 3600 },
            { "4h", 14400 },
            { "1D", 86400 },
        };

        public IReadOnlyDictionary<string, int> TimeframeMap => _timeframeMap;

        public CryptoComPublicWebSocket(CEExchange cryptoComConfig)
            : base(cryptoComConfig, "wss://stream.crypto.com/v2/market")
        {
            Depth = 50;
            IsSnapshotOnly = false;
            LargeMessages = true;
            if (ProcessDataEvents)
            {
                OnMessageReceived += CryptoComPublicWebSocket_OnMessageReceived;
            }
        }

        public override string GetSymbolFromGlobal(string symbol)
        {
            if (!ExchangeSymbolMapping.TryGetValue(symbol, out string? mappedSymbol))
            {
                mappedSymbol = symbol.Replace("-", "_");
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
            string timeframeString = timeFrame switch
            {
                CECandlestickTimeFrame.OneMinute => "1m",
                CECandlestickTimeFrame.FiveMinutes => "5m",
                CECandlestickTimeFrame.FifteenMinutes => "15m",
                CECandlestickTimeFrame.OneHour => "1h",
                CECandlestickTimeFrame.FourHours => "4h",
                CECandlestickTimeFrame.OneDay => "1D",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(periodSeconds),
                    periodSeconds,
                    null
                ),
            };
            var subscribeMessage = new
            {
                id = Id,
                method = "subscribe",
                @params = new { channels = new[] { $"candlestick.{timeframeString}.{pair}" } },
                nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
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
            string timeframeString = timeFrame switch
            {
                CECandlestickTimeFrame.OneMinute => "1m",
                CECandlestickTimeFrame.FiveMinutes => "5m",
                CECandlestickTimeFrame.FifteenMinutes => "15m",
                CECandlestickTimeFrame.OneHour => "1h",
                CECandlestickTimeFrame.FourHours => "4h",
                CECandlestickTimeFrame.OneDay => "1D",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(periodSeconds),
                    periodSeconds,
                    null
                ),
            };
            var unsubscribeMessage = new
            {
                id = Id,
                method = "unsubscribe",
                @params = new { channels = new[] { $"candlestick.{timeframeString}.{pair}" } },
                nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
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
                id = Id,
                method = "subscribe",
                @params = new
                {
                    channels = new[] { $"book.{pair}.50" },
                    book_subscription_type = "SNAPSHOT_AND_UPDATE",
                    book_update_frequency = 100,
                },
                nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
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
                id = Id,
                method = "unsubscribe",
                @params = new { channels = new[] { $"book.{pair}.50" } },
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
                id = Id,
                method = "subscribe",
                @params = new { channels = new[] { $"trade.{pair}" } },
                nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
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
                id = Id,
                method = "unsubscribe",
                @params = new { channels = new[] { $"trade.{pair}" } },
                nonce = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };
            string message = JsonSerializer.Serialize(unsubscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Unsubscribed from Trades for {pair}", pair);
            }
            return result;
        }

        private async void CryptoComPublicWebSocket_OnMessageReceived(
            ICEWebSocket socket,
            string message
        )
        {
            try
            {
                string? channel = CEJson.FindStringValueInJson(message, "channel").value;
                if (channel != null)
                {
                    switch (channel)
                    {
                        case "book":
                            CryptoComOrderBookSnapshotMessage? bookSnapshotMessage =
                                JsonSerializer.Deserialize<CryptoComOrderBookSnapshotMessage>(
                                    message
                                );
                            if (bookSnapshotMessage != null)
                            {
                                ProcessBookSnapshotMessage(bookSnapshotMessage);
                            }
                            break;
                        case "book.update":
                            CryptoComOrderBookUpdateMessage? bookUpdateMessage =
                                JsonSerializer.Deserialize<CryptoComOrderBookUpdateMessage>(
                                    message
                                );
                            if (bookUpdateMessage != null)
                            {
                                ProcessBookUpdateMessage(bookUpdateMessage);
                            }
                            break;
                        case "trade":
                            CryptoComTradeMessage? tradeMessage =
                                JsonSerializer.Deserialize<CryptoComTradeMessage>(message);
                            if (tradeMessage != null)
                            {
                                ProcessTradeMessage(tradeMessage);
                            }
                            break;
                        case "candlestick":
                            CryptoComCandlestickMessage candleMessage =
                                JsonSerializer.Deserialize<CryptoComCandlestickMessage>(message)
                                ?? throw new Exception("Failed to deserialize candlestick message");
                            if (candleMessage != null)
                            {
                                ProcessCandlestickMessage(candleMessage);
                            }
                            break;
                    }
                }
                else
                {
                    CryptoComResponse? response = JsonSerializer.Deserialize<CryptoComResponse?>(
                        message
                    );
                    if (response != null)
                    {
                        if (response.Method == "public/heartbeat")
                        {
                            var heartbeat = new
                            {
                                id = response.Id,
                                method = "public/respond-heartbeat",
                            };
                            await SendRequestAsync(JsonSerializer.Serialize(heartbeat));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Logger.Error("{exchange}: Error parsing message: {ex}", Name, ex);
            }
        }

        private void ProcessCandlestickMessage(CryptoComCandlestickMessage message)
        {
            foreach (CryptoComCandlestickData candle in message.Result.Data)
            {
                if (candle == null || candle.High == 0)
                    continue;
                DateTimeOffset startTime = DateTimeOffset.FromUnixTimeMilliseconds(
                    candle.Timestamp
                );
                int seconds = _timeframeMap[message.Result.Interval];
                DateTimeOffset endTime = startTime.AddSeconds(seconds);
                CECandlestickTimeFrame timeFrame = GetTimeframe(seconds);
                CandlestickUpdate?.Invoke(
                    new CECandlestick
                    {
                        Symbol = message.Result.Symbol,
                        Exchange = CEExchangeType.CryptoCom,
                        ReceivedTimestamp = DateTimeOffset.UtcNow,
                        StartTime = startTime,
                        EndTime = endTime,
                        Timeframe = timeFrame,
                        Open = candle.Open,
                        Close = candle.Close,
                        High = candle.High,
                        Low = candle.Low,
                        BaseVolume = candle.Volume,
                        QuoteVolume = candle.Volume * candle.Close,
                    }
                );
            }
        }

        private void ProcessTradeMessage(CryptoComTradeMessage message)
        {
            foreach (CryptoComTradeData trade in message.Result.Data)
            {
                if (trade == null)
                    return;
                TradeUpdate?.Invoke(
                    new CETrade
                    {
                        Price = trade.Price,
                        Size = trade.Quantity,
                        Symbol = message.Result.Symbol,
                        Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(trade.Timestamp),
                        ReceivedTimestamp = DateTimeOffset.UtcNow,
                        Exchange = CEConfiguration.Name,
                        Side = trade.Side == "BUY" ? CETradeSide.Buy : CETradeSide.Sell,
                    }
                );
            }
        }

        private void ProcessBookUpdateMessage(CryptoComOrderBookUpdateMessage message)
        {
            AcquireOrderBookLock(message.Result.Symbol);
            try
            {
                foreach (var data in message.Result.Data)
                {
                    if (!Bids.TryGetValue(message.Result.Symbol, out var bids))
                    {
                        bids = new Dictionary<decimal, decimal>();
                        Bids.Add(message.Result.Symbol, bids);
                    }
                    else
                    {
                        bids.Clear();
                    }
                    if (!Asks.TryGetValue(message.Result.Symbol, out var asks))
                    {
                        asks = new Dictionary<decimal, decimal>();
                        Asks.Add(message.Result.Symbol, asks);
                    }
                    else
                    {
                        asks.Clear();
                    }
                    if (data.Update.Bids != null)
                    {
                        foreach (CryptoComOrderBookLevel bid in data.Update.Bids)
                        {
                            bids.Add(bid.Price, bid.Quantity);
                        }
                    }
                    if (data.Update.Asks != null)
                    {
                        foreach (CryptoComOrderBookLevel ask in data.Update.Asks)
                        {
                            asks.Add(ask.Price, ask.Quantity);
                        }
                    }
                    bool hasUpdate = false;
                    CEBook updatedBook = GetCombinedBook(
                        message.Result.Symbol,
                        bids,
                        asks,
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
                ReleaseOrderBookLock(message.Result.Symbol);
            }
        }

        private void ProcessBookSnapshotMessage(CryptoComOrderBookSnapshotMessage message)
        {
            AcquireOrderBookLock(message.Result.Symbol);
            try
            {
                foreach (var data in message.Result.Data)
                {
                    if (!Bids.TryGetValue(message.Result.Symbol, out var bids))
                    {
                        bids = new Dictionary<decimal, decimal>();
                        Bids.Add(message.Result.Symbol, bids);
                    }
                    else
                    {
                        bids.Clear();
                    }
                    if (!Asks.TryGetValue(message.Result.Symbol, out var asks))
                    {
                        asks = new Dictionary<decimal, decimal>();
                        Asks.Add(message.Result.Symbol, asks);
                    }
                    else
                    {
                        asks.Clear();
                    }
                    foreach (CryptoComOrderBookLevel bid in data.Bids)
                    {
                        bids.Add(bid.Price, bid.Quantity);
                    }
                    foreach (CryptoComOrderBookLevel ask in data.Asks)
                    {
                        asks.Add(ask.Price, ask.Quantity);
                    }
                    bool hasUpdate = false;
                    CEBook updatedBook = GetCombinedBook(
                        message.Result.Symbol,
                        bids,
                        asks,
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
                ReleaseOrderBookLock(message.Result.Symbol);
            }
        }
    }
}
