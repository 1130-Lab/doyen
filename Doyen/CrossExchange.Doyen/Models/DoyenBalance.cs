/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Models;
using ExchangeSharp;
using Newtonsoft.Json;
using Serilog;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CrossExchange.Doyen.Models
{
    public class DoyenBalance : INotifyPropertyChanged
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenBalance>();
        
        public event PropertyChangedEventHandler? PropertyChanged;

        private decimal _available;
        private decimal _locked;
        private CEQuote? _exchangeRate;
        private SymbolSettings? _displaySettings = null;
        private Dictionary<string, decimal> _orderBalanceUpdateTable { get; init; } = new Dictionary<string, decimal>();

        public string? Account { get; set; }
        public string? Exchange { get; set; }
        public string? Symbol { get; set; }

        public decimal Available
        {
            get => _available;
            set
            {
                if (Symbol == null) _available = default;
                if (Symbol == null)
                {
                    _logger.Error("Cannot set Available balance: Symbol is null for account {Account}", Account);
                    throw new Exception($"{nameof(Symbol)} is null.");
                }
                if (_displaySettings == null)
                {
                    if (ConfigurationController.Instance.SymbolConfiguration == null)
                    {
                        _logger.Error("Cannot set Available balance: SymbolConfiguration is not initialized for symbol {Symbol}", Symbol);
                        throw new Exception("SymbolConfiguration is not initialized.");
                    }
                    _displaySettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(Symbol);
                }
                if (_available != value)
                {
                    _available = Math.Round(value, _displaySettings.BasePrecision).Normalize();
                    OnPropertyChanged(nameof(Available));
                    OnPropertyChanged(nameof(Total));
                    OnPropertyChanged(nameof(Balance));
                    OnPropertyChanged(nameof(Value));
                }
            }
        }

        public decimal Locked
        {
            get => _locked;
            set
            {
                if (Symbol == null) _locked = default;
                if (_displaySettings == null)
                {
                    if (ConfigurationController.Instance.SymbolConfiguration == null)
                    {
                        _logger.Error("Cannot set Locked balance: SymbolConfiguration is not initialized for symbol {Symbol}", Symbol ?? "null");
                        throw new Exception("SymbolConfiguration is not initialized.");
                    }
                    _displaySettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(Symbol ?? throw new Exception("Symbol is null when calculating Locked quantity."));
                }
                if (_locked != value)
                {
                    _locked = Math.Round(value, _displaySettings.BasePrecision).Normalize();
                    OnPropertyChanged(nameof(Locked));
                    OnPropertyChanged(nameof(Total));
                    OnPropertyChanged(nameof(Balance));
                    OnPropertyChanged(nameof(Value));
                }
            }
        }

        public decimal Total
        {
            get
            {
                if (Symbol == null) return default;
                if (_displaySettings == null)
                {
                    if (ConfigurationController.Instance.SymbolConfiguration == null)
                    {
                        _logger.Error("Cannot calculate Total balance: SymbolConfiguration is not initialized for symbol {Symbol}", Symbol);
                        throw new Exception("SymbolConfiguration is not initialized.");
                    }
                    _displaySettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(Symbol);
                }
                return Math.Round(Available + Locked, _displaySettings!.BasePrecision).Normalize();
            }
        }

        public decimal Value => GetValuationMethod(_exchangeRate!);

        public decimal Balance => GetBalance();

        private bool? _isBaseAsset = null;
        [JsonIgnore]
        public bool IsBaseAsset 
        {
            get 
            {
                if (_isBaseAsset == null && Symbol != null) 
                {
                    _isBaseAsset = SymbolMappingHelper.IsUSDSymbol(Symbol);
                }
                return _isBaseAsset ?? false;
            }
        }

        [Editable(false)]
        internal decimal CostBasis { get; set; }

        [Editable(false)]
        internal decimal PnL => Value - CostBasis;

        private string? _exchangeRatePair = null;
        internal string? ExchangeRatePair { get { return _exchangeRatePair; } }


        [JsonIgnore, Browsable(false), Editable(false)]
        internal CEQuote? ExchangeRate
        {
            get => _exchangeRate;
            set
            {
                _exchangeRate = value;
                OnPropertyChanged(nameof(ExchangeRate));
                OnPropertyChanged(nameof(Balance));
                OnPropertyChanged(nameof(Value));
            }
        }

        private DoyenExchange? _exchange;

        internal DoyenBalance()
        {

        }

        internal DoyenBalance(DoyenExchange? exchange)
        {
            _exchange = exchange;
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        internal void UpdateWithOrder(decimal lockedQuantity)
        {
            _logger.Debug("Updating balance with order: {LockedQuantity} for symbol {Symbol}", lockedQuantity, Symbol);
            Locked += lockedQuantity;
            Available -= lockedQuantity;
        }

        internal void UpdateWithTrade(string orderId, decimal fillQuantity)
        {
            _logger.Debug("Updating balance with trade: OrderId {OrderId}, FillQuantity {FillQuantity} for symbol {Symbol}", orderId, fillQuantity, Symbol);
            
            if (_orderBalanceUpdateTable.TryGetValue(orderId, out decimal existingFill))
            {
                Available -= existingFill;
                existingFill = fillQuantity;
            }
            else
            {
                _orderBalanceUpdateTable.Add(orderId, fillQuantity);
            }
            Available += fillQuantity;
        }

        internal decimal GetBalance()
        {
            if (Symbol == null)
            {
                if (IsDefault()) return 0m;
                else
                {
                    _logger.Error("Cannot calculate balance: Symbol cannot be null for account {Account}", Account);
                    throw new System.Exception("Symbol cannot be null.");
                }
            }

            if (!IsBaseAsset && GetExchangeRate() == null)
            {
                return 0m;
            }
            
            if (SymbolMappingHelper.IsUSDSymbol(Symbol))
            {
                if(_displaySettings != null)
                {
                    return Math.Round(Total, _displaySettings.QuotePrecision);
                }
                return Total;
            }
            else if (ExchangeRate != null)
            {
                if (_displaySettings != null) 
                {
                    return Math.Round(Total * GetValuationMethod(ExchangeRate), _displaySettings.QuotePrecision);
                }
                return Total * GetValuationMethod(ExchangeRate);
            }
            else
            {
                _logger.Error("Cannot calculate balance: Exchange rate is not available for symbol {Symbol}", Symbol);
                throw new System.Exception("Exchange rate is not available for this symbol.");
            }
        }

        public CEQuote? GetExchangeRate()
        {
            if(ExchangeRate != null) return ExchangeRate;
            if (_exchange == null)
            {
                _logger.Error("Cannot get exchange rate: Exchange is not set for symbol {Symbol}", Symbol);
                throw new System.Exception("Exchange is not set.");
            }
            if(Exchange == null)
            {
                _logger.Error("Cannot get exchange rate: Exchange property is not set for symbol {Symbol}", Symbol);
                throw new System.Exception("Exchange is not set.");
            }
            if(Symbol == null)
            {
                _logger.Error("Cannot get exchange rate: Symbol is not set for account {Account}", Account);
                throw new System.Exception("Symbol is not set.");
            }
            
            string baseSymbol = Symbol;
            string quoteSymbol = ConfigurationController.Instance.AppConfiguration.BaseAsset;
            string firstPair = $"{baseSymbol}-{quoteSymbol}";
            string secondPair = $"{quoteSymbol}-{baseSymbol}";
            
            if (_exchange.SymbolQuotesTable.TryGetValue(firstPair, out CEQuote? quote))
            {
                _exchangeRatePair = firstPair;
                ExchangeRate = quote;
                _logger.Debug("Found exchange rate for {Symbol}: {Pair} = {Rate}", Symbol, firstPair, quote.Last);
            }
            else if(_exchange.SymbolQuotesTable.TryGetValue(secondPair, out quote))
            {
                _exchangeRatePair = secondPair;
                ExchangeRate = new CEQuote
                {
                    Bid = 1m / quote.Ask,
                    Ask = 1m / quote.Bid,
                    Last = 1m / quote.Last
                };
                _logger.Debug("Found inverted exchange rate for {Symbol}: {Pair} = {Rate}", Symbol, secondPair, ExchangeRate.Last);
            }
            return ExchangeRate;
        }

        private decimal GetValuationMethod(CEQuote quote)
        {
            if (IsBaseAsset) return 1m;
            return quote == null ? 0m : (quote.Bid + quote.Ask) / 2m;
        }

        private bool IsDefault()
        {
            // This method checks if all properties of DoyenBalance are default values.
            return _available == default &&
                   _locked == default &&
                   _exchangeRate == default &&
                   Account == default &&
                   Exchange == default &&
                   Symbol == default &&
                   CostBasis == default;
        }
    }
}
