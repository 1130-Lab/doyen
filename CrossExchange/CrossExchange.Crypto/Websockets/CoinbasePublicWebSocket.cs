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
    public class CoinbasePublicWebSocket : CEWebSocketPublic
    {
        private readonly CoinbaseAuthenticator _coinbaseJwtHandler;
        private readonly Dictionary<
            string,
            Dictionary<CECandlestickTimeFrame, ArtificialCandlestickManager>
        > _candlestickManagers = new();

        /// <summary>
        ///
        /// </summary>
        /// <param name="coinbaseConfig"></param>
        /// <param name="subscribeEvents">Subscribes to events for data processing.</param>
        public CoinbasePublicWebSocket(CEExchange coinbaseConfig)
            : base(coinbaseConfig, "wss://advanced-trade-ws.coinbase.com")
        {
            Depth = 50;
            IsSnapshotOnly = false;
            LargeMessages = true;
            if (ProcessDataEvents)
            {
                OnMessageReceived += CoinbasePublicWebSocket_OnMessageReceived;
            }
            _coinbaseJwtHandler = new CoinbaseAuthenticator(
                coinbaseConfig.PublicAPIKey,
                coinbaseConfig.PrivateAPIKey
            );
            this.OnConnected += CoinbasePublicWebSocket_OnConnected;
        }

        private async void CoinbasePublicWebSocket_OnConnected(ICEWebSocket obj)
        {
            await SubscribeHeartbeatsAsync();
        }

        public override async Task<WebsocketRequestResult> SubscribeHeartbeatsAsync()
        {
            var subscribeMessage = new
            {
                type = "subscribe",
                channel = "heartbeats",
                jwt = _coinbaseJwtHandler.AuthToken,
            };
            string message = JsonSerializer.Serialize(subscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Subscribed to heartbeats");
            }
            return result;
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
                type = "subscribe",
                product_ids = new[] { pair },
                channel = "candles",
                jwt = _coinbaseJwtHandler.AuthToken,
            };
            if (_candlestickManagers.TryGetValue(pair, out var existingManagers))
            {
                if (existingManagers.TryGetValue(timeFrame, out var existingManager))
                {
                    existingManager.LoadCandlesFromTimeSeries(
                        new Dictionary<DateTimeOffset, decimal>()
                    );
                }
                else
                {
                    _candlestickManagers[pair]
                        .Add(
                            timeFrame,
                            new ArtificialCandlestickManager(
                                timeFrameMinutes * 60,
                                timeFrame,
                                CEExchangeType.Coinbase,
                                pair
                            )
                        );
                }
            }
            else
            {
                _candlestickManagers.Add(
                    pair,
                    new Dictionary<CECandlestickTimeFrame, ArtificialCandlestickManager>()
                );
                _candlestickManagers[pair]
                    .Add(
                        timeFrame,
                        new ArtificialCandlestickManager(
                            timeFrameMinutes * 60,
                            timeFrame,
                            CEExchangeType.Coinbase,
                            pair
                        )
                    );
            }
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
            if (_candlestickManagers.TryGetValue(pair, out var existingManagers))
            {
                if (existingManagers.Remove(timeFrame) && existingManagers.Count == 0)
                {
                    _candlestickManagers.Remove(pair);
                }
            }
            var unsubscribeMessage = new
            {
                type = "unsubscribe",
                product_ids = new[] { pair },
                channel = "candles",
                jwt = _coinbaseJwtHandler.AuthToken,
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

            var subscribeMessage = new
            {
                type = "subscribe",
                product_ids = new[] { pair },
                channel = "level2",
                jwt = _coinbaseJwtHandler.AuthToken,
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
                type = "unsubscribe",
                product_ids = new[] { pair },
                channel = "level2",
                jwt = _coinbaseJwtHandler.AuthToken,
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
                type = "subscribe",
                product_ids = new[] { pair },
                channel = "market_trades",
                jwt = _coinbaseJwtHandler.AuthToken,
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
                type = "unsubscribe",
                product_ids = new[] { pair },
                channel = "market_trades",
                jwt = _coinbaseJwtHandler.AuthToken,
            };
            string message = JsonSerializer.Serialize(unsubscribeMessage);
            WebsocketRequestResult result = await SendRequestAsync(message);
            if (result.Success)
            {
                Log.Logger.Information("Unsubscribed from Trades for {pair}", pair);
            }
            return result;
        }

        private void CoinbasePublicWebSocket_OnMessageReceived(ICEWebSocket websocket, string text)
        {
            try
            {
                string? channel = CEJson.FindStringValueInJson(text, "channel").value;

                switch (channel)
                {
                    case "heartbeat":
                        break;
                    case "l2_data":
                        CoinbaseOrderBookMessage? bookMessage =
                            JsonSerializer.Deserialize<CoinbaseOrderBookMessage>(text);
                        if (bookMessage != null)
                        {
                            ProcessOrderBookMessage(bookMessage);
                        }
                        break;
                    case "market_trades":
                        CoinbaseTradeMessage? tradeMessage =
                            JsonSerializer.Deserialize<CoinbaseTradeMessage>(text);
                        if (tradeMessage != null)
                        {
                            ProcessTradeMessage(tradeMessage);
                        }
                        break;
                    case "candles":
                        CoinbaseCandlestickMessage? candleMessage =
                            JsonSerializer.Deserialize<CoinbaseCandlestickMessage>(text);
                        if (candleMessage != null)
                        {
                            ProcessCandlestickMessage(candleMessage);
                        }
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.Logger.Error("{exchange}: Error parsing message: {ex}", Name, ex);
            }
        }

        private void ProcessCandlestickMessage(CoinbaseCandlestickMessage message)
        {
            foreach (var candleEvent in message.Events)
            {
                if (candleEvent.Type == "snapshot")
                {
                    foreach (var coinbaseCandle in candleEvent.Candlesticks)
                    {
                        if (
                            _candlestickManagers.TryGetValue(
                                coinbaseCandle.Symbol,
                                out var timeframes
                            )
                        )
                        {
                            foreach (var timeFrame in timeframes)
                            {
                                timeFrame.Value.LoadCandlesFromTimeSeries(
                                    candleEvent.Candlesticks.ToDictionary(
                                        c => c.StartTime,
                                        c => c.Close
                                    )
                                );
                                foreach (var candle in timeFrame.Value.Candlesticks)
                                {
                                    if (candle == null)
                                        continue;
                                    CandlestickUpdate?.Invoke(
                                        new CECandlestick
                                        {
                                            Symbol = coinbaseCandle.Symbol,
                                            Exchange = CEExchangeType.Coinbase,
                                            ReceivedTimestamp = DateTimeOffset.UtcNow,
                                            StartTime = candle.StartTime,
                                            EndTime = candle.StartTime.AddSeconds(
                                                timeFrame.Value.TargetFrequency
                                            ),
                                            Timeframe = timeFrame.Value.CECandlestickTimeFrame,
                                            Open = candle.Open,
                                            High = candle.High,
                                            Low = candle.Low,
                                            Close = candle.Close,
                                            BaseVolume = candle.BaseVolume,
                                            QuoteVolume = candle.Close * candle.BaseVolume,
                                        }
                                    );
                                }
                            }
                        }
                    }
                }
                else
                {
                    foreach (var candle in candleEvent.Candlesticks)
                    {
                        if (candle == null)
                            continue;
                        if (candle.Symbol == null)
                            continue;
                        if (_candlestickManagers.TryGetValue(candle.Symbol, out var timeframes))
                        {
                            foreach (var timeFrame in timeframes)
                            {
                                if (timeFrame.Value == null)
                                    continue;
                                timeFrame.Value.CandleUpdate(
                                    candle.StartTime,
                                    candle.Close,
                                    candle.Volume
                                );
                                if (timeFrame.Value.CurrentCandle == null)
                                    continue;
                                CandlestickUpdate?.Invoke(
                                    new CECandlestick
                                    {
                                        Symbol = candle.Symbol,
                                        Exchange = CEExchangeType.Coinbase,
                                        ReceivedTimestamp = DateTime.UtcNow,
                                        StartTime = candle.StartTime,
                                        EndTime = candle.StartTime.AddSeconds(
                                            timeFrame.Value.TargetFrequency
                                        ),
                                        Timeframe = timeFrame.Value.CECandlestickTimeFrame,
                                        Open = timeFrame.Value.CurrentCandle.Open,
                                        High = timeFrame.Value.CurrentCandle.High,
                                        Low = timeFrame.Value.CurrentCandle.Low,
                                        Close = timeFrame.Value.CurrentCandle.Close,
                                        BaseVolume = timeFrame.Value.CurrentCandle.BaseVolume,
                                        QuoteVolume =
                                            timeFrame.Value.CurrentCandle.Close
                                            * timeFrame.Value.CurrentCandle.BaseVolume,
                                    }
                                );
                            }
                        }
                    }
                }
            }
        }

        private void ProcessOrderBookMessage(CoinbaseOrderBookMessage message)
        {
            foreach (CoinbaseOrderBookEvent book in message.Events)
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
                    }
                    if (!Asks.TryGetValue(book.Symbol, out var asks))
                    {
                        asks = new Dictionary<decimal, decimal>();
                        Asks.Add(book.Symbol, asks);
                    }
                    else
                    {
                        asks.Clear();
                    }
                    foreach (var update in book.Updates)
                    {
                        if (update.Side == "bid")
                        {
                            bids.Add(update.PriceLevel, update.Quantity);
                        }
                        else if (update.Side == "offer")
                        {
                            asks.Add(update.PriceLevel, update.Quantity);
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

        private void ProcessTradeMessage(CoinbaseTradeMessage message)
        {
            foreach (var evt in message.Events)
            {
                foreach (var trade in evt.Trades)
                {
                    TradeUpdate?.Invoke(
                        new CETrade
                        {
                            Exchange = CEConfiguration.Name,
                            Symbol = trade.Symbol,
                            Price = trade.Price,
                            Size = trade.Size,
                            Side = trade.Side == "buy" ? CETradeSide.Buy : CETradeSide.Sell,
                            Timestamp = trade.Time,
                            ReceivedTimestamp = DateTimeOffset.UtcNow,
                        }
                    );
                }
            }
        }

        public override string GetSymbolFromGlobal(string symbol)
        {
            // Global symbology is the same as Coinbase's
            return symbol;
        }
    }
}
