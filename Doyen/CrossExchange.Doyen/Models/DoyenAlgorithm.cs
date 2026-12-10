/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using CrossExchange.Doyen.Scripting;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Doyen.gRPC.Algorithms;
using Doyen.gRPC.Common;
using Google.Protobuf.WellKnownTypes;
using Serilog;

namespace CrossExchange.Doyen.Models
{
    public enum AlgoState
    {
        None,
        Initialized,
        Running,
        Paused,
        Stopped,
    }

    public class DoyenAlgorithm : INotifyPropertyChanged
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenAlgorithm>();

        public delegate void InitializeHandler(
            DoyenAlgorithm algorithm,
            InitializeAlgorithmResponse stopAlgorithmResponse
        );
        public event InitializeHandler? InitializeEvent;

        public delegate void StartHandler(DoyenAlgorithm algorithm, StartAlgorithmResponse stopAlgorithmResponse);
        public event StartHandler? StartEvent;

        public delegate void DataSubscribedHandler(
            DoyenAlgorithm algorithm,
            SymbolDataRequest request,
            SymbolDataResponse response
        );
        public event DataSubscribedHandler? DataSubscribedEvent;

        public delegate void PauseHandler(DoyenAlgorithm algorithm, PauseAlgorithmResponse stopAlgorithmResponse);
        public event PauseHandler? PauseEvent;

        public delegate void ResumeHandler(DoyenAlgorithm algorithm, ResumeAlgorithmResponse stopAlgorithmResponse);
        public event ResumeHandler? ResumeEvent;

        public delegate void StopHandler(DoyenAlgorithm algorithm, StopAlgorithmResponse stopAlgorithmResponse);
        public event StopHandler? StopEvent;

        public delegate void SendOrderHandler(
            DoyenAlgorithm algorithm,
            DoyenOrder order,
            SendOrderRequest request,
            SendOrderResponse response
        );
        public event SendOrderHandler? SendOrderEvent;

        public delegate void CancelOrderHandler(
            DoyenAlgorithm algorithm,
            DoyenOrder order,
            CancelOrderRequest request,
            CancelOrderResponse response
        );
        public event CancelOrderHandler? CancelOrderEvent;

        public delegate void UpdateOrderHandler(
            DoyenAlgorithm algorithm,
            DoyenOrder order,
            OrderStatusUpdateMessage message,
            OrderStatusUpdateAck ack
        );
        public event UpdateOrderHandler? UpdateOrderEvent;

        private string? _algoId;

        private AlgoState _state = AlgoState.None;

        private ulong DepthOfBookMessageId = 0;
        private ulong TradeMessageId = 0;
        private ulong CandlestickMessageId = 0;

        private SemaphoreSlim _dobLock = new SemaphoreSlim(1, 1);
        private SemaphoreSlim _candleLock = new SemaphoreSlim(1, 1);
        private SemaphoreSlim _tradeLock = new SemaphoreSlim(1, 1);

        public event PropertyChangedEventHandler? PropertyChanged;

        internal bool ListenCandles { get; private set; }
        internal bool ListenTrades { get; private set; }
        internal bool ListenDepthOfBook { get; private set; }
        internal bool IsDataReceiveState => _state == AlgoState.Running || _state == AlgoState.Paused;
        internal bool SendDepthOfBookData => IsDataReceiveState && ListenDepthOfBook;
        internal bool SendTrades => IsDataReceiveState && ListenTrades;
        internal bool SendCandles => IsDataReceiveState && ListenCandles;

        public string? Name { get; set; }
        private string? _settings;
        public string? Settings
        {
            get => _settings;
            set
            {
                if (_settings != value)
                {
                    _settings = value;
                    OnPropertyChanged(nameof(Settings));
                }
            }
        }

        private string? _subscriptions;
        public string? Subscriptions
        {
            get => _subscriptions;
            set
            {
                if (_subscriptions != value)
                {
                    _subscriptions = value;
                    OnPropertyChanged(nameof(Subscriptions));
                }
            }
        }

        public string? Id
        {
            get => _algoId;
            set
            {
                if (_algoId != value)
                {
                    _algoId = value;
                    OnPropertyChanged(nameof(Id));
                }
            }
        }

        public AlgoState? State
        {
            get => _state;
            set
            {
                if (_state != value)
                {
                    _state = value ?? AlgoState.None;
                    OnPropertyChanged(nameof(State));
                }
            }
        }

        private Dictionary<string, DoyenOrder> _orders = new Dictionary<string, DoyenOrder>();
        public Dictionary<string, DoyenOrder> Orders
        {
            get => _orders;
            set
            {
                if (_orders != value)
                {
                    _orders = value;
                    OnPropertyChanged(nameof(Orders));
                }
            }
        }

        private Dictionary<string, DoyenPosition> _positions = new Dictionary<string, DoyenPosition>();
        public Dictionary<string, DoyenPosition> Positions
        {
            get => _positions;
            set
            {
                if (_positions != value)
                {
                    _positions = value;
                    OnPropertyChanged(nameof(Positions));
                }
            }
        }

        private Dictionary<string, DoyenTrade> _trades = new Dictionary<string, DoyenTrade>();
        public Dictionary<string, DoyenTrade> Trades
        {
            get => _trades;
            set
            {
                if (_trades != value)
                {
                    _trades = value;
                    OnPropertyChanged(nameof(Trades));
                }
            }
        }

        public Dictionary<CEExchangeType, List<AlgoDepthOfBookMessage>> DepthOfBookMessages { get; private set; }
        public Dictionary<CEExchangeType, TradeMessage> TradeMessages { get; private set; }
        public Dictionary<CEExchangeType, List<AlgoCandlestickMessage>> CandlestickMessages { get; private set; }

        public DoyenAlgorithm()
        {
            Name = "N/A";
            Id = "N/A";
            DepthOfBookMessages = new Dictionary<CEExchangeType, List<AlgoDepthOfBookMessage>>();
            TradeMessages = new Dictionary<CEExchangeType, TradeMessage>();
            CandlestickMessages = new Dictionary<CEExchangeType, List<AlgoCandlestickMessage>>();
            _logger.Debug("Created DoyenAlgorithm with default values");
        }

        public DoyenAlgorithm(string name, InitializeAlgorithmResponse initialization)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                _logger.Error("Cannot create algorithm: Algorithm name cannot be null or empty");
                throw new ArgumentException("Algorithm name cannot be null or empty.", nameof(name));
            }
            Name = name;
            DepthOfBookMessages = new Dictionary<CEExchangeType, List<AlgoDepthOfBookMessage>>();
            TradeMessages = new Dictionary<CEExchangeType, TradeMessage>();
            CandlestickMessages = new Dictionary<CEExchangeType, List<AlgoCandlestickMessage>>();

            _logger.Information("Creating algorithm {AlgorithmName} with initialization response", name);
            Initialize(initialization);
        }

        public void Create(string name, InitializeAlgorithmResponse initialization)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                _logger.Error("Cannot create algorithm: Algorithm name cannot be null or empty");
                throw new ArgumentException("Algorithm name cannot be null or empty.", nameof(name));
            }
            Name = name;
            DepthOfBookMessages = new Dictionary<CEExchangeType, List<AlgoDepthOfBookMessage>>();
            TradeMessages = new Dictionary<CEExchangeType, TradeMessage>();
            CandlestickMessages = new Dictionary<CEExchangeType, List<AlgoCandlestickMessage>>();

            _logger.Information("Creating algorithm {AlgorithmName} with initialization response", name);
            Initialize(initialization);
        }

        public AlgoStateChangeResult Initialize(InitializeAlgorithmResponse initialization)
        {
            if (_state != AlgoState.None && _state != AlgoState.Stopped)
            {
                _logger.Warning("Algorithm {AlgorithmId} initialization failed: already in state {State}", Id, _state);
                return new AlgoStateChangeResult(false, $"{Id} is already initialized!");
            }
            if (initialization == null)
            {
                _logger.Error("Algorithm {AlgorithmId} initialization failed: InitializeAlgorithmResponse is null", Id);
                throw new ArgumentNullException(nameof(initialization), "InitializeAlgorithmRequest cannot be null.");
            }
            if (initialization.Success == false)
            {
                _logger.Error("Algorithm {AlgorithmId} initialization failed: {Reason}", Id, initialization.Reason);
                return new AlgoStateChangeResult(false, $"Initialization failed: {initialization.Reason}");
            }
            if (string.IsNullOrWhiteSpace(initialization.AlgoId))
            {
                _logger.Error("Algorithm initialization failed: Algorithm ID is null or empty");
                throw new ArgumentException("Algorithm ID cannot be null or empty.", nameof(initialization.AlgoId));
            }

            Id = initialization.AlgoId;
            ListenCandles = initialization.ListenCandlesticks;
            ListenTrades = initialization.ListenTrades;
            ListenDepthOfBook = initialization.ListenDepthOfBook;
            Settings = initialization.OptionsJsonDataRequest;
            _state = AlgoState.Initialized;

            _logger.Information(
                "Algorithm {AlgorithmId} ({AlgorithmName}) initialized successfully with listeners: Candles={ListenCandles}, Trades={ListenTrades}, DOB={ListenDepthOfBook}",
                Id,
                Name,
                ListenCandles,
                ListenTrades,
                ListenDepthOfBook
            );

            InitializeEvent?.Invoke(this, initialization);
            return new AlgoStateChangeResult(true);
        }

        public AlgoStateChangeResult Start(StartAlgorithmResponse startAlgorithmResponse)
        {
            if (State != AlgoState.Initialized)
            {
                _logger.Warning("Algorithm {AlgorithmId} start failed: called from invalid state {State}", Id, _state);
                return new AlgoStateChangeResult(false, $"{Id} start was called from invalid state {_state}");
            }
            State = AlgoState.Running;
            _logger.Information("Algorithm {AlgorithmId} ({AlgorithmName}) started successfully", Id, Name);
            StartEvent?.Invoke(this, startAlgorithmResponse);
            return new AlgoStateChangeResult(true);
        }

        public AlgoStateChangeResult Pause(PauseAlgorithmResponse pauseAlgorithmResponse)
        {
            if (State != AlgoState.Running)
            {
                _logger.Warning("Algorithm {AlgorithmId} pause failed: called from invalid state {State}", Id, _state);
                return new AlgoStateChangeResult(false, $"{Id} start was called from invalid state {_state}");
            }
            State = AlgoState.Paused;
            _logger.Information("Algorithm {AlgorithmId} ({AlgorithmName}) paused successfully", Id, Name);
            PauseEvent?.Invoke(this, pauseAlgorithmResponse);
            return new AlgoStateChangeResult(true);
        }

        public AlgoStateChangeResult Resume(ResumeAlgorithmResponse resumeAlgorithmResponse)
        {
            if (State != AlgoState.Paused)
            {
                _logger.Warning("Algorithm {AlgorithmId} resume failed: called from invalid state {State}", Id, _state);
                return new AlgoStateChangeResult(false, $"{Id} start was called from invalid state {_state}");
            }
            State = AlgoState.Running;
            _logger.Information("Algorithm {AlgorithmId} ({AlgorithmName}) resumed successfully", Id, Name);
            ResumeEvent?.Invoke(this, resumeAlgorithmResponse);
            return new AlgoStateChangeResult(true);
        }

        public AlgoStateChangeResult Stop(StopAlgorithmResponse stopAlgorithmResponse)
        {
            if (State != AlgoState.Running && _state != AlgoState.Paused)
            {
                _logger.Warning("Algorithm {AlgorithmId} stop failed: called from invalid state {State}", Id, _state);
                return new AlgoStateChangeResult(false, $"{Id} start was called from invalid state {_state}");
            }
            State = AlgoState.Stopped;
            _logger.Information("Algorithm {AlgorithmId} ({AlgorithmName}) stopped successfully", Id, Name);
            StopEvent?.Invoke(this, stopAlgorithmResponse);
            return new AlgoStateChangeResult(true);
        }

        public List<AlgoDepthOfBookMessage>? GetUpdatedDepthOfBookMessages(CEBook book)
        {
            _dobLock.Wait();
            try
            {
                if (DepthOfBookMessages.TryGetValue(book.Exchange, out var messages))
                {
                    ulong id = Interlocked.Increment(ref DepthOfBookMessageId);
                    foreach (var message in messages)
                    {
                        message.GetUpdatedDepthOfBookMessage(id, book);
                    }
                    return messages;
                }
                return null;
            }
            finally
            {
                _dobLock.Release();
            }
        }

        public List<AlgoCandlestickMessage>? GetUpdatedCandlestickMessages(CECandlestick candle)
        {
            _candleLock.Wait();
            try
            {
                if (CandlestickMessages.TryGetValue(candle.Exchange, out var messages))
                {
                    ulong id = Interlocked.Increment(ref CandlestickMessageId);
                    foreach (var message in messages)
                    {
                        message.GetUpdatedCandlestickMessage(id, candle);
                    }
                    return messages;
                }
                return null;
            }
            finally
            {
                _candleLock.Release();
            }
        }

        public TradeMessage? GetUpdatedTradeMessage(CETrade trade)
        {
            _tradeLock.Wait();
            try
            {
                if (TradeMessages.TryGetValue(trade.Exchange, out var tradeMessage))
                {
                    ulong id = Interlocked.Increment(ref TradeMessageId);
                    tradeMessage.Price = (double)trade.Price;
                    tradeMessage.Quantity = (double)trade.Size;
                    tradeMessage.Side = trade.Side == CETradeSide.Buy ? TradeSide.Bid : TradeSide.Offer;
                    tradeMessage.Timestamp = Timestamp.FromDateTime(trade.Timestamp.UtcDateTime);
                    return tradeMessage;
                }
                return null;
            }
            finally
            {
                _tradeLock.Release();
            }
        }

        public void DataSubscriptionCompleted(SymbolDataRequest request, SymbolDataResponse response)
        {
            _logger.Debug(
                "Algorithm {AlgorithmId} data subscription completed for {Symbol} on {Exchange}",
                Id,
                request.Symbol,
                request.Exchange
            );
            DataSubscribedEvent?.Invoke(this, request, response);
        }

        public void SetupDataSubscription(SymbolDataRequest request)
        {
            _logger.Debug(
                "Algorithm {AlgorithmId} setting up data subscription for {Symbol} on {Exchange}",
                Id,
                request.Symbol,
                request.Exchange
            );

            CEExchangeType exchange = Converters.GrpcExchanges[request.Exchange];
            if (DepthOfBookMessages.TryGetValue(exchange, out var dobMessages))
            {
                dobMessages.Add(new AlgoDepthOfBookMessage(request.Symbol, exchange, request.DepthOfBookLevels));
            }
            else
            {
                dobMessages = new List<AlgoDepthOfBookMessage>()
                {
                    new AlgoDepthOfBookMessage(request.Symbol, exchange, request.DepthOfBookLevels),
                };
                DepthOfBookMessages.Add(exchange, dobMessages);
            }

            if (CandlestickMessages.TryGetValue(exchange, out var candleMessages))
            {
                candleMessages.Add(new AlgoCandlestickMessage(request.Symbol, exchange, request.CandlesTimeframe));
            }
            else
            {
                candleMessages = new List<AlgoCandlestickMessage>()
                {
                    new AlgoCandlestickMessage(request.Symbol, exchange, request.CandlesTimeframe),
                };
                CandlestickMessages.Add(exchange, candleMessages);
            }

            if (!TradeMessages.TryGetValue(exchange, out var message))
            {
                message = new TradeMessage()
                {
                    Exchange = request.Exchange,
                    Symbol = request.Symbol,
                    Id = 0,
                };
                TradeMessages.Add(exchange, message);
            }
        }

        internal void OnSendOrder(DoyenOrder order, SendOrderRequest request, SendOrderResponse response)
        {
            _logger.Debug(
                "Algorithm {AlgorithmId} sent order: {OrderId} for {Symbol}",
                Id,
                response.OrderId,
                request.Symbol
            );
            SendOrderEvent?.Invoke(this, order, request, response);
        }

        internal void OnCancelOrder(DoyenOrder order, CancelOrderRequest request, CancelOrderResponse response)
        {
            _logger.Debug("Algorithm {AlgorithmId} cancelled order: {OrderId}", Id, request.OrderId);
            CancelOrderEvent?.Invoke(this, order, request, response);
        }

        internal void OnUpdateOrder(DoyenOrder order, OrderStatusUpdateMessage message, OrderStatusUpdateAck ack)
        {
            UpdateOrderEvent?.Invoke(this, order, message, ack);
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public override bool Equals(object? obj)
        {
            if (ReferenceEquals(this, obj))
                return true;
            if (obj is not DoyenAlgorithm other)
                return false;
            return string.Equals(_algoId, other._algoId, StringComparison.Ordinal);
        }

        public override int GetHashCode()
        {
            return _algoId != null ? StringComparer.Ordinal.GetHashCode(_algoId) : 0;
        }
    }

    public class AlgoStateChangeResult
    {
        public bool Success { get; }
        public string? Reason { get; }

        public AlgoStateChangeResult(bool success, string? reason = null)
        {
            Success = success;
            Reason = reason;
        }
    }

    public class AlgoDepthOfBookMessage
    {
        private static readonly ILogger _logger = Log.ForContext<AlgoDepthOfBookMessage>();

        public int Levels { get; }
        public DepthOfBookMessage Message { get; private set; }

        public AlgoDepthOfBookMessage(string symbol, CEExchangeType exchange, int levels)
        {
            Levels = levels;
            Message = new DepthOfBookMessage() { Symbol = symbol, Exchange = Converters.CeExchanges[exchange] };
            for (int i = 0; i < levels; i++)
            {
                Message.OfferLevels.Add(new BookLevel() { Exists = false });
                Message.BidLevels.Add(new BookLevel() { Exists = false });
            }

            _logger.Debug(
                "Created depth of book message for {Symbol} on {Exchange} with {Levels} levels",
                symbol,
                exchange,
                levels
            );
        }

        public DepthOfBookMessage GetUpdatedDepthOfBookMessage(ulong id, CEBook book)
        {
            for (int i = 0; i < Levels; i++)
            {
                if (book.Asks.Count > i)
                {
                    Message.OfferLevels[i].Price = (double)book.Asks[i].Price;
                    Message.OfferLevels[i].Quantity = (double)book.Asks[i].Size;
                }
                else
                {
                    Message.OfferLevels[i].Exists = false;
                }
                if (book.Bids.Count > i)
                {
                    Message.BidLevels[i].Price = (double)book.Bids[i].Price;
                    Message.BidLevels[i].Quantity = (double)book.Bids[i].Size;
                }
                else
                {
                    Message.BidLevels[i].Exists = false;
                }
            }
            Message.Id = id;
            return Message;
        }
    }

    public class AlgoCandlestickMessage
    {
        private static readonly ILogger _logger = Log.ForContext<AlgoCandlestickMessage>();

        public CandlestickMessage Message { get; private set; }

        public AlgoCandlestickMessage(string symbol, CEExchangeType exchange, Timeframe timeframe)
        {
            Message = new CandlestickMessage() { Symbol = symbol, Exchange = Converters.CeExchanges[exchange] };
            Message.Candlestick = new DoyenCandlestick() { Timeframe = timeframe };

            _logger.Debug(
                "Created candlestick message for {Symbol} on {Exchange} with {Timeframe} timeframe",
                symbol,
                exchange,
                timeframe
            );
        }

        public CandlestickMessage GetUpdatedCandlestickMessage(ulong id, CECandlestick candle)
        {
            Message.Candlestick.Open = (double)candle.Open;
            Message.Candlestick.Close = (double)candle.Close;
            Message.Candlestick.High = (double)candle.High;
            Message.Candlestick.Low = (double)candle.Low;
            Message.Candlestick.VolumeBase = (double)candle.BaseVolume;
            Message.Candlestick.VolumeQuote = (double)candle.QuoteVolume;
            Message.Candlestick.Timestamp = Timestamp.FromDateTime(candle.ReceivedTimestamp.UtcDateTime);
            Message.Candlestick.TimeStart = Timestamp.FromDateTime(candle.StartTime.UtcDateTime);
            Message.Candlestick.TimeEnd = Timestamp.FromDateTime(candle.EndTime.UtcDateTime);
            Message.Id = id;
            return Message;
        }
    }
}
