/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using CrossExchange.Doyen.Controllers;
using ExchangeSharp;
using Serilog;

namespace CrossExchange.Doyen.Models
{
    public class DoyenTrade
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenTrade>();
        
        private string? _key = null;
        private decimal _price;
        private decimal _size;
        private SymbolSettings? _displaySettings;
        public DateTime Timestamp { get; set; }
        public string? Exchange { get; set; }
        public string? Symbol { get; set; }
        public decimal Price
        {
            get { return _price; }
            set
            {
                if (Symbol == null)
                {
                    _logger.Error("Cannot set Price: Symbol is null for trade at {Timestamp}", Timestamp);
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
                _price = Math.Round(value, _displaySettings.QuotePrecision).Normalize(); 
            }
        }
        public decimal Size
        {
            get { return _size; }
            set
            {
                if (Symbol == null)
                {
                    _logger.Error("Cannot set Size: Symbol is null for trade at {Timestamp}", Timestamp);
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
                _size = Math.Round(value, _displaySettings.BasePrecision).Normalize(); 
            }
        }
        public string? Side { get; set; }
        public decimal Notional => Price * Size;
        public bool Partial { get; set; }
        public decimal OrderSize { get; set; }
        public string? OrderId { get; set; }

        internal string GetKey()
        {
            if (_key == null) _key = $"{Exchange}-{Timestamp}-{Price}-{Size}";

            return _key;
        }
    }
}
