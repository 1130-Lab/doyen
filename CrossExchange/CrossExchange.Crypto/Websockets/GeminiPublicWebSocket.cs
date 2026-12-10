using System.Collections.ObjectModel;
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
    public class GeminiPublicWebSocket : CEWebSocketPublic
    {
        public bool LiveMarkPriceCandlesticks { get; set; } = false;
        public bool LiveBookCandlesticks { get; set; } = false;

        private readonly Dictionary<
            string,
            Dictionary<string, int>
        > _candlestickSubscriptionsToSecondIntervalsTable =
            new Dictionary<string, Dictionary<string, int>>();
        private readonly Dictionary<string, List<CECandlestickTimeFrame>> _subscribedTimeframes =
            new Dictionary<string, List<CECandlestickTimeFrame>>();
        private readonly Dictionary<string, GeminiLiveCandlesticks> _activeCandlesticks =
            new Dictionary<string, GeminiLiveCandlesticks>();

        public IReadOnlyDictionary<
            string,
            Dictionary<string, int>
        > CandlestickSubscriptionsToSecondIntervalsTable =>
            _candlestickSubscriptionsToSecondIntervalsTable;

        public IReadOnlyDictionary<string, GeminiLiveCandlesticks> ActiveCandlesticks =>
            _activeCandlesticks;

        public IReadOnlyDictionary<string, List<CECandlestickTimeFrame>> SubscribedTimeframes =>
            _subscribedTimeframes;

        public GeminiPublicWebSocket(CEExchange geminiConfig)
            : base(geminiConfig, "wss://api.gemini.com/v2/marketdata/")
        {
            Depth = 50;
            LargeMessages = true;
            if (ProcessDataEvents)
            {
                OnMessageReceived += GeminiPublicWebSocket_OnMessageReceived;
            }
        }

        public override string GetSymbolFromGlobal(string symbol)
        {
            if (!ExchangeSymbolMapping.TryGetValue(symbol, out string? mappedSymbol))
            {
                mappedSymbol = symbol.Replace("-", "");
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
                CECandlestickTimeFrame.OneDay => "1d",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(periodSeconds),
                    periodSeconds,
                    null
                ),
            };
            string subscriptionName = $"candles_{timeframeString}";
            if (
                !_candlestickSubscriptionsToSecondIntervalsTable.TryGetValue(
                    pair,
                    out Dictionary<string, int>? subscriptions
                )
            )
            {
                subscriptions = new Dictionary<string, int>();
                _candlestickSubscriptionsToSecondIntervalsTable.Add(pair, subscriptions);
            }
            subscriptions.Add(subscriptionName, periodSeconds);
            subscriptions.Add(subscriptionName + "_updates", periodSeconds);

            if (!_activeCandlesticks.ContainsKey(pair))
            {
                _activeCandlesticks.Add(pair, new GeminiLiveCandlesticks(pair));
            }
            if (
                _subscribedTimeframes.TryGetValue(
                    pair,
                    out List<CECandlestickTimeFrame>? timeframes
                )
            )
            {
                timeframes.Add(timeFrame);
            }
            else
            {
                _subscribedTimeframes.Add(pair, new List<CECandlestickTimeFrame> { timeFrame });
            }

            var subscribeMessage = new
            {
                type = "subscribe",
                subscriptions = new[] { new { name = subscriptionName, symbols = new[] { pair } } },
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
                CECandlestickTimeFrame.OneDay => "1d",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(periodSeconds),
                    periodSeconds,
                    null
                ),
            };

            if (
                _subscribedTimeframes.TryGetValue(
                    pair,
                    out List<CECandlestickTimeFrame>? timeframes
                )
            )
            {
                timeframes.Remove(timeFrame);
                if (timeframes.Count == 0)
                {
                    _activeCandlesticks.Remove(pair);
                }
            }

            var unsubscribeMessage = new
            {
                type = "unsubscribe",
                subscriptions = new[]
                {
                    new { name = $"candles_{timeframeString}", symbols = new[] { pair } },
                },
            };
            string subscriptionName = $"candles_{timeframeString}";
            if (
                _candlestickSubscriptionsToSecondIntervalsTable.TryGetValue(
                    pair,
                    out Dictionary<string, int>? subscriptions
                )
                && subscriptions != null
            )
            {
                subscriptions.Remove(subscriptionName);
                subscriptions.Remove(subscriptionName + "_updates");
            }
            else
            {
                throw new Exception(
                    $"Failed to find subscription for {pair} with period {periodSeconds}."
                );
            }
            string message = JsonSerializer.Serialize(unsubscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Unsubscribed from Candlesticks for {pair}", pair);
            }
            return result;
        }

        public async Task<WebsocketRequestResult> SubscribeMarkPriceAsync(string symbol)
        {
            var subscribeMessage = new
            {
                type = "subscribe",
                subscriptions = new[] { new { name = "mark_price", symbols = new[] { symbol } } },
            };
            string message = JsonSerializer.Serialize(subscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Subscribed to Mark Price for {pair}", symbol);
            }
            return result;
        }

        public async Task<WebsocketRequestResult> UnsubscribeMarkPriceAsync(string symbol)
        {
            var unsubscribeMessage = new
            {
                type = "unsubscribe",
                subscriptions = new[] { new { name = "mark-price", symbols = new[] { symbol } } },
            };
            string message = JsonSerializer.Serialize(unsubscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Unsubscribed from Mark Price for {pair}", symbol);
            }
            return result;
        }

        public override async Task<WebsocketRequestResult> SubscribeTradesAsync(string pair)
        {
            return await SubscribeLevel2Async(pair);
        }

        public override async Task<WebsocketRequestResult> SubscribeOrderBookAsync(string pair)
        {
            return await SubscribeLevel2Async(pair);
        }

        public override async Task<WebsocketRequestResult> SubscribeLevel2Async(string pair)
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
                type = "subscribe",
                subscriptions = new[] { new { name = "l2", symbols = new[] { pair } } },
            };
            string message = JsonSerializer.Serialize(subscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Subscribed to Level2 for {pair}", pair);
            }
            return result;
        }

        public override async Task<WebsocketRequestResult> UnsubscribeTradesAsync(string pair)
        {
            return await UnsubscribeLevel2Async(pair);
        }

        public override async Task<WebsocketRequestResult> UnsubscribeOrderBookAsync(string pair)
        {
            return await UnsubscribeLevel2Async(pair);
        }

        public override async Task<WebsocketRequestResult> UnsubscribeLevel2Async(string pair)
        {
            var unsubscribeMessage = new
            {
                type = "unsubscribe",
                subscriptions = new[] { new { name = "l2", symbols = new[] { pair } } },
            };
            string message = JsonSerializer.Serialize(unsubscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Unsubscribed from Level2 for {pair}", pair);
            }
            return result;
        }

        private void GeminiPublicWebSocket_OnMessageReceived(ICEWebSocket socket, string message)
        {
            try
            {
                (int index, string typeString) = CEJson.FindStringValueInJson(
                    message,
                    "type",
                    fromEnd: true
                );
                if (index == -1)
                    return;
                switch (typeString)
                {
                    case "l2_updates":
                        GeminiL2Message l2Message =
                            JsonSerializer.Deserialize<GeminiL2Message>(message)
                            ?? throw new Exception("Failed to deserialize l2 message.");
                        ProcessOrderBookMessage(l2Message);
                        ProcessTradeMessage(l2Message);
                        return;
                    case "trade":
                        GeminiTradeMessage tradeMessage =
                            JsonSerializer.Deserialize<GeminiTradeMessage>(message)
                            ?? throw new Exception("Failed to deserialize trade message.");
                        ProcessTradeMessage(tradeMessage);
                        return;
                    case "update":
                        return;
                    case "mark_price_updates":
                        GeminiMarkPriceMessage markPriceMessage =
                            JsonSerializer.Deserialize<GeminiMarkPriceMessage>(message)
                            ?? throw new Exception("Failed to deserialize mark price message.");
                        ProcessMarkPriceMessage(markPriceMessage);
                        return;
                }
                if (typeString.StartsWith("candles"))
                {
                    GeminiCandlestickMessage candleMessage =
                        JsonSerializer.Deserialize<GeminiCandlestickMessage>(message)
                        ?? throw new Exception("Failed to deserialize candle message.");
                    string symbol = candleMessage.Symbol;
                    if (
                        _candlestickSubscriptionsToSecondIntervalsTable.TryGetValue(
                            symbol,
                            out Dictionary<string, int>? data
                        )
                        && data != null
                    )
                    {
                        if (data.TryGetValue(typeString, out int periodSeconds))
                        {
                            ProcessCandlestickMessage(candleMessage, periodSeconds);
                        }
                        else
                        {
                            throw new Exception($"Failed to find period seconds for {typeString}");
                        }
                    }
                    else
                    {
                        throw new Exception($"Failed to find period seconds for {typeString}");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Logger.Error("{exchange}: Error parsing message: {ex}", Name, ex);
            }
        }

        public void ProcessMarkPriceMessage(GeminiMarkPriceMessage message)
        {
            if (
                LiveMarkPriceCandlesticks
                && _activeCandlesticks.TryGetValue(
                    message.Symbol,
                    out GeminiLiveCandlesticks? candles
                )
                && candles != null
            )
            {
                foreach (var change in message.Changes)
                {
                    candles.UpdateCandlestick(change.MarkPrice);
                }
                foreach (CECandlestickTimeFrame timeFrame in _subscribedTimeframes[message.Symbol])
                {
                    CECandlestick candle = candles.GetCandlestick(timeFrame);
                    if (candle != null)
                    {
                        CandlestickUpdate?.Invoke(candle);
                    }
                }
            }
        }

        public void ProcessCandlestickMessage(GeminiCandlestickMessage message, int periodSeconds)
        {
            CECandlestickTimeFrame timeFrame = GetTimeframe(periodSeconds);
            foreach (var candle in message.Candles)
            {
                DateTimeOffset startTime = DateTimeOffset.FromUnixTimeMilliseconds(
                    candle.Timestamp
                );
                DateTimeOffset endTime = startTime.AddSeconds(periodSeconds);
                CandlestickUpdate?.Invoke(
                    new CECandlestick()
                    {
                        Symbol = message.Symbol,
                        Exchange = CEExchangeType.Gemini,
                        ReceivedTimestamp = DateTimeOffset.UtcNow,
                        StartTime = startTime,
                        EndTime = endTime,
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

        public void ProcessOrderBookMessage(GeminiL2Message l2)
        {
            if (l2.Changes == null || l2.Changes.Count == 0)
                return;

            AcquireOrderBookLock(l2.Symbol);
            try
            {
                if (!Bids.TryGetValue(l2.Symbol, out var bids))
                {
                    bids = new Dictionary<decimal, decimal>();
                    Bids.Add(l2.Symbol, bids);
                }
                else
                {
                    bids.Clear();
                }
                if (!Asks.TryGetValue(l2.Symbol, out var asks))
                {
                    asks = new Dictionary<decimal, decimal>();
                    Asks.Add(l2.Symbol, asks);
                }
                else
                {
                    asks.Clear();
                }
                foreach (var change in l2.Changes)
                {
                    if (change.IsBid)
                    {
                        bids.Add(change.Price, change.Quantity);
                    }
                    else
                    {
                        asks.Add(change.Price, change.Quantity);
                    }
                }
                bool hasUpdate = false;
                CEBook book = GetCombinedBook(l2.Symbol, bids, asks, ref hasUpdate);
                if (hasUpdate)
                {
                    OrderBookUpdate?.Invoke(book);
                }
            }
            finally
            {
                ReleaseOrderBookLock(l2.Symbol);
            }
        }

        private void ProcessTradeMessage(GeminiTradeMessage trade)
        {
            TradeUpdate?.Invoke(
                new CETrade()
                {
                    Price = trade.Price,
                    Size = trade.Quantity,
                    Symbol = trade.Symbol,
                    Side = trade.Side == "buy" ? CETradeSide.Buy : CETradeSide.Sell,
                    Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(trade.Timestamp),
                    ReceivedTimestamp = DateTimeOffset.UtcNow,
                    Exchange = CEConfiguration.Name,
                }
            );
        }

        private void ProcessTradeMessage(GeminiL2Message l2)
        {
            if (l2.Trades == null || l2.Trades.Count == 0)
            {
                return;
            }
            foreach (GeminiTradeMessage trade in l2.Trades)
            {
                ProcessTradeMessage(trade);
            }
        }
    }

    public class GeminiLiveCandlesticks
    {
        public Dictionary<CECandlestickTimeFrame, CECandlestick>? _candles;
        public CECandlestick OneMinute { get; set; } = new CECandlestick();
        public CECandlestick FiveMinute { get; set; } = new CECandlestick();
        public CECandlestick FifteenMinute { get; set; } = new CECandlestick();
        public CECandlestick OneHour { get; set; } = new CECandlestick();
        public CECandlestick FourHour { get; set; } = new CECandlestick();
        public CECandlestick OneDay { get; set; } = new CECandlestick();

        public GeminiLiveCandlesticks(string symbol)
        {
            DateTime now = DateTime.UtcNow;
            DateTime oneMinuteStart = GetRoundedStartTime(CECandlestickTimeFrame.OneMinute);
            DateTime fiveMinuteStart = GetRoundedStartTime(CECandlestickTimeFrame.FiveMinutes);
            DateTime fifteenMinuteStart = GetRoundedStartTime(
                CECandlestickTimeFrame.FifteenMinutes
            );
            DateTime oneHourStart = GetRoundedStartTime(CECandlestickTimeFrame.OneHour);
            DateTime fourHourStart = GetRoundedStartTime(CECandlestickTimeFrame.FourHours);
            DateTime oneDayStart = GetRoundedStartTime(CECandlestickTimeFrame.OneDay);
            DateTime oneMinuteEnd = oneMinuteStart.AddMinutes(1);
            DateTime fiveMinuteEnd = fiveMinuteStart.AddMinutes(5);
            DateTime fifteenMinuteEnd = fifteenMinuteStart.AddMinutes(15);
            DateTime oneHourEnd = oneHourStart.AddHours(1);
            DateTime fourHourEnd = fourHourStart.AddHours(4);
            DateTime oneDayEnd = oneDayStart.AddDays(1);

            OneMinute = new CECandlestick()
            {
                Symbol = symbol,
                Exchange = CEExchangeType.Gemini,
                Timeframe = CECandlestickTimeFrame.OneMinute,
                StartTime = oneMinuteStart,
                EndTime = oneMinuteEnd,
            };

            FiveMinute = new CECandlestick()
            {
                Symbol = symbol,
                Exchange = CEExchangeType.Gemini,
                Timeframe = CECandlestickTimeFrame.FiveMinutes,
                StartTime = fiveMinuteStart,
                EndTime = fiveMinuteEnd,
            };

            FifteenMinute = new CECandlestick()
            {
                Symbol = symbol,
                Exchange = CEExchangeType.Gemini,
                Timeframe = CECandlestickTimeFrame.FifteenMinutes,
                StartTime = fifteenMinuteStart,
                EndTime = fifteenMinuteEnd,
            };

            OneHour = new CECandlestick()
            {
                Symbol = symbol,
                Exchange = CEExchangeType.Gemini,
                Timeframe = CECandlestickTimeFrame.OneHour,
                StartTime = oneHourStart,
                EndTime = oneHourEnd,
            };

            FourHour = new CECandlestick()
            {
                Symbol = symbol,
                Exchange = CEExchangeType.Gemini,
                Timeframe = CECandlestickTimeFrame.FourHours,
                StartTime = fourHourStart,
                EndTime = fourHourEnd,
            };

            OneDay = new CECandlestick()
            {
                Symbol = symbol,
                Exchange = CEExchangeType.Gemini,
                Timeframe = CECandlestickTimeFrame.OneDay,
                StartTime = oneDayStart,
                EndTime = oneDayEnd,
            };

            _candles = new Dictionary<CECandlestickTimeFrame, CECandlestick>()
            {
                { CECandlestickTimeFrame.OneMinute, OneMinute },
                { CECandlestickTimeFrame.FiveMinutes, FiveMinute },
                { CECandlestickTimeFrame.FifteenMinutes, FifteenMinute },
                { CECandlestickTimeFrame.OneHour, OneHour },
                { CECandlestickTimeFrame.FourHours, FourHour },
                { CECandlestickTimeFrame.OneDay, OneDay },
            };
        }

        public CECandlestick GetCandlestick(CECandlestickTimeFrame timeFrame)
        {
            if (_candles == null)
                throw new InvalidOperationException("Candlestick dictionary is null.");
            if (_candles.TryGetValue(timeFrame, out CECandlestick? candle))
            {
                return candle;
            }
            else
            {
                throw new InvalidDataException($"Failed to find candlestick for {timeFrame}");
            }
        }

        public void UpdateCandlestick(decimal price)
        {
            foreach (var candle in _candles.Values)
            {
                if (DateTime.UtcNow > candle.EndTime)
                {
                    candle.StartTime = candle.EndTime;
                    candle.EndTime = candle.EndTime.AddSeconds(
                        CEWebSocketPublic.GetTimeframe(candle.Timeframe)
                    );
                    candle.Open = 0;
                    candle.High = 0;
                    candle.Low = 0;
                }
                if (candle.Open == 0)
                {
                    candle.Open = price;
                }
                if (price > candle.High)
                {
                    candle.High = price;
                }
                if (price < candle.Low || candle.Low == 0)
                {
                    candle.Low = price;
                }
                candle.Close = price;
            }
        }

        public DateTime GetRoundedStartTime(CECandlestickTimeFrame timeframe)
        {
            switch (timeframe)
            {
                case CECandlestickTimeFrame.OneMinute:
                    return DateTime.UtcNow.AddSeconds(-DateTime.UtcNow.Second);
                case CECandlestickTimeFrame.FiveMinutes:
                    return DateTime.UtcNow.AddSeconds(
                        -DateTime.UtcNow.Second - (DateTime.UtcNow.Minute % 5) * 60
                    );
                case CECandlestickTimeFrame.FifteenMinutes:
                    return DateTime.UtcNow.AddSeconds(
                        -DateTime.UtcNow.Second - (DateTime.UtcNow.Minute % 15) * 60
                    );
                case CECandlestickTimeFrame.OneHour:
                    return DateTime.UtcNow.AddSeconds(
                        -DateTime.UtcNow.Second - (DateTime.UtcNow.Minute % 60) * 60
                    );
                case CECandlestickTimeFrame.FourHours:
                    return DateTime.UtcNow.AddSeconds(
                        -DateTime.UtcNow.Second - (DateTime.UtcNow.Minute % 240) * 60
                    );
                case CECandlestickTimeFrame.OneDay:
                    return DateTime.UtcNow.AddSeconds(
                        -DateTime.UtcNow.Second
                            - DateTime.UtcNow.Minute * 60
                            - (DateTime.UtcNow.Hour % 24) * 3600
                    );
                default:
                    throw new ArgumentOutOfRangeException(nameof(timeframe), timeframe, null);
            }
        }
    }
}
