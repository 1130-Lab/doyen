/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using AvaloniaEdit.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Models.Enums;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class SymbolEditorViewModel : FontScalableViewModel, IDisposable
    {
        private AudioPlayer _audioPlayer = new AudioPlayer();

        [ObservableProperty]
        private string _selectedSymbolSetting = "Default";

        [ObservableProperty]
        private ObservableCollection<string> _symbolSettingsList = new ObservableCollection<string>();

        [ObservableProperty]
        private List<string> _symbolsList = new List<string>();

        [ObservableProperty]
        private List<CEExchangeType> _exchanges = new List<CEExchangeType>();

        [ObservableProperty]
        private List<CEExchangeType> _authenticatedExchanges = new List<CEExchangeType>();

        [ObservableProperty]
        private bool _isNotDefaultSymbol;

        [ObservableProperty]
        private string _symbol = string.Empty;

        [ObservableProperty]
        private ObservableCollection<CEExchangeType> _includedExchangeList = new ObservableCollection<CEExchangeType>();

        [ObservableProperty]
        private ObservableCollection<CEExchangeType> _excludedExchangeList = new ObservableCollection<CEExchangeType>();

        [ObservableProperty]
        private ObservableCollection<CEExchangeType> _selectedIncludedExchanges = new ObservableCollection<CEExchangeType>();

        [ObservableProperty]
        private ObservableCollection<CEExchangeType> _selectedExcludedExchanges = new ObservableCollection<CEExchangeType>();

        [ObservableProperty]
        private CEExchangeType? _defaultExchange = CEExchangeType.Unknown;

        [ObservableProperty]
        private bool _copyPriceChecked = true;

        [ObservableProperty]
        private bool _copySizeChecked = false;
        
        [ObservableProperty]
        private bool _cancelOrdersChecked = true;

        [ObservableProperty]
        private int _basePrecision = 6;

        [ObservableProperty]
        private int _quotePrecision = 6;

        [ObservableProperty]
        private decimal _priceIncrement = 0.0m;

        [ObservableProperty]
        private decimal _sizeIncrement = 0.0m;

        [ObservableProperty]
        private bool _isBaseCurrency = false;

        [ObservableProperty]
        private bool _isQuoteCurrency = true;

        [ObservableProperty]
        private List<string> _alertSoundList = new List<string>();

        [ObservableProperty]
        private string _alertSound = "None";

        [ObservableProperty]
        private bool _symbolEditorMinimized = false;

        [ObservableProperty]
        private bool _hasChanges = false;

        [ObservableProperty]
        private bool _isValidSymbol = false;

        [ObservableProperty]
        private bool _averageHighLowCandles = true;

        public SymbolEditorViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            InitializeSettings();
            PropertyChanged += SymbolEditorViewModel_PropertyChanged;
        }

        private void SymbolEditorViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(SelectedSymbolSetting):
                    LoadSymbolSettings();
                    IsNotDefaultSymbol = Symbol != "Default" && !string.IsNullOrEmpty(Symbol);
                    HasChanges = false;
                    break;
                case nameof(HasChanges):
                    // Ignore changes to HasChanges itself to avoid recursion
                    break;
                case nameof(Symbol):
                    IsValidSymbol = !string.IsNullOrEmpty(Symbol) && SymbolsList.Contains(Symbol) && !SymbolSettingsList.Contains(Symbol);
                    HasChanges = Symbol == SelectedSymbolSetting && IsNotDefaultSymbol;
                    break;
                case nameof(AverageHighLowCandles):
                case nameof(IsBaseCurrency):
                case nameof(IsQuoteCurrency):
                case nameof(SizeIncrement):
                case nameof(PriceIncrement):
                case nameof(DefaultExchange):
                case nameof(IncludedExchangeList):
                case nameof(ExcludedExchangeList):
                case nameof(CopyPriceChecked):
                case nameof(CopySizeChecked):
                case nameof(CancelOrdersChecked):
                case nameof(BasePrecision):
                case nameof(QuotePrecision):
                case nameof(AlertSound):
                    // Set HasChanges to true for any other property change
                    HasChanges = Symbol == SelectedSymbolSetting;
                    break;
            }
        }

        private void LoadSymbolSettings()
        {
            if (ConfigurationController.Instance.SymbolConfiguration == null)
            {
                throw new InvalidOperationException("SymbolConfiguration is null.");
            }
            LoadDoyenUserSymbolSettings(ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(SelectedSymbolSetting));
        }

        private void InitializeSettings()
        {
            SymbolsList = AccountsController.Instance.GlobalSymbols.ToList();
            Exchanges = new List<CEExchangeType>();
            foreach (var exchange in AccountsController.Instance.DoyenExchangesByType)
            {
                Exchanges.Add(exchange.Key);
                if (string.IsNullOrEmpty(exchange.Value.Configuration.PrivateAPIKey) == false)
                {
                    if (DefaultExchange == null || DefaultExchange == CEExchangeType.Unknown)
                    {
                        DefaultExchange = exchange.Key;
                    }
                    AuthenticatedExchanges.Add(exchange.Key);
                }
            }
            IncludedExchangeList.AddRange(Exchanges);
            if (ConfigurationController.Instance.SymbolConfiguration == null)
            {
                throw new InvalidOperationException("SymbolConfiguration is null.");
            }
            LoadDoyenUserSymbolSettings(ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(Symbol));
            if (ConfigurationController.Instance.SymbolConfiguration.SymbolSettings != null && ConfigurationController.Instance.SymbolConfiguration.SymbolSettings.Count > 0)
            {
                SymbolSettingsList.AddRange(ConfigurationController.Instance.SymbolConfiguration.SymbolSettings.Keys.ToList());
            }
            AlertSoundList.AddRange(AudioController.Instance.ActivitySoundFileNames);
        }

        [RelayCommand]
        private void DemoSound()
        {
            Trace.WriteLine($"Demo sound for {AlertSound}.");
            AudioController.Instance.Play(AlertSound);
        }

        [RelayCommand]
        private void SaveConfiguration()
        {

            Trace.WriteLine($"Saving configuration for {SelectedSymbolSetting}.");
            if (ConfigurationController.Instance.SymbolConfiguration == null)
            {
                throw new InvalidOperationException("SymbolConfiguration is null.");
            }
            if (SymbolSettingsList.Contains(SelectedSymbolSetting) == false)
            {
                if (string.IsNullOrEmpty(SelectedSymbolSetting))
                {
                    return;
                }
                SymbolSettings settings = CreateDoyenUserSymbolSettings();
                if (settings == null) throw new InvalidOperationException($"{nameof(settings)} is null.");
                if (settings.Symbol == null) throw new InvalidOperationException($"{nameof(settings.Symbol)} is null.");

                ConfigurationController.Instance.SymbolConfiguration.SymbolSettings.Add(settings.Symbol, settings);
                SymbolSettingsList.Add(Symbol);
            }
            else
            {
                var existingSymbolSettings = ConfigurationController.Instance.SymbolConfiguration.SymbolSettings[SelectedSymbolSetting];
                existingSymbolSettings.Copy(CreateDoyenUserSymbolSettings(), true);
            }
            NotificationController.Instance.Show($"{Symbol} Settings", "Settings saved successfully.", Avalonia.Controls.Notifications.NotificationType.Success);
            HasChanges = false;
        }

        [RelayCommand]
        private void RemoveConfiguration()
        {
            Trace.WriteLine($"Removing configuration for {SelectedSymbolSetting}.");
            if (SymbolSettingsList.Contains(SelectedSymbolSetting))
            {
                if (SelectedSymbolSetting == "Default")
                {
                    return;
                }
                if (ConfigurationController.Instance.SymbolConfiguration == null)
                {
                    throw new InvalidOperationException("SymbolConfiguration is null.");
                }
                ConfigurationController.Instance.SymbolConfiguration.SymbolSettings.Remove(SelectedSymbolSetting);
                SymbolSettingsList.Remove(SelectedSymbolSetting);
                SelectedSymbolSetting = "Default";
            }
        }

        [RelayCommand]
        private void CreateConfiguration()
        {
            Trace.WriteLine($"Selected symbol {Symbol}.");
            if (!SymbolSettingsList.Contains(Symbol))
            {
                SymbolSettingsList.Add(Symbol);
                var settings = CreateDoyenUserSymbolSettings();
                settings.Symbol = Symbol;
                if (ConfigurationController.Instance.SymbolConfiguration == null)
                {
                    throw new InvalidOperationException("SymbolConfiguration is null.");
                }
                ConfigurationController.Instance.SymbolConfiguration.SymbolSettings.Add(Symbol, settings);
                SelectedSymbolSetting = Symbol;
            }
            else
            {
                SelectedSymbolSetting = Symbol;
            }
        }

        [RelayCommand]
        private void IncludeExchange()
        {
            Trace.WriteLine($"Adding included exchange for {string.Join(',', SelectedIncludedExchanges)}.");
            List<CEExchangeType> copy = SelectedExcludedExchanges.ToList();
            foreach (CEExchangeType exchange in copy)
            {
                ExcludedExchangeList.Remove(exchange);
                if (exchange != CEExchangeType.All)
                {
                    IncludedExchangeList.Add(exchange);
                }
                else
                {
                    foreach (var subExchange in Exchanges)
                    {
                        if (!IncludedExchangeList.Contains(subExchange))
                        {
                            IncludedExchangeList.Add(subExchange);
                        }
                    }
                }
            }
        }

        [RelayCommand]
        private void ExcludeExchange()
        {
            Trace.WriteLine($"Removing included exchange for {string.Join(',', SelectedExcludedExchanges)}.");
            List<CEExchangeType> copy = SelectedIncludedExchanges.ToList();
            foreach (CEExchangeType exchange in copy)
            {
                IncludedExchangeList.Remove(exchange);
                if (exchange != CEExchangeType.All)
                {
                    ExcludedExchangeList.Add(exchange);
                }
                else
                {
                    foreach (var subExchange in Exchanges)
                    {
                        if (!ExcludedExchangeList.Contains(subExchange))
                        {
                            ExcludedExchangeList.Add(subExchange);
                        }
                    }
                }
            }
        }

        internal SymbolSettings CreateDoyenUserSymbolSettings()
        {
            return new SymbolSettings
            {
                Symbol = Symbol,
                IsBaseCurrency = IsBaseCurrency,
                IsQuoteCurrency = IsQuoteCurrency,
                OrderSizeIncrement = SizeIncrement,
                OrderPriceIncrement = PriceIncrement,
                DefaultExchange = DefaultExchange ?? CEExchangeType.Unknown,
                IncludedExchanges = IncludedExchangeList?.ToList() ?? new List<CEExchangeType>(),
                ExcludedExchanges = ExcludedExchangeList?.ToList() ?? new List<CEExchangeType>(),
                BasePrecision = BasePrecision,
                QuotePrecision = QuotePrecision,
                DepthOfBookCancelOrders = CancelOrdersChecked,
                DepthOfBookCopyPrice = CopyPriceChecked,
                DepthOfBookCopySize = CopySizeChecked,
                AverageHighLowCandles = AverageHighLowCandles,
                AlertSound = AlertSound
            };
        }

        internal void LoadDoyenUserSymbolSettings(SymbolSettings settings)
        {
            Symbol = settings.Symbol ?? string.Empty;
            IsBaseCurrency = settings.IsBaseCurrency;
            IsQuoteCurrency = settings.IsQuoteCurrency;
            SizeIncrement = settings.OrderSizeIncrement;
            PriceIncrement = settings.OrderPriceIncrement;
            DefaultExchange = settings.DefaultExchange;
            IncludedExchangeList = new ObservableCollection<CEExchangeType>(settings.IncludedExchanges ?? new List<CEExchangeType>());
            ExcludedExchangeList = new ObservableCollection<CEExchangeType>(settings.ExcludedExchanges ?? new List<CEExchangeType>());
            CopySizeChecked = settings.DepthOfBookCopySize;
            CopyPriceChecked = settings.DepthOfBookCopyPrice;
            CancelOrdersChecked = settings.DepthOfBookCancelOrders;
            BasePrecision = settings.BasePrecision;
            QuotePrecision = settings.QuotePrecision;
            AverageHighLowCandles = settings.AverageHighLowCandles;
            AlertSound = settings.AlertSound ?? "None";
        }

        public new void Dispose()
        {
            Trace.WriteLine("Disposing SymbolEditorViewModel.");
            PropertyChanged -= SymbolEditorViewModel_PropertyChanged;
            _audioPlayer.Dispose();
        }
    }
}
