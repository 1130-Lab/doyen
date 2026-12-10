/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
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
using Serilog;

namespace Drasil.VenueSharp
{
    public class DrasilExchangeGemini(DrasilAccount configuration) : DrasilExchange(configuration)
    {
        private static readonly ILogger _logger = Log.ForContext<DrasilExchangeGemini>();
        private readonly Dictionary<string, DepthOfBookMsg> _depthOfBookMessages =
            new Dictionary<string, DepthOfBookMsg>();
        private readonly Dictionary<string, TradeMsg> _tradeMessages =
            new Dictionary<string, TradeMsg>();
        private readonly Dictionary<
            string,
            Dictionary<TimeframeType, CandlestickMsg>
        > _candlestickMessages =
            new Dictionary<string, Dictionary<TimeframeType, CandlestickMsg>>();
        private GeminiClient _geminiClient;
        private GeminiPublicWebSocket _geminiPublicWebSocket;

        protected override async Task InitializeClient()
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            _geminiClient =
                _client as GeminiClient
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

            // Gemini uses level2 which includes both order book and trades
            // The subscription is already handled in SubscribeOrderBookEvent
            _tradesSubscriptions[symbol] = SubscriptionState.Subscribed;
            Log.Information(
                "Successfully subscribed to trades (via level2): {ExchangeSymbol} ({Symbol}) on {Exchange}",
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
                _publicWebSocket = new GeminiPublicWebSocket(_client.Configuration)
                {
                    ProcessDataEvents = false,
                };
                _publicWebSocket.OnMessageReceived += ProcessMarketDataMesage;
                _publicWebSocket.OnDisconnected += _publicWebSocket_OnDisconnected;
                await _publicWebSocket.ConnectAsync();
                await _publicWebSocket.StartAsync();
                _geminiPublicWebSocket =
                    _publicWebSocket as GeminiPublicWebSocket
                    ?? throw new InvalidCastException(
                        "Public WebSocket is not expected type for exchange"
                    );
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
            return new GeminiClient(cEExchange);
        }

        protected override void ProcessMarketDataMesage(ICEWebSocket socket, string message)
        {
            long startTime = Stopwatch.GetTimestamp();

            string? channel = CEJson.FindStringValueInJson(message, "type", fromEnd: true).value;
            if (channel != null)
            {
                switch (channel)
                {
                    case "trade":
                        GeminiTradeMessage tradeMessage =
                            JsonSerializer.Deserialize<GeminiTradeMessage>(message)
                            ?? throw new Exception("Failed to deserialize trade message.");
                        ProcessTradeMessage(tradeMessage);
                        break;
                    case "l2_updates":
                        GeminiL2Message l2Message =
                            JsonSerializer.Deserialize<GeminiL2Message>(message)
                            ?? throw new Exception("Failed to deserialize l2 message.");
                        ProcessDepthMessage(l2Message);
                        ProcessTradeMessage(l2Message);
                        break;
                }

                if (channel.StartsWith("candles"))
                {
                    GeminiCandlestickMessage candleMessage =
                        JsonSerializer.Deserialize<GeminiCandlestickMessage>(message)
                        ?? throw new Exception("Failed to deserialize candle message.");
                    string symbol = candleMessage.Symbol;
                    if (
                        _geminiPublicWebSocket.CandlestickSubscriptionsToSecondIntervalsTable.TryGetValue(
                            symbol,
                            out Dictionary<string, int>? data
                        )
                        && data != null
                    )
                    {
                        if (data.TryGetValue(channel, out int periodSeconds))
                        {
                            ProcessCandlestickMessage(candleMessage, periodSeconds);
                        }
                        else
                        {
                            throw new Exception($"Failed to find period seconds for {channel}");
                        }
                    }
                    else
                    {
                        throw new Exception($"Failed to find period seconds for {channel}");
                    }
                }
            }
            UpdatePublicDataReceivedTime();
            long elapsedTicks = Stopwatch.GetTimestamp() - startTime;
            Interlocked.Add(ref _averageLatencyTicks, elapsedTicks);
            Interlocked.Increment(ref _latencyMeasurements);
        }

        private void ProcessDepthMessage(GeminiL2Message message)
        {
            if (_depthOfBookMessages.TryGetValue(message.Symbol, out DepthOfBookMsg msg))
            {
                ProcessDepthMessage(ref msg, message);
                _depthOfBookMessages[message.Symbol] = msg;
                OrderBookUpdate(msg.InstrumentId, msg.ToBytes());
            }
            else
            {
                msg = new DepthOfBookMsg()
                {
                    Exchange = _exchangeId,
                    InstrumentId = Globals.GetInstrumentId(message.Symbol),
                    SeqId = 0,
                    BidCount = 0,
                    AskCount = 0,
                    AskPrice = new ulong[10],
                    AskQuantity = new ulong[10],
                    BidPrice = new ulong[10],
                    BidQuantity = new ulong[10],
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                ProcessDepthMessage(ref msg, message);
                _depthOfBookMessages[message.Symbol] = msg;
                OrderBookUpdate(msg.InstrumentId, msg.ToBytes());
            }
        }

        private static void ProcessDepthMessage(ref DepthOfBookMsg msg, GeminiL2Message update)
        {
            msg.SeqId = unchecked(msg.SeqId + 1UL);
            msg.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var change in update.Changes)
            {
                ulong price = Globals.ScaleValue(change.Price);
                ulong quantity = Globals.ScaleValue(change.Quantity);
                if (change.IsBid)
                {
                    OrderBookUtilities.UpdateLevel(
                        msg.BidPrice,
                        msg.BidQuantity,
                        ref msg.BidCount,
                        price,
                        quantity,
                        change.IsBid
                    );
                }
                else
                {
                    OrderBookUtilities.UpdateLevel(
                        msg.AskPrice,
                        msg.AskQuantity,
                        ref msg.AskCount,
                        price,
                        quantity,
                        change.IsBid
                    );
                }
            }
        }

        private void ProcessTradeMessage(GeminiTradeMessage message)
        {
            if (_tradeMessages.TryGetValue(message.Symbol, out TradeMsg msg))
            {
                msg.Price = Globals.ScaleValue(message.Price);
                msg.Quantity = Globals.ScaleValue(message.Quantity);
                msg.SeqId = unchecked(msg.SeqId + 1UL);
                msg.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                _tradeMessages[message.Symbol] = msg;
                TradeUpdate(msg.InstrumentId, msg.ToBytes());
            }
            else
            {
                msg = new TradeMsg()
                {
                    Exchange = _exchangeId,
                    InstrumentId = Globals.GetInstrumentId(message.Symbol),
                    Price = Globals.ScaleValue(message.Price),
                    Quantity = Globals.ScaleValue(message.Quantity),
                    SeqId = 0,
                    Side = OrderSideType.Unknown,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                _tradeMessages.Add(message.Symbol, msg);
            }
        }

        private void ProcessTradeMessage(GeminiL2Message message)
        {
            if (message.Trades != null)
            {
                foreach (var trade in message.Trades)
                {
                    ProcessTradeMessage(trade);
                }
            }
        }

        private void ProcessCandlestickMessage(GeminiCandlestickMessage message, int periodSeconds)
        {
            long timeframeMs = periodSeconds * 60 * 1000;
            TimeframeType timeframe = TimeframeUtilities.GetTimframeFromMs(timeframeMs);
            foreach (GeminiCandlestick update in message.Candles)
            {
                if (_candlestickMessages.TryGetValue(message.Symbol, out var timeframeDict))
                {
                    if (timeframeDict.TryGetValue(timeframe, out var existingMsg))
                    {
                        existingMsg.StartTime = update.Timestamp;
                        existingMsg.EndTime = update.Timestamp + timeframeMs;
                        existingMsg.OpenPrice = Globals.ScaleValue(update.Open);
                        existingMsg.ClosePrice = Globals.ScaleValue(update.Close);
                        existingMsg.HighPrice = Globals.ScaleValue(update.High);
                        existingMsg.LowPrice = Globals.ScaleValue(update.Low);
                        existingMsg.BaseVolume = Globals.ScaleValue(update.Volume);
                        existingMsg.QuoteVolume = Globals.ScaleValue(update.Volume * update.Close);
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
                        InstrumentId = Globals.GetInstrumentId(message.Symbol),
                        BaseVolume = Globals.ScaleValue(update.Volume),
                        QuoteVolume = Globals.ScaleValue(update.Volume * update.Close),
                        StartTime = update.Timestamp,
                        Timeframe = timeframe,
                        OpenPrice = Globals.ScaleValue(update.Open),
                        ClosePrice = Globals.ScaleValue(update.Close),
                        HighPrice = Globals.ScaleValue(update.High),
                        LowPrice = Globals.ScaleValue(update.Low),
                        SeqId = 0,
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    timeframeDict[timeframe] = msg;
                    _candlestickMessages[message.Symbol] = timeframeDict;
                    CandlestickUpdate(msg.InstrumentId, msg.ToBytes());
                }
            }
        }
    }
}
