/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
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
    public class DrasilExchangeCom(DrasilAccount configuration) : DrasilExchange(configuration)
    {
        private static readonly ILogger _logger = Log.ForContext<DrasilExchangeCom>();
        private readonly Dictionary<string, DepthOfBookMsg> _depthOfBookMessages =
            new Dictionary<string, DepthOfBookMsg>();
        private readonly Dictionary<string, TradeMsg> _tradeMessages =
            new Dictionary<string, TradeMsg>();
        private readonly Dictionary<
            string,
            Dictionary<TimeframeType, CandlestickMsg>
        > _candlestickMessages =
            new Dictionary<string, Dictionary<TimeframeType, CandlestickMsg>>();
        private CryptoComClient? _cryptoComClient;
        private CryptoComPublicWebSocket? _cryptoComWebSocket;

        protected override async Task InitializeClient()
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            _cryptoComClient =
                _client as CryptoComClient
                ?? throw new InvalidCastException("Client is not expected type for exchange");
            _logger.Information(
                "Initializing crypto exchange client for {Exchange}",
                Configuration.Exchange
            );
            SubscribeOrderBookEvent += Exchange_SubscribeOrderBookEvent;
            SubscribeTradesEvent += Exchange_SubscribeTradesEvent;
            SubscribeCandlesticksEvent += Exchange_SubscribeCandlesticksEvent;
            await _client.Initialize();
            _exchangeId = CEMapperUtilities.ExchangeMap[CEExchangeType.CryptoCom];
            _ = PollLatency(Globals.AppCts);
        }

        private async void Exchange_SubscribeOrderBookEvent(string symbol)
        {
            string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                _client,
                symbol
            );
            SymbolMapperUtilities.RegisterWebsocketSymbolPair(symbol, exchangeSymbol);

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

            _depthOfBookMessages[symbol] = depthOfBookMsg;
        }

        private async void Exchange_SubscribeTradesEvent(string symbol)
        {
            string exchangeSymbol = SymbolMapperUtilities.GetWebsocketExchangeSymbol(
                _client,
                symbol
            );
            SymbolMapperUtilities.RegisterWebsocketSymbolPair(symbol, exchangeSymbol);

            if (_publicWebSocket == null)
            {
                throw new InvalidOperationException("Public WebSocket not initialized");
            }

            // Subscribe to websocket trades
            WebsocketRequestResult result = await _publicWebSocket.SubscribeTradesAsync(exchangeSymbol);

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
            SymbolMapperUtilities.RegisterWebsocketSymbolPair(symbol, exchangeSymbol);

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
                _publicWebSocket = new CryptoComPublicWebSocket(_client.Configuration)
                {
                    ProcessDataEvents = false,
                };
                _publicWebSocket.OnMessageReceived += ProcessMarketDataMesage;
                _publicWebSocket.OnDisconnected += _publicWebSocket_OnDisconnected;
                await _publicWebSocket.ConnectAsync();
                await _publicWebSocket.StartAsync();
                _cryptoComWebSocket = _publicWebSocket as CryptoComPublicWebSocket;
                _logger.Information(
                    "Initialized public client for account {Exchange}",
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
            return new CryptoComClient(cEExchange);
        }

        protected override void ProcessMarketDataMesage(ICEWebSocket socket, string message)
        {
            long startTime = Stopwatch.GetTimestamp();

            string? channel = CEJson.FindStringValueInJson(message, "channel").value;
            if (channel == null)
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
                        _ = Task.Factory.StartNew(async () =>
                            await _publicWebSocket!.SendRequestAsync(
                                JsonSerializer.Serialize(heartbeat)
                            )
                        );
                    }
                }
                return;
            }
            switch (channel)
            {
                case "book":
                    CryptoComOrderBookSnapshotMessage? bookSnapshotMessage =
                        JsonSerializer.Deserialize<CryptoComOrderBookSnapshotMessage>(message);
                    if (bookSnapshotMessage != null)
                    {
                        ProcessBookSnapshotMessage(bookSnapshotMessage);
                    }
                    break;
                case "book.update":
                    CryptoComOrderBookUpdateMessage? bookUpdateMessage =
                        JsonSerializer.Deserialize<CryptoComOrderBookUpdateMessage>(message);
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
            UpdatePublicDataReceivedTime();
            long elapsedTicks = Stopwatch.GetTimestamp() - startTime;
            Interlocked.Add(ref _averageLatencyTicks, elapsedTicks);
            Interlocked.Increment(ref _latencyMeasurements);
        }

        private void ProcessBookSnapshotMessage(CryptoComOrderBookSnapshotMessage update)
        {
            if (update == null)
            {
                return;
            }
            string globalSymbol = SymbolMapperUtilities.GetCachedGlobalSymbol(update.Result.Symbol);
            foreach (var book in update.Result.Data)
            {
                _depthOfBookMessages.Remove(globalSymbol);
                DepthOfBookMsg msg = new DepthOfBookMsg()
                {
                    Exchange = _exchangeId,
                    InstrumentId = Globals.GetInstrumentId(globalSymbol),
                    SeqId = 0,
                    BidCount = 0,
                    AskCount = 0,
                    AskPrice = new ulong[10],
                    AskQuantity = new ulong[10],
                    BidPrice = new ulong[10],
                    BidQuantity = new ulong[10],
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                ProcessDepthSnapshotMessage(ref msg, book);
                _depthOfBookMessages[globalSymbol] = msg;
                OrderBookUpdate(msg.InstrumentId, msg.ToBytes());
            }
        }

        private static void ProcessDepthSnapshotMessage(
            ref DepthOfBookMsg msg,
            CryptoComOrderBookSnapshotData update
        )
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

        private void ProcessBookUpdateMessage(CryptoComOrderBookUpdateMessage message)
        {
            if (message == null)
            {
                return;
            }
            string globalSymbol = SymbolMapperUtilities.GetCachedGlobalSymbol(message.Result.Symbol);
            if (_depthOfBookMessages.TryGetValue(globalSymbol, out DepthOfBookMsg msg))
            {
                foreach (var update in message.Result.Data)
                {
                    ProcessDepthUpdateMessage(ref msg, update.Update);
                    _depthOfBookMessages[globalSymbol] = msg;
                    OrderBookUpdate(msg.InstrumentId, msg.ToBytes());
                }
            }
        }

        private void ProcessDepthUpdateMessage(ref DepthOfBookMsg msg, CryptoComOrderBook update)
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

        private void ProcessTradeMessage(CryptoComTradeMessage message)
        {
            string globalSymbol = SymbolMapperUtilities.GetCachedGlobalSymbol(message.Result.Symbol);
            foreach (var update in message.Result.Data)
            {
                if (_tradeMessages.TryGetValue(globalSymbol, out TradeMsg msg))
                {
                    msg.Price = Globals.ScaleValue(update.Price);
                    msg.Quantity = Globals.ScaleValue(update.Quantity);
                    msg.SeqId = unchecked(msg.SeqId + 1UL);
                    msg.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    _tradeMessages[globalSymbol] = msg;
                    TradeUpdate(msg.InstrumentId, msg.ToBytes());
                }
                else
                {
                    msg = new TradeMsg()
                    {
                        Exchange = _exchangeId,
                        InstrumentId = Globals.GetInstrumentId(globalSymbol),
                        Price = Globals.ScaleValue(update.Price),
                        Quantity = Globals.ScaleValue(update.Quantity),
                        SeqId = 0,
                        Side = OrderSideType.Unknown,
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    _tradeMessages.Add(globalSymbol, msg);
                }
            }
        }

        private void ProcessCandlestickMessage(CryptoComCandlestickMessage message)
        {
            string globalSymbol = SymbolMapperUtilities.GetCachedGlobalSymbol(message.Result.Symbol);
            long timeframeMs = _cryptoComWebSocket.TimeframeMap[message.Result.Interval];
            TimeframeType timeframe = TimeframeUtilities.GetTimframeFromMs(timeframeMs);
            foreach (var candle in message.Result.Data)
            {
                if (_candlestickMessages.TryGetValue(globalSymbol, out var timeframeDict))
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
                        InstrumentId = Globals.GetInstrumentId(globalSymbol),
                        BaseVolume = Globals.ScaleValue(candle.Volume),
                        QuoteVolume = Globals.ScaleValue(candle.Volume * candle.Close),
                        StartTime = candle.Timestamp,
                        EndTime = candle.Timestamp + timeframeMs,
                        Timeframe = timeframe,
                        OpenPrice = Globals.ScaleValue(candle.Open),
                        ClosePrice = Globals.ScaleValue(candle.Close),
                        HighPrice = Globals.ScaleValue(candle.High),
                        LowPrice = Globals.ScaleValue(candle.Low),
                        SeqId = 0,
                        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    };
                    timeframeDict[timeframe] = msg;
                    _candlestickMessages[globalSymbol] = timeframeDict;
                    CandlestickUpdate(msg.InstrumentId, msg.ToBytes());
                }
            }
        }
    }
}
