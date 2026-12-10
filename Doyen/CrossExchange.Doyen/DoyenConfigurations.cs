/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Models.Enums;

namespace CrossExchange.Doyen
{
    public class DoyenUserHotkeyConfiguration
    {
        public required List<DoyenHotkey> GlobalHotKeys { get; set; }
        public required List<DoyenHotkey> TraderHotKeys { get; set; }
        public required List<DoyenHotkey> AccountHotKeys { get; set; }
    }

    public class DoyenUserSymbolConfiguration
    {
        public Dictionary<string, SymbolSettings> SymbolSettings { get; set; } =
            new Dictionary<string, SymbolSettings>();

        public SymbolSettings GetSymbolSettings(string? symbol)
        {
            if (SymbolSettings.Count == 0)
            {
                SymbolSettings defaultSymbolSettings = new SymbolSettings()
                {
                    Symbol = "Default",
                    IncludedExchanges = new List<CEExchangeType>() { CEExchangeType.All },
                    DefaultExchange = CEExchangeType.BinanceUS,
                    OrderSizeIncrement = 0.0m,
                    OrderPriceIncrement = 0.0m,
                    BasePrecision = 6,
                    QuotePrecision = 6,
                    IsQuoteCurrency = true,
                    DepthOfBookCopyPrice = true,
                    DepthOfBookCopySize = false,
                    DepthOfBookCancelOrders = true,
                };
                SymbolSettings.Add("Default", defaultSymbolSettings);
                return defaultSymbolSettings;
            }
            if (symbol != null && SymbolSettings.TryGetValue(symbol, out SymbolSettings? settings))
            {
                return settings;
            }
            else
            {
                return SymbolSettings["Default"]
                    ?? throw new InvalidOperationException("Default settings must exist in this context.");
            }
        }
    }

    public class DoyenChatConfiguration
    {
        public bool ChatEnabled { get; set; } = true;
    }

    public class DoyenUserAppConfiguration
    {
        public string ConfigurationVersion { get; set; } = "1.0.0";

        public bool UseCurrencyPrecision { get; set; } = true;
        public int CurrencyPrecision { get; set; } = 2;
        public bool UtcTimestamps { get; set; } = false;

        public string? Username { get; set; }
        public bool DisableLandingPage { get; set; } = false;

        public int MaximumChartWindows { get; set; } = 16;
        public int NewsArticlePaginationSize { get; set; } = 10;

        public bool InstalledPythonDependencies { get; set; } = false;
        public bool SaveLayoutOnClose { get; set; } = true;
        public bool UsageDataCollection { get; set; } = true;
        public bool EncryptConfiguration { get; set; } = true;
        public bool ShowSymbolTraderTitles { get; set; } = true;
        public bool EncryptLayouts { get; set; } = true;
        public string BaseAsset { get; set; } = "USDT";
        public bool ScriptedPriceDisplay { get; set; } = true;

        // Layout
        public bool? Layout1x3 { get; set; } = null; // Ultrawide monitor layout -- Chart on top; DOB, TAS, Order Entry on bottom
        public bool? ShowDockableTitles { get; set; } = null; // Ultrahigh monitor layout -- Titles always displayed on dockables

        public bool ErrorSoundEnabled { get; set; }
        public bool WarningSoundEnabled { get; set; }
        public bool MessageSoundEnabled { get; set; }
        public float SoundVolume { get; set; }
    }

    public class SymbolSettings
    {
        public event OnSymbolSettingsChanged? SymbolSettingsChanged;
        public delegate void OnSymbolSettingsChanged(SymbolSettings settings);

        private string? _symbol = null;
        public string? Symbol
        {
            get => _symbol;
            set
            {
                _symbol = value;
                if (_symbol == null)
                    throw new InvalidOperationException("Symbol cannot be set to null.");
                if (_symbol == "Default")
                {
                    BaseSymbol = "Default";
                    QuoteSymbol = "Default";
                }
                else
                {
                    LoadPair();
                }
            }
        }
        public string? BaseSymbol { get; set; }
        public string? QuoteSymbol { get; set; }
        public bool IsBaseCurrency { get; set; } = false;
        public bool IsQuoteCurrency { get; set; } = false;
        public decimal OrderSizeIncrement { get; set; } = 0.0m;
        public decimal OrderPriceIncrement { get; set; } = 0.0m;
        public CEExchangeType DefaultExchange { get; set; } = CEExchangeType.BinanceUS;
        public List<CEExchangeType> IncludedExchanges { get; set; } = new List<CEExchangeType>() { CEExchangeType.All };
        public List<CEExchangeType> ExcludedExchanges { get; set; } = new List<CEExchangeType>() { };
        public int BasePrecision { get; set; } = 6;
        public int QuotePrecision { get; set; } = 2;
        public bool AverageHighLowCandles { get; set; } = true;
        public bool DepthOfBookCopyPrice { get; set; }
        public bool DepthOfBookCopySize { get; set; }
        public bool DepthOfBookCancelOrders { get; set; }
        public bool AlertOnCancel { get; set; } = true;
        public bool AlertOnTrade { get; set; } = true;
        public bool AlertOnOrder { get; set; } = true;
        public string? AlertSound { get; set; }

        public void LoadPair()
        {
            if (string.IsNullOrEmpty(_symbol))
                throw new InvalidOperationException($"{nameof(_symbol)} cannot be null or empty.");
            string[] pair = _symbol.Split('-');
            if (pair.Length == 2)
            {
                BaseSymbol = pair[0];
                QuoteSymbol = pair[1];
                IsBaseCurrency = BaseSymbol.Contains("USD");
                IsQuoteCurrency = QuoteSymbol.Contains("USD");
                if (ConfigurationController.Instance.AppConfiguration.UseCurrencyPrecision)
                {
                    if (IsBaseCurrency)
                    {
                        BasePrecision = ConfigurationController.Instance.AppConfiguration.CurrencyPrecision;
                    }
                    else if (IsQuoteCurrency)
                    {
                        QuotePrecision = ConfigurationController.Instance.AppConfiguration.CurrencyPrecision;
                    }
                }
            }
        }

        public void Copy(SymbolSettings other, bool notify = false)
        {
            if (other == null)
                throw new ArgumentNullException(nameof(other));

            Symbol = other.Symbol;
            BaseSymbol = other.BaseSymbol;
            QuoteSymbol = other.QuoteSymbol;
            IsBaseCurrency = other.IsBaseCurrency;
            IsQuoteCurrency = other.IsQuoteCurrency;
            OrderSizeIncrement = other.OrderSizeIncrement;
            OrderPriceIncrement = other.OrderPriceIncrement;
            DefaultExchange = other.DefaultExchange;
            IncludedExchanges = other.IncludedExchanges;
            ExcludedExchanges = other.ExcludedExchanges;
            BasePrecision = other.BasePrecision;
            QuotePrecision = other.QuotePrecision;
            DepthOfBookCancelOrders = other.DepthOfBookCancelOrders;
            DepthOfBookCopyPrice = other.DepthOfBookCopyPrice;
            DepthOfBookCopySize = other.DepthOfBookCopySize;
            AverageHighLowCandles = other.AverageHighLowCandles;
            AlertSound = other.AlertSound;
            SymbolSettingsChanged?.Invoke(this);
        }
    }
}
