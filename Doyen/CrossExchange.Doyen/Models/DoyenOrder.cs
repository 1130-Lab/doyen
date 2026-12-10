/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Models.Enums;
using ExchangeSharp;
using Serilog;

namespace CrossExchange.Doyen.Models
{
    public class DoyenOrder : INotifyPropertyChanged
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenOrder>();
        
        public event PropertyChangedEventHandler? PropertyChanged;

        private string? _key = null;

        private CEOrderStatus _status;
        private decimal _price;
        private decimal _size;
        private decimal _filled;
        private DateTime _lastUpdateTime;
        private SymbolSettings? _displaySettings;

        [Browsable(false)]
        public CEExchangeType ExchangeType { get; set; }
        public string Exchange => ExchangeType.ToString();
        public DateTime OrderTime { get; set; }
        public DateTime LastUpdateTime
        {
            get => _lastUpdateTime;
            set
            {
                if (_lastUpdateTime != value)
                {
                    _lastUpdateTime = value;
                    OnPropertyChanged(nameof(LastUpdateTime));
                }
            }
        }
        public DateTime LastTradeTime { get; set; }
        public DateTime CompletedTime { get; set; }
        public CEOrderStatus Status
        {
            get => _status;
            set
            {
                if (_status != value)
                {
                    _status = value;
                    OnPropertyChanged(nameof(Status));
                }
            }
        }
        public string? Symbol { get; set; }
        public string? OrderId { get; set; }
        public string? OrderType { get; set; }
        public string? Side { get; set; }
        public decimal Price
        {
            get => _price;
            set
            {
                if (Symbol == null)
                {
                    _logger.Error("Cannot set Price: Symbol is null for order {OrderId}", OrderId);
                    throw new Exception($"{nameof(Symbol)} is null.");
                }
                if (_displaySettings == null)
                {
                    if (ConfigurationController.Instance.SymbolConfiguration == null)
                    {
                        _logger.Error("Cannot set Price: SymbolConfiguration is not initialized for symbol {Symbol}", Symbol);
                        throw new Exception("SymbolConfiguration is not initialized.");
                    }
                    _displaySettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(Symbol);
                }
                if (_price != value)
                {
                    _price = Math.Round(value, _displaySettings.QuotePrecision).Normalize();
                    OnPropertyChanged(nameof(Price));
                }
            }
        }
        public decimal Size
        {
            get => _size;
            set
            {
                if (Symbol == null)
                {
                    _logger.Error("Cannot set Size: Symbol is null for order {OrderId}", OrderId);
                    throw new Exception($"{nameof(Symbol)} is null.");
                }
                if (_displaySettings == null)
                {
                    if (ConfigurationController.Instance.SymbolConfiguration == null)
                    {
                        _logger.Error("Cannot set Size: SymbolConfiguration is not initialized for symbol {Symbol}", Symbol);
                        throw new Exception("SymbolConfiguration is not initialized.");
                    }
                    _displaySettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(Symbol);
                }
                if (_size != value)
                {
                    _size = Math.Round(value, _displaySettings.BasePrecision).Normalize();
                    OnPropertyChanged(nameof(Size));
                }
            }
        }
        public decimal Filled
        {
            get => _filled;
            set
            {
                if (Symbol == null)
                {
                    _logger.Error("Cannot set Filled: Symbol is null for order {OrderId}", OrderId);
                    throw new Exception($"{nameof(Symbol)} is null.");
                }
                if (_displaySettings == null)
                {
                    if (ConfigurationController.Instance.SymbolConfiguration == null)
                    {
                        _logger.Error("Cannot set Filled: SymbolConfiguration is not initialized for symbol {Symbol}", Symbol);
                        throw new Exception("SymbolConfiguration is not initialized.");
                    }
                    _displaySettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(Symbol);
                }
                if (_filled != value)
                {
                    _filled = Math.Round(value, _displaySettings.BasePrecision).Normalize();
                    OnPropertyChanged(nameof(Filled));
                }
            }
        }
        public decimal Value { get; set; }

        [JsonIgnore, Browsable(false), Editable(false)]
        internal bool TerminalStatus { get; set; }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        internal string GetKey()
        {
            if(_key == null) _key = $"{ExchangeType}-{OrderId}";

            return _key;
        }
        internal void Copy(DoyenOrder other)
        {
            if (other == null)
            {
                _logger.Error("Cannot copy order: other order is null");
                throw new ArgumentNullException(nameof(other));
            }

            _logger.Debug("Copying order data from {SourceOrderId} to {TargetOrderId}", other.OrderId, OrderId);

            ExchangeType = other.ExchangeType;
            OrderTime = other.OrderTime;
            LastUpdateTime = other.LastUpdateTime;
            LastTradeTime = other.LastTradeTime;
            CompletedTime = other.CompletedTime;
            Status = other.Status;
            Symbol = other.Symbol;
            OrderId = other.OrderId;
            OrderType = other.OrderType;
            Side = other.Side;
            Price = other.Price;
            Size = other.Size;
            Filled = other.Filled;
            Value = other.Value;
            TerminalStatus = other.TerminalStatus;

            // _key and _displaySettings are internal/cached, so reset them
            _key = null;
            _displaySettings = null;
        }
    }
}
