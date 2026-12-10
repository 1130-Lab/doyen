/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Controllers;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using ExchangeSharp;
using Serilog;
using System;
using System.ComponentModel;
using System.Linq;

namespace CrossExchange.Doyen.Models
{
    public class DoyenBookLevel : INotifyPropertyChanged
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenBookLevel>();
        
        internal int Index { get; set; }
        internal string? Symbol { get; set; }
        internal CEExchangeType Exchange { get; set; }
        internal bool UserLevel { get; set; }

        private decimal _price;
        private decimal _size;
        private SymbolSettings? _displaySettings = null;
        internal decimal Price
        {
            get => _price;
            set
            {
                if(Symbol == null)
                {
                    _logger.Error("Cannot set Price: Symbol is null for book level on exchange {Exchange} at index {Index}", Exchange, Index);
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
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Price)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Notional)));
                }
            }
        }
        internal decimal Size
        {
            get => _size;
            set
            {
                if (Symbol == null)
                {
                    _logger.Error("Cannot set Size: Symbol is null for book level on exchange {Exchange} at index {Index}", Exchange, Index);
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
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Size)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Notional)));
                }
            }
        }
        internal decimal Notional => _displaySettings != null ? Math.Round(Price * Size, _displaySettings.QuotePrecision) : Price * Size;

        private int? _key = null;

        public event PropertyChangedEventHandler? PropertyChanged;

        [Browsable(false)]
        internal int Key
        {
            get
            {
                if (_key == null)
                {
                    _key = (int)Exchange * 1000 + Index;
                }
                return _key.Value;
            }
        }

        private string? _detailsKey;
        internal string? DetailsKey
        {
            get
            {
                if(_detailsKey == null)
                {
                    _detailsKey = GetDetailsKey(Symbol!, Exchange, Price, Size);
                }
                return _detailsKey;
            }
        }

        internal static string GetDetailsKey(string symbol, CEExchangeType exchange, decimal price, decimal size)
        {
            return $"{symbol}-{exchange}-{price}-{size}";
        }

        internal DoyenBookLevel()
        {

        }

        internal DoyenBookLevel(int index, string symbol, CEExchangeType exchangeInternal)
        {
            Index = index;
            Symbol = symbol;
            Exchange = exchangeInternal;
            _logger.Debug("Created book level for symbol {Symbol} on exchange {Exchange} at index {Index}", symbol, exchangeInternal, index);
        }

        internal void Copy(CEBookLevel book)
        {
            if(book.Exchange != Exchange)
            {
                _logger.Error("Exchange mismatch when copying book level: {BookExchange} != {LevelExchange} for symbol {Symbol}", 
                    book.Exchange, Exchange, Symbol);
                throw new ArgumentException($"Exchange mismatch: {book.Exchange} != {Exchange}");
            }
            Price = book.Price;
            Size = book.Size;
        }
    }
}
