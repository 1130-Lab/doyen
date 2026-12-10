/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Models.Enums;
using Doyen.Backtester;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace CrossExchange.Doyen.ViewModels.Backtesting
{
    /// <summary>
    /// View-model for the backtest configuration panel.
    /// Wraps a <see cref="BacktestEntry"/> and exposes every configurable option,
    /// including algorithm selection, data-source mode, historical JSON path, and
    /// all <see cref="SimulatedClientConfiguration"/> properties.
    /// </summary>
    public partial class BacktestConfigurationViewModel : FontScalableViewModel
    {
        private BacktestEntry? _entry;
        private BacktestListViewModel? _listViewModel;

        // ── identity ────────────────────────────────────────────────────────
        [ObservableProperty] private string _backtestId = string.Empty;

        // ── run state backing fields for MVVM toolkit ────────────────────────
        [ObservableProperty] private BacktestRunState _runState = BacktestRunState.Configuring;
        [ObservableProperty] private int _runProgress;
        [ObservableProperty] private string? _runErrorMessage;


        // ── basic configuration (pass-through to BacktestEntry) ─────────────
        public string BacktestName
        {
            get => _entry?.Name ?? string.Empty;
            set { if (_entry != null) _entry.Name = value; OnPropertyChanged(); }
        }

        public string Exchange
        {
            get => _entry?.Exchange ?? string.Empty;
            set
            {
                if (_entry == null || _entry.Exchange == value) return;
                _entry.Exchange = value;
                OnPropertyChanged();
                LoadSymbolsForExchange(value);
            }
        }

        public string Symbol
        {
            get => _entry?.Symbol ?? string.Empty;
            set { if (_entry != null) _entry.Symbol = value; OnPropertyChanged(); }
        }

        public decimal StartingBalance
        {
            get => _entry?.StartingBalance ?? 10_000m;
            set { if (_entry != null) _entry.StartingBalance = value; OnPropertyChanged(); }
        }

        public BacktestExecutionMethod ExecutionMethod
        {
            get => _entry?.ExecutionMethod ?? BacktestExecutionMethod.TradeAllocation;
            set { if (_entry != null) _entry.ExecutionMethod = value; OnPropertyChanged(); }
        }

        public BacktestFillMethod FillMethod
        {
            get => _entry?.FillMethod ?? BacktestFillMethod.FIFO;
            set { if (_entry != null) _entry.FillMethod = value; OnPropertyChanged(); }
        }

        // ── algorithm ───────────────────────────────────────────────────────
        public string AlgorithmScript
        {
            get => _entry?.AlgorithmScript ?? string.Empty;
            set { if (_entry != null) _entry.AlgorithmScript = value; OnPropertyChanged(); }
        }

        // ── data source ─────────────────────────────────────────────────────
        public BacktestDataSource DataSource
        {
            get => _entry?.DataSource ?? BacktestDataSource.LiveExchange;
            set
            {
                if (_entry != null) _entry.DataSource = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsLiveExchange));
                OnPropertyChanged(nameof(IsHistoricalJson));
            }
        }

        public string HistoricalDataPath
        {
            get => _entry?.HistoricalDataPath ?? string.Empty;
            set { if (_entry != null) _entry.HistoricalDataPath = value; OnPropertyChanged(); }
        }

        public bool IsLiveExchange    => DataSource == BacktestDataSource.LiveExchange;
        public bool IsHistoricalJson  => DataSource == BacktestDataSource.HistoricalJson;

        // ── SimulatedClientConfiguration pass-throughs ──────────────────────
        public decimal TradingFeePercentage
        {
            get => _entry?.SimulatedClientConfiguration.TradingFeePercentage ?? 0m;
            set { if (_entry != null) _entry.SimulatedClientConfiguration.TradingFeePercentage = value; OnPropertyChanged(); }
        }

        public decimal TradingFeeFlat
        {
            get => _entry?.SimulatedClientConfiguration.TradingFeeFlat ?? 0m;
            set { if (_entry != null) _entry.SimulatedClientConfiguration.TradingFeeFlat = value; OnPropertyChanged(); }
        }

        public decimal SlippagePercentage
        {
            get => _entry?.SimulatedClientConfiguration.SlippagePercentage ?? 0m;
            set { if (_entry != null) _entry.SimulatedClientConfiguration.SlippagePercentage = value; OnPropertyChanged(); }
        }

        public decimal MinimumOrderSize
        {
            get => _entry?.SimulatedClientConfiguration.MinimumOrderSize ?? 0m;
            set { if (_entry != null) _entry.SimulatedClientConfiguration.MinimumOrderSize = value; OnPropertyChanged(); }
        }

        public int MaxConcurrentOrders
        {
            get => _entry?.SimulatedClientConfiguration.MaxConcurrentOrders ?? 100;
            set { if (_entry != null) _entry.SimulatedClientConfiguration.MaxConcurrentOrders = value; OnPropertyChanged(); }
        }

        public int MaxOrdersPerSecond
        {
            get => _entry?.SimulatedClientConfiguration.MaxOrdersPerSecond ?? 10;
            set { if (_entry != null) _entry.SimulatedClientConfiguration.MaxOrdersPerSecond = value; OnPropertyChanged(); }
        }

        public int ArtificialDelayMs
        {
            get => _entry?.SimulatedClientConfiguration.ArtificialDelayMs ?? 0;
            set { if (_entry != null) _entry.SimulatedClientConfiguration.ArtificialDelayMs = value; OnPropertyChanged(); }
        }

        public int ArtificialDelayVarianceMs
        {
            get => _entry?.SimulatedClientConfiguration.ArtificialDelayVarianceMs ?? 0;
            set { if (_entry != null) _entry.SimulatedClientConfiguration.ArtificialDelayVarianceMs = value; OnPropertyChanged(); }
        }

        public bool IsConfiguring => RunState == BacktestRunState.Configuring;
        public bool HasEntry      => _entry != null;

        // ── picker sources ───────────────────────────────────────────────────
        public ObservableCollection<string> AvailableExchanges        { get; private set; } = new();
        public ObservableCollection<string> AvailableSymbols          { get; private set; } = new();
        public ObservableCollection<string> AvailableAlgorithmScripts { get; private set; } = new();

        public ObservableCollection<BacktestExecutionMethod> ExecutionMethods { get; } =
            new(Enum.GetValues<BacktestExecutionMethod>().Where(v => v != BacktestExecutionMethod.None));

        public ObservableCollection<BacktestFillMethod> FillMethods { get; } =
            new(Enum.GetValues<BacktestFillMethod>().Where(v => v != BacktestFillMethod.None));

        public ObservableCollection<BacktestDataSource> DataSources { get; } =
            new(Enum.GetValues<BacktestDataSource>());

        // ── commands ─────────────────────────────────────────────────────────
        [RelayCommand]
        private void Run() => _listViewModel?.RunBacktestCommand.Execute(_entry);

        [RelayCommand]
        private void BrowseHistoricalData()
        {
            if (_entry == null) return;
            var topLevel = Avalonia.Application.Current?.ApplicationLifetime is
                Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow
                : null;
            if (topLevel == null) return;

            _ = BrowseFileAsync(topLevel);
        }

        private async System.Threading.Tasks.Task BrowseFileAsync(Avalonia.Controls.Window window)
        {
            var options = new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = "Select Historical Data File",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new Avalonia.Platform.Storage.FilePickerFileType("JSON Files") { Patterns = new[] { "*.json" } },
                    new Avalonia.Platform.Storage.FilePickerFileType("All Files")  { Patterns = new[] { "*.*"    } },
                },
            };

            var result = await window.StorageProvider.OpenFilePickerAsync(options);
            if (result?.Count > 0)
            {
                HistoricalDataPath = result[0].Path.LocalPath;
            }
        }

        // ── constructors ─────────────────────────────────────────────────────
        public BacktestConfigurationViewModel() { }

        public BacktestConfigurationViewModel(BacktestEntry entry, BacktestListViewModel listViewModel)
        {
            _listViewModel = listViewModel;
            AvailableExchanges          = listViewModel.AvailableExchanges;
            AvailableAlgorithmScripts   = listViewModel.AvailableAlgorithmScripts;
            AttachEntry(entry);
        }

        // ── public API ────────────────────────────────────────────────────────
        public void UpdateFromEntry(BacktestEntry entry)
        {
            if (_entry != entry)
                AttachEntry(entry);

            RunState        = entry.State;
            RunProgress     = entry.Progress;
            RunErrorMessage = entry.ErrorMessage;

            OnPropertyChanged(nameof(BacktestName));
            OnPropertyChanged(nameof(Exchange));
            OnPropertyChanged(nameof(Symbol));
            OnPropertyChanged(nameof(StartingBalance));
            OnPropertyChanged(nameof(ExecutionMethod));
            OnPropertyChanged(nameof(FillMethod));
            OnPropertyChanged(nameof(AlgorithmScript));
            OnPropertyChanged(nameof(DataSource));
            OnPropertyChanged(nameof(HistoricalDataPath));
            OnPropertyChanged(nameof(IsLiveExchange));
            OnPropertyChanged(nameof(IsHistoricalJson));
            RefreshSimClientProperties();
        }

        // ── private helpers ───────────────────────────────────────────────────
        private void AttachEntry(BacktestEntry entry)
        {
            _entry = entry;
            BacktestId = entry.Id;
            OnPropertyChanged(nameof(HasEntry));
            if (!string.IsNullOrEmpty(entry.Exchange))
                LoadSymbolsForExchange(entry.Exchange);
        }

        private void LoadSymbolsForExchange(string exchangeName)
        {
            AvailableSymbols.Clear();
            if (string.IsNullOrEmpty(exchangeName)) return;
            if (!Enum.TryParse<CEExchangeType>(exchangeName, out var exchangeType)) return;
            if (!AccountsController.Instance.DoyenExchangesByType.TryGetValue(exchangeType, out var exchange)) return;

            foreach (var symbol in exchange.SymbolQuotesTable.Keys.OrderBy(s => s))
                AvailableSymbols.Add(symbol);

            if (_entry != null && AvailableSymbols.Count > 0 && !AvailableSymbols.Contains(_entry.Symbol))
            {
                _entry.Symbol = AvailableSymbols[0];
                OnPropertyChanged(nameof(Symbol));
            }
        }

        private void RefreshSimClientProperties()
        {
            OnPropertyChanged(nameof(TradingFeePercentage));
            OnPropertyChanged(nameof(TradingFeeFlat));
            OnPropertyChanged(nameof(SlippagePercentage));
            OnPropertyChanged(nameof(MinimumOrderSize));
            OnPropertyChanged(nameof(MaxConcurrentOrders));
            OnPropertyChanged(nameof(MaxOrdersPerSecond));
            OnPropertyChanged(nameof(ArtificialDelayMs));
            OnPropertyChanged(nameof(ArtificialDelayVarianceMs));
        }

        partial void OnRunStateChanged(BacktestRunState value)
        {
            OnPropertyChanged(nameof(IsConfiguring));
        }
    }
}

