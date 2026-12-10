/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Text.Json;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Json;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Websockets;
using Drasil.VenueSharp.Messages;
using Drasil.VenueSharp.Models;
using Drasil.VenueSharp.Utilities;
using NetMQ;
using Serilog;
using static Drasil.VenueSharp.DrasilExchange;

namespace Drasil.VenueSharp
{
    internal class BinanceUSAliasedSource
    {
        public string Symbol { get; set; }
        public char Channel { get; set; }
    }

    public class DrasilExchangeBinanceUS(DrasilAccount configuration)
        : DrasilExchange(configuration)
    {
        private static readonly ILogger _logger = Log.ForContext<DrasilExchangeBinanceUS>();
        private readonly Dictionary<string, BinanceUSAliasedSource> AliasedSource =
            new Dictionary<string, BinanceUSAliasedSource>();
        private readonly Dictionary<string, DepthOfBookMsg> _depthOfBookMessages =
            new Dictionary<string, DepthOfBookMsg>();
        private readonly Dictionary<string, TradeMsg> _tradeMessages =
            new Dictionary<string, TradeMsg>();
        private readonly Dictionary<
            string,
            Dictionary<TimeframeType, CandlestickMsg>
        > _candlestickMessages =
            new Dictionary<string, Dictionary<TimeframeType, CandlestickMsg>>();
        private Dictionary<string, BlockingCollection<BinanceOrderBookUpdate>> _updates =
            new Dictionary<string, BlockingCollection<BinanceOrderBookUpdate>>();
        private BinanceClient _binanceClient;

        private readonly SemaphoreSlim _bookLock = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _tradeLock = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _candleLock = new SemaphoreSlim(1, 1);

        protected override async Task InitializeClient()
        {
            if (_client == null)
                throw new InvalidOperationException("Client not initialized");
            _binanceClient =
                _client as BinanceClient
                ?? throw new InvalidCastException("Client is not expected type for exchange");
            _logger.Information(
                "Initializing crypto exchange client for {Exchange}",
                Configuration.Exchange
            );
            SubscribeOrderBookEvent += DrasilExchangeBinanceUS_SubscribeOrderBookEvent;
            SubscribeTradesEvent += DrasilExchangeBinanceUS_SubscribeTradesEvent;
            SubscribeCandlesticksEvent += DrasilExchangeBinanceUS_SubscribeCandlesticksEvent;
            await _client.Initialize();
            _exchangeId = CEMapperUtilities.ExchangeMap[CEExchangeType.BinanceUS];
            _ = PollLatency(Globals.AppCts);
        }

        private async void DrasilExchangeBinanceUS_SubscribeCandlesticksEvent(
            string subscriptionKey,
            string symbol,
            int periodSeconds
        )
        {
            await _candleLock.WaitAsync();
            try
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
                var data = await _binanceClient.GetCandlestickDataAsync(
                    exchangeSymbol,
                    periodSeconds
                );
                foreach (var item in data)
                {
                    BinanceKlineData kline = new BinanceKlineData()
                    {
                        StartTime = item.StartTime.ToUnixTimeMilliseconds(),
                        EndTime = item.EndTime.ToUnixTimeMilliseconds(),
                        OpenPrice = item.Open,
                        ClosePrice = item.Close,
                        HighPrice = item.High,
                        LowPrice = item.Low,
                        BaseAssetVolume = item.BaseVolume,
                        QuoteAssetVolume = item.QuoteVolume,
                    };
                    BinanceKlineMessage message = new BinanceKlineMessage()
                    {
                        Symbol = symbol,
                        Kline = kline,
                    };
                    ProcessCandlestickMessage(message);
                }
                await _publicWebSocket.SubscribeCandlesticksAsync(exchangeSymbol, periodSeconds);
                _candlestickSubscriptions[subscriptionKey] = SubscriptionState.Subscribed;
                Log.Information(
                    "Successfully subscribed to candlesticks: {ExchangeSymbol} ({Key}) on {Exchange}",
                    exchangeSymbol,
                    subscriptionKey,
                    Configuration.Exchange
                );
            }
            catch (Exception ex)
            {
                Log.Error(
                    ex,
                    "Failed to subscribe to candlesticks: {Symbol} on {Exchange}: {Message}",
                    symbol,
                    Configuration.Exchange,
                    ex.Message
                );
                _candlestickSubscriptions[subscriptionKey] = SubscriptionState.None;
            }
            finally
            {
                _candleLock.Release();
            }
        }

        private async void DrasilExchangeBinanceUS_SubscribeTradesEvent(string symbol)
        {
            await _tradeLock.WaitAsync();
            try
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

                var trades = await _binanceClient.GetTimeAndSales(exchangeSymbol);
                if (trades != null)
                {
                    foreach (var t in trades)
                    {
                        BinanceTradeMessage message = new BinanceTradeMessage()
                        {
                            Symbol = symbol,
                            Price = t.Price,
                            Quantity = t.Size,
                            IsBuyerMaker = t.Side == CETradeSide.Buy,
                        };
                        ProcessTradeMessage(message);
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
            catch (Exception ex)
            {
                Log.Error(
                    ex,
                    "Error subscribing to trades: {Symbol} on {Exchange}: {Message}",
                    symbol,
                    Configuration.Exchange,
                    ex.Message
                );
                _tradesSubscriptions[symbol] = SubscriptionState.None;
            }
            finally
            {
                _tradeLock.Release();
            }
        }

        private async void DrasilExchangeBinanceUS_SubscribeOrderBookEvent(string symbol)
        {
            await _bookLock.WaitAsync();
            try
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

                var book = await _binanceClient.GetOrderBook(exchangeSymbol, 0m, 10);
                DepthOfBookMsg depthOfBookMsg = new DepthOfBookMsg()
                {
                    Exchange = _exchangeId,
                    InstrumentId = Globals.GetInstrumentId(symbol),
                    SeqId = 0,
                    BidCount = (byte)Math.Min(book.Bids.Count, 10),
                    AskCount = (byte)Math.Min(book.Asks.Count, 10),
                    AskPrice = new ulong[10],
                    AskQuantity = new ulong[10],
                    BidPrice = new ulong[10],
                    BidQuantity = new ulong[10],
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };

                int index = 0;
                foreach (var ask in book.Asks)
                {
                    ulong price = Globals.ScaleValue(ask.Price);
                    ulong quantity = Globals.ScaleValue(ask.Size);
                    depthOfBookMsg.AskPrice[index] = price;
                    depthOfBookMsg.AskQuantity[index] = quantity;
                    index++;
                }

                index = 0;
                foreach (var bid in book.Bids)
                {
                    ulong price = Globals.ScaleValue(bid.Price);
                    ulong quantity = Globals.ScaleValue(bid.Size);
                    depthOfBookMsg.BidPrice[index] = price;
                    depthOfBookMsg.BidQuantity[index] = quantity;
                    index++;
                }

                if (_updates.TryGetValue(symbol, out var existingUpdates))
                {
                    while (existingUpdates.Count > 0)
                    {
                        var update = existingUpdates.Take();
                        ProcessDepthMessage(ref depthOfBookMsg, update);
                    }
                }

                _depthOfBookMessages[symbol] = depthOfBookMsg;
            }
            catch (Exception ex)
            {
                Log.Error(
                    ex,
                    "Error subscribing to order book: {Symbol} on {Exchange}: {Message}",
                    symbol,
                    Configuration.Exchange,
                    ex.Message
                );
            }
            finally
            {
                _bookLock.Release();
            }
        }

        protected override async Task<bool> InitializePublicClient()
        {
            try
            {
                if (_client == null)
                    throw new InvalidOperationException("Client not initialized");
                _publicWebSocket = new BinancePublicWebSocket(_client.Configuration)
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
            return new BinanceClient(cEExchange);
        }

        protected override void ProcessMarketDataMesage(ICEWebSocket socket, string message)
        {
            long startTime = Stopwatch.GetTimestamp();
            string? details = socket.Name;
            if (details == null)
            {
                _logger.Error("Binance message received with null alias.");
                return;
            }
            if (!AliasedSource.TryGetValue(details, out var aliasedSource))
            {
                aliasedSource = new BinanceUSAliasedSource
                {
                    Symbol = details.Substring(0, details.Length - 1),
                    Channel = details[^1],
                };
                AliasedSource[details] = aliasedSource;
            }

            switch (aliasedSource.Channel)
            {
                case BinancePublicWebSocket.TradesChannelChar:
                    BinanceTradeMessage? tradeMessage =
                        JsonSerializer.Deserialize<BinanceTradeMessage>(message);
                    if (tradeMessage != null)
                    {
                        ProcessTradeMessage(tradeMessage);
                    }
                    break;
                case BinancePublicWebSocket.OrderBookChannelChar:
                    BinanceOrderBookUpdate? depthMessage =
                        JsonSerializer.Deserialize<BinanceOrderBookUpdate>(message);
                    if (depthMessage != null)
                    {
                        ProcessDepthMessage(aliasedSource.Symbol, depthMessage);
                    }
                    break;
                case BinancePublicWebSocket.CandlesticksChannelChar:
                    BinanceKlineMessage? candlestickMessage =
                        JsonSerializer.Deserialize<BinanceKlineMessage>(message);
                    if (candlestickMessage != null)
                    {
                        ProcessCandlestickMessage(candlestickMessage);
                    }
                    break;
            }
            UpdatePublicDataReceivedTime();
            long elapsedTicks = Stopwatch.GetTimestamp() - startTime;
            Interlocked.Add(ref _averageLatencyTicks, elapsedTicks);
            Interlocked.Increment(ref _latencyMeasurements);
        }

        private void ProcessDepthMessage(string symbol, BinanceOrderBookUpdate update)
        {
            string globalSymbol = SymbolMapperUtilities.GetCachedGlobalSymbol(symbol);
            if (_depthOfBookMessages.TryGetValue(globalSymbol, out DepthOfBookMsg msg))
            {
                ProcessDepthMessage(ref msg, update);
                _depthOfBookMessages[globalSymbol] = msg;
                OrderBookUpdate(msg.InstrumentId, msg.ToBytes());
            }
            else
            {
                if (_updates.TryGetValue(globalSymbol, out var existingUpdates))
                {
                    existingUpdates.Add(update);
                }
                else
                {
                    BlockingCollection<BinanceOrderBookUpdate> updates =
                        new BlockingCollection<BinanceOrderBookUpdate>();
                    updates.Add(update);
                    _updates.Add(globalSymbol, updates);
                }
            }
        }

        private static void ProcessDepthMessage(
            ref DepthOfBookMsg msg,
            BinanceOrderBookUpdate update
        )
        {
            msg.SeqId = unchecked(msg.SeqId + 1UL);
            msg.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (update.Asks != null)
            {
                foreach (BinanceOrderBookLevel ask in update.Asks)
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
                foreach (BinanceOrderBookLevel bid in update.Bids)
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

        private void ProcessTradeMessage(BinanceTradeMessage message)
        {
            string globalSymbol = SymbolMapperUtilities.GetCachedGlobalSymbol(message.Symbol);
            if (_tradeMessages.TryGetValue(globalSymbol, out TradeMsg msg))
            {
                msg.Price = Globals.ScaleValue(message.Price);
                msg.Quantity = Globals.ScaleValue(message.Quantity);
                msg.Side = message.IsBuyerMaker ? OrderSideType.BuyOpen : OrderSideType.SellClose;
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
                    Price = Globals.ScaleValue(message.Price),
                    Quantity = Globals.ScaleValue(message.Quantity),
                    SeqId = 0,
                    Side = message.IsBuyerMaker ? OrderSideType.BuyOpen : OrderSideType.SellClose,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };
                _tradeMessages.Add(globalSymbol, msg);
                TradeUpdate(msg.InstrumentId, msg.ToBytes());
            }
        }

        private void ProcessCandlestickMessage(BinanceKlineMessage message)
        {
            string globalSymbol = SymbolMapperUtilities.GetCachedGlobalSymbol(message.Symbol);
            long timeframeMs = message.Kline.EndTime - message.Kline.StartTime;
            TimeframeType timeframe = TimeframeUtilities.GetTimframeFromMs(timeframeMs);
            if (_candlestickMessages.TryGetValue(globalSymbol, out var timeframeDict))
            {
                if (timeframeDict.TryGetValue(timeframe, out var existingMsg))
                {
                    existingMsg.OpenPrice = Globals.ScaleValue(message.Kline.OpenPrice);
                    existingMsg.ClosePrice = Globals.ScaleValue(message.Kline.ClosePrice);
                    existingMsg.HighPrice = Globals.ScaleValue(message.Kline.HighPrice);
                    existingMsg.LowPrice = Globals.ScaleValue(message.Kline.LowPrice);
                    existingMsg.StartTime = message.Kline.StartTime;
                    existingMsg.EndTime = message.Kline.EndTime;
                    existingMsg.BaseVolume = Globals.ScaleValue(message.Kline.BaseAssetVolume);
                    existingMsg.QuoteVolume = Globals.ScaleValue(message.Kline.QuoteAssetVolume);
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
                    BaseVolume = Globals.ScaleValue(message.Kline.BaseAssetVolume),
                    QuoteVolume = Globals.ScaleValue(message.Kline.QuoteAssetVolume),
                    StartTime = message.Kline.StartTime,
                    EndTime = message.Kline.EndTime,
                    Timeframe = timeframe,
                    OpenPrice = Globals.ScaleValue(message.Kline.OpenPrice),
                    ClosePrice = Globals.ScaleValue(message.Kline.ClosePrice),
                    HighPrice = Globals.ScaleValue(message.Kline.HighPrice),
                    LowPrice = Globals.ScaleValue(message.Kline.LowPrice),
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
