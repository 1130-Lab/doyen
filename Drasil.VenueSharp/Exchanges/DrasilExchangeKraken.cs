/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Json;
using CrossExchange.Crypto.Json.Kraken;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Models.Utility;
using CrossExchange.Websockets;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp.Models;
using Drasil.VenueSharp.Utilities;
using ExchangeSharp;
using Serilog;
using static System.Net.Mime.MediaTypeNames;

namespace Drasil.VenueSharp
{
    public class DrasilExchangeKraken(DrasilAccount configuration) : DrasilExchange(configuration)
    {
        private static readonly ILogger _logger = Log.ForContext<DrasilExchangeKraken>();
        private readonly Dictionary<string, DepthOfBookMsg> _depthOfBookMessages =
            new Dictionary<string, DepthOfBookMsg>();
        private readonly Dictionary<string, TradeMsg> _tradeMessages =
            new Dictionary<string, TradeMsg>();
        private readonly Dictionary<
            string,
            Dictionary<TimeframeType, CandlestickMsg>
        > _candlestickMessages =
            new Dictionary<string, Dictionary<TimeframeType, CandlestickMsg>>();
        private KrakenClient? _krakenClient;

        protected override async Task InitializeClient()
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            _krakenClient =
                _client as KrakenClient
                ?? throw new InvalidCastException("Client is not expected type for exchange");
            _logger.Information(
                "Initializing crypto exchange client for {Exchange}",
                Configuration.Exchange
            );
            SubscribeOrderBookEvent += Exchange_SubscribeOrderBookEvent;
            SubscribeTradesEvent += Exchange_SubscribeTradesEvent;
            SubscribeCandlesticksEvent += Exchange_SubscribeCandlesticksEvent;
            await _client.Initialize();
            _exchangeId = (byte)Configuration.Exchange;
            _ = PollLatency(Globals.AppCts);
        }

        private async void Exchange_SubscribeOrderBookEvent(string symbol)
        {
            string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                _client,
                symbol
            );

            if (_publicWebSocket == null)
            {
                throw new InvalidOperationException("Public WebSocket not initialized");
            }

            WebsocketRequestResult result = await _publicWebSocket.SubscribeOrderBookAsync(
                exchangeSymbol
            );

            if (result == null || !result.Success)
            {
                Log.Error(
                    "Failed to subscribe to order book: {ExchangeSymbol} ({Symbol}) on {Exchange}",
                    exchangeSymbol,
                    symbol,
                    Configuration.Exchange
                );
                return;
            }

            _orderBookSubscriptions[symbol] = SubscriptionState.Subscribed;

            Log.Information(
                "Successfully subscribed to order book: {ExchangeSymbol} ({Symbol}) on {Exchange}",
                exchangeSymbol,
                symbol,
                Configuration.Exchange
            );

            DepthOfBookMsg depthOfBookMsg = new DepthOfBookMsg()
            {
                Exchange = _exchangeId,
                InstrumentId = Globals.GetInstrumentId(symbol),
                SeqId = 0,
                BidCount = 0,
                AskCount = 0,
                AskPrice = new ulong[10],
                AskQuantity = new ulong[10],
                BidPrice = new ulong[10],
                BidQuantity = new ulong[10],
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };

            _depthOfBookMessages[exchangeSymbol] = depthOfBookMsg;
        }

        private async void Exchange_SubscribeTradesEvent(string symbol)
        {
            string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                _client,
                symbol
            );

            if (_publicWebSocket == null)
            {
                throw new InvalidOperationException("Public WebSocket not initialized");
            }

            var trades = await _krakenClient.GetTimeAndSales(
                await SymbolMapperUtilities.GetExchangeSymbol(_client, symbol)
            );
            if (trades != null)
            {
                foreach (var trade in trades)
                {
                    ProcessTradeMessage(
                        new KrakenTradeMessage()
                        {
                            Channel = "trade",
                            Type = "trade",
                            Data = new List<KrakenTrade>()
                            {
                                new KrakenTrade()
                                {
                                    Symbol = symbol,
                                    Price = trade.Price,
                                    Quantity = trade.Size,
                                    Timestamp = trade.Timestamp,
                                    Side = trade.Side == CETradeSide.Buy ? "buy" : "sell",
                                },
                            },
                        }
                    );
                }
            }

            // Subscribe to websocket trades
            WebsocketRequestResult result = await _publicWebSocket.SubscribeTradesAsync(
                exchangeSymbol
            );

            if (result == null || !result.Success)
            {
                Log.Error(
                    "Failed to subscribe to trades: {ExchangeSymbol} ({Symbol}) on {Exchange}",
                    exchangeSymbol,
                    symbol,
                    Configuration.Exchange
                );
                _tradesSubscriptions[symbol] = SubscriptionState.None;
                return;
            }

            _tradesSubscriptions[symbol] = SubscriptionState.Subscribed;
            Log.Information(
                "Successfully subscribed to trades: {ExchangeSymbol} ({Symbol}) on {Exchange}",
                exchangeSymbol,
                symbol,
                Configuration.Exchange
            );
        }

        private async void Exchange_SubscribeCandlesticksEvent(
            string subscriptionKey,
            string symbol,
            int periodSeconds
        )
        {
            string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                _client,
                symbol
            );

            if (_publicWebSocket == null)
            {
                throw new InvalidOperationException("Public WebSocket not initialized");
            }

            var candles = await _krakenClient.GetCandlestickDataAsync(
                exchangeSymbol,
                periodSeconds
            );

            if (candles != null)
            {
                foreach (var candle in candles)
                {
                    ProcessCandlestickMessage(
                        new KrakenCandlestickMessage()
                        {
                            Channel = "ohlc",
                            Type = "ohlc",
                            Data = new List<KrakenCandlestick>()
                            {
                                new KrakenCandlestick()
                                {
                                    Symbol = exchangeSymbol,
                                    Interval = periodSeconds / 60,
                                    Open = candle.Open,
                                    Close = candle.Close,
                                    High = candle.High,
                                    Low = candle.Low,
                                    Volume = candle.BaseVolume,
                                    IntervalBegin = candle.StartTime,
                                },
                            },
                        }
                    );
                }
            }

            // Subscribe to websocket candlesticks
            await _publicWebSocket.SubscribeCandlesticksAsync(exchangeSymbol, periodSeconds);
            _candlestickSubscriptions[subscriptionKey] = SubscriptionState.Subscribed;

            Log.Information(
                "Successfully subscribed to candlesticks: {ExchangeSymbol} ({Key}) on {Exchange}",
                exchangeSymbol,
                subscriptionKey,
                Configuration.Exchange
            );
        }

        protected override async Task<bool> InitializePublicClient()
        {
            try
            {
                if (_client == null)
                    throw new InvalidOperationException("Client not initialized");
                _publicWebSocket = new KrakenPublicWebSocket(_client.Configuration)
                {
                    ProcessDataEvents = false,
                };
                _publicWebSocket.OnMessageReceived += ProcessMarketDataMesage;
                _publicWebSocket.OnDisconnected += _publicWebSocket_OnDisconnected;
                await _publicWebSocket.ConnectAsync();
                await _publicWebSocket.StartAsync();
                _logger.Information(
                    "Initialized public client for {Exchange}",
                    Configuration.Exchange
                );
                return true;
            }
            catch (Exception ex)
            {
                Log.Logger.Error(
                    ex,
                    $"[DoyenExchange] Error initializing public client for account {Configuration.Exchange}: {ex.Message}"
                );
            }
            return false;
        }

        protected override ICrossExchangeClient SetupClient(DrasilAccount exchange)
        {
            CEExchange cEExchange = new CEExchange()
            {
                PublicAPIKey = exchange.PublicAPIKey,
                PrivateAPIKey = exchange.PrivateAPIKey,
            };
            _logger.Information(
                "Setting up crypto exchange client for {Exchange}",
                exchange.Exchange
            );
            return new KrakenClient(cEExchange);
        }

        protected override void ProcessMarketDataMesage(ICEWebSocket socket, string message)
        {
            long startTime = Stopwatch.GetTimestamp();

            (int index, string? channel) = CEJson.FindStringValueInJson(message, "channel");
            if (channel == null)
                return;
            (index, string? type) = CEJson.FindStringValueInJson(message, "type", index);
            if (type == null)
                return;

            switch (channel)
            {
                case "trade":
                    KrakenTradeMessage? tradeMessage =
                        JsonSerializer.Deserialize<KrakenTradeMessage>(message);
                    if (message != null)
                    {
                        ProcessTradeMessage(tradeMessage);
                    }
                    break;
                case "book":
                    KrakenOrderBookMessage? bookMessage =
                        JsonSerializer.Deserialize<KrakenOrderBookMessage>(message);
                    if (bookMessage != null)
                    {
                        ProcessDepthMessage(bookMessage);
                    }
                    break;
                case "ohlc":
                    KrakenCandlestickMessage? candleMessage =
                        JsonSerializer.Deserialize<KrakenCandlestickMessage>(message);
                    if (candleMessage != null)
                    {
                        ProcessCandlestickMessage(candleMessage);
                    }
                    break;
            }
            UpdatePublicDataReceivedTime();
            long elapsedTicks = Stopwatch.GetTimestamp() - startTime;
            Interlocked.Add(ref _averageLatencyTicks, elapsedTicks);
            Interlocked.Increment(ref _latencyMeasurements);
        }

        private void ProcessDepthMessage(KrakenOrderBookMessage update)
        {
            if (update == null)
            {
                return;
            }
            foreach (var book in update.Data)
            {
                if (_depthOfBookMessages.TryGetValue(book.Symbol, out DepthOfBookMsg msg))
                {
                    ProcessDepthMessage(ref msg, book);
                    _depthOfBookMessages[book.Symbol] = msg;
                    OrderBookUpdate(msg.InstrumentId, msg.ToBytes());
                }
                else
                {
                    msg = new DepthOfBookMsg()
                    {
                        Exchange = _exchangeId,
                        InstrumentId = Globals.GetInstrumentId(book.Symbol),
                        SeqId = 0,
                        BidCount = 0,
                        AskCount = 0,
                        AskPrice = new ulong[10],
                        AskQuantity = new ulong[10],
                        BidPrice = new ulong[10],
                        BidQuantity = new ulong[10],
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    ProcessDepthMessage(ref msg, book);
                    _depthOfBookMessages[book.Symbol] = msg;
                    OrderBookUpdate(msg.InstrumentId, msg.ToBytes());
                }
            }
        }

        private static void ProcessDepthMessage(ref DepthOfBookMsg msg, KrakenOrderBook update)
        {
            msg.SeqId = unchecked(msg.SeqId + 1UL);
            msg.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (update.Asks != null)
            {
                foreach (var ask in update.Asks)
                {
                    ulong price = Globals.ScaleValue(ask.Price);
                    ulong quantity = Globals.ScaleValue(ask.Quantity);
                    OrderBookUtilities.UpdateLevel(
                        msg.AskPrice,
                        msg.AskQuantity,
                        ref msg.AskCount,
                        price,
                        quantity,
                        false
                    );
                }
            }

            if (update.Bids != null)
            {
                foreach (var bid in update.Bids)
                {
                    ulong price = Globals.ScaleValue(bid.Price);
                    ulong quantity = Globals.ScaleValue(bid.Quantity);
                    OrderBookUtilities.UpdateLevel(
                        msg.BidPrice,
                        msg.BidQuantity,
                        ref msg.BidCount,
                        price,
                        quantity,
                        true
                    );
                }
            }
        }

        private void ProcessTradeMessage(KrakenTradeMessage message)
        {
            foreach (var update in message.Data)
            {
                if (_tradeMessages.TryGetValue(update.Symbol, out TradeMsg msg))
                {
                    msg.Price = Globals.ScaleValue(update.Price);
                    msg.Quantity = Globals.ScaleValue(update.Quantity);
                    msg.SeqId = unchecked(msg.SeqId + 1UL);
                    msg.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    _tradeMessages[update.Symbol] = msg;
                    TradeUpdate(msg.InstrumentId, msg.ToBytes());
                }
                else
                {
                    msg = new TradeMsg()
                    {
                        Exchange = _exchangeId,
                        InstrumentId = Globals.GetInstrumentId(update.Symbol),
                        Price = Globals.ScaleValue(update.Price),
                        Quantity = Globals.ScaleValue(update.Quantity),
                        SeqId = 0,
                        Side = OrderSideType.Unknown,
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    _tradeMessages.Add(update.Symbol, msg);
                }
            }
        }

        private void ProcessCandlestickMessage(KrakenCandlestickMessage message)
        {
            long timeframeMs = message.Data[0].Interval * 60 * 1000;
            TimeframeType timeframe = TimeframeUtilities.GetTimframeFromMs(timeframeMs);
            foreach (var candle in message.Data)
            {
                if (_candlestickMessages.TryGetValue(candle.Symbol, out var timeframeDict))
                {
                    if (timeframeDict.TryGetValue(timeframe, out var existingMsg))
                    {
                        existingMsg.OpenPrice = Globals.ScaleValue(candle.Open);
                        existingMsg.ClosePrice = Globals.ScaleValue(candle.Close);
                        existingMsg.HighPrice = Globals.ScaleValue(candle.High);
                        existingMsg.LowPrice = Globals.ScaleValue(candle.Low);
                        existingMsg.BaseVolume = Globals.ScaleValue(candle.Volume);
                        existingMsg.QuoteVolume = Globals.ScaleValue(candle.Volume * candle.Close);
                        existingMsg.SeqId = unchecked(existingMsg.SeqId + 1UL);
                        existingMsg.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        timeframeDict[timeframe] = existingMsg;
                        CandlestickUpdate(existingMsg.InstrumentId, existingMsg.ToBytes());
                    }
                }
                else
                {
                    timeframeDict = new Dictionary<TimeframeType, CandlestickMsg>();
                    CandlestickMsg msg = new CandlestickMsg()
                    {
                        Exchange = _exchangeId,
                        InstrumentId = Globals.GetInstrumentId(candle.Symbol),
                        BaseVolume = Globals.ScaleValue(candle.Volume),
                        QuoteVolume = Globals.ScaleValue(candle.Volume * candle.Close),
                        StartTime = candle.IntervalBegin.ToUnixTimeMilliseconds(),
                        EndTime = candle
                            .IntervalBegin.AddMilliseconds(timeframeMs)
                            .ToUnixTimeMilliseconds(),
                        Timeframe = timeframe,
                        OpenPrice = Globals.ScaleValue(candle.Open),
                        ClosePrice = Globals.ScaleValue(candle.Close),
                        HighPrice = Globals.ScaleValue(candle.High),
                        LowPrice = Globals.ScaleValue(candle.Low),
                        SeqId = 0,
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    timeframeDict[timeframe] = msg;
                    _candlestickMessages[candle.Symbol] = timeframeDict;
                    CandlestickUpdate(msg.InstrumentId, msg.ToBytes());
                }
            }
        }
    }
}
