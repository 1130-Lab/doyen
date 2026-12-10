/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Models.Utility;
using CrossExchange.Doyen.Scripting.Indicators.Models;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Doyen.gRPC.Common;
using Doyen.gRPC.Indicators;
using ScottPlot;
using ScottPlot.Plottables;
using Serilog;
using SukiUI;
using SukiUI.Dialogs;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class DoyenChartViewModel : FontScalableTool, ISerializedLayout, IDisposableViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenChartViewModel>();

        internal event OnKeyBindingAdded? KeyBindingAddedEvent;
        internal delegate void OnKeyBindingAdded(KeyBinding keybinding);

        internal event OnIndicatorAdded? IndicatorAddedEvent;
        internal delegate void OnIndicatorAdded(string indicatorName, string indicatorId);

        internal event OnIndicatorRemoved? IndicatorRemovedEvent;
        internal delegate void OnIndicatorRemoved(string indicatorId);

        [ObservableProperty]
        private ScottPlot.Avalonia.AvaPlot _avaPlot;

        [ObservableProperty]
        private ObservableCollection<CEExchangeType>? _exchanges = new ObservableCollection<CEExchangeType>()
        {
            CEExchangeType.All,
        };
        private HashSet<CEExchangeType> _exchangesInternal = new HashSet<CEExchangeType>();

        [ObservableProperty]
        private ObservableCollection<CECandlestickTimeFrame>? _timeframes =
            new ObservableCollection<CECandlestickTimeFrame>()
            {
                CECandlestickTimeFrame.OneMinute,
                CECandlestickTimeFrame.FiveMinutes,
                CECandlestickTimeFrame.FifteenMinutes,
                CECandlestickTimeFrame.OneHour,
                CECandlestickTimeFrame.OneDay,
            };

        [ObservableProperty]
        private CEExchangeType _selectedExchange = CEExchangeType.All;

        [ObservableProperty]
        private CECandlestickTimeFrame _selectedTimeframe = CECandlestickTimeFrame.FiveMinutes;

        [ObservableProperty]
        private bool _isAutoScrollEnabled = true;

        [ObservableProperty]
        private string _autoScrollIcon = "CheckboxMarkedCircle";

        [ObservableProperty]
        private ActiveIndicatorsViewModel _activeIndicatorsControl = new ActiveIndicatorsViewModel();

        [ObservableProperty]
        private ObservableCollection<string> _indicators = new ObservableCollection<string>();

        [ObservableProperty]
        private string _selectedIndicator = string.Empty;

        private Dictionary<string, string> _activeIndicatorIdsToScriptNameTable = new Dictionary<string, string>();
        private Dictionary<string, string> _activeIndicatorsIdsToNameTable = new Dictionary<string, string>();

        private IDoyenSingleInstanceView _chartView = null!;
        internal IDoyenSingleInstanceView ChartView
        {
            get { return _chartView; }
            set
            {
                if (_chartView != value)
                {
                    _chartView = value;
                    ActiveIndicatorsControl.ParentChartView = _chartView;
                }
            }
        }
        internal string? Symbol => _symbol;
        private string? _symbol;
        private volatile bool _isSubscribing = false;
        private volatile bool _isLoading = false;

        private SemaphoreSlim _updateLock = new SemaphoreSlim(1, 1);
        private Dictionary<DateTimeOffset, CandlestickPlot> _candlestickPlotTable =
            new Dictionary<DateTimeOffset, CandlestickPlot>();
        private DoyenMasterCandlesticks? _candlestickMaster;

        public SymbolTraderViewModel? ParentTraderViewModel { get; set; }

        private SymbolSettings? _symbolSettings;
        public DoyenLayout? CurrentLayout { get; set; }

        private Dictionary<string, IDoyenIndicatorChart?> _indicatorCharts =
            new Dictionary<string, IDoyenIndicatorChart?>();

        private volatile bool _isDisposed = false;

        private DoyenCandlestick[] DataMessage { get; } = new DoyenCandlestick[1] { new DoyenCandlestick() };

        public Action? OnDisposedEvent { get; set; }

        private static TimeSpan _utcOffset = DateTime.UtcNow - DateTime.Now;

        public DoyenChartViewModel()
        {
            _logger.Debug($"Initializing DoyenChartViewModel {Id}");

            AvaPlot = new ScottPlot.Avalonia.AvaPlot();

            SelectedExchange = CEExchangeType.All;
            SelectedTimeframe = CECandlestickTimeFrame.FiveMinutes;
            AvaPlot.Plot.Axes.DateTimeTicksBottom();
            AvaPlot.Plot.Axes.AutoScaleExpand();

            var theme = SukiTheme.GetInstance();
            var primaryColor = theme.ActiveColorTheme!.Primary;
            var primaryColorDark = theme.ActiveColorTheme.PrimaryDark;
            var accentColor = theme.ActiveColorTheme.Accent;
            var accentColorDark = theme.ActiveColorTheme.AccentDark;
            AvaPlot.Plot.Grid.MajorLineColor = new Color(primaryColorDark.R, primaryColorDark.G, primaryColorDark.B);
            AvaPlot.Plot.Grid.MinorLineColor = new Color(accentColor.R, accentColor.G, accentColor.B);
            AvaPlot.Plot.FigureBackground.Color = new Color(primaryColor.R, primaryColor.G, primaryColor.B, 0);
            AvaPlot.Plot.Grid.XAxisStyle.FillColor1 = new Color(primaryColor.R, primaryColor.G, primaryColor.B, 0);
            AvaPlot.Plot.Grid.XAxisStyle.FillColor2 = new Color(
                primaryColorDark.R,
                primaryColorDark.G,
                primaryColorDark.B,
                0
            );
            AvaPlot.Plot.Grid.YAxisStyle.FillColor1 = new Color(primaryColor.R, primaryColor.G, primaryColor.B, 0);
            AvaPlot.Plot.Grid.YAxisStyle.FillColor2 = new Color(
                primaryColorDark.R,
                primaryColorDark.G,
                primaryColorDark.B,
                0
            );
            AvaPlot.Plot.Axes.Color(new Color(primaryColor.R, primaryColor.G, primaryColor.B));

            if (AppController.Instance.DoyenIndicatorManager == null)
            {
                _logger.Error("DoyenIndicatorManager is not initialized during chart view model construction");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager)} is not initialized."
                );
            }
            Indicators = AppController.Instance.DoyenIndicatorManager?.Indicators ?? new ObservableCollection<string>();
            _activeIndicatorsControl.IndicatorStopped += _activeIndicatorsControl_IndicatorStopped;
            _activeIndicatorsControl.IndicatorRestarted += _activeIndicatorsControl_IndicatorRestarted;

            _logger.Information("DoyenChartViewModel initialized successfully");
        }

#if !FREE && !DEBUG_FREE
        public void Add()
        {
            ParentTraderViewModel?.AddChartView();
        }
#endif

        public void ResetView()
        {
            _ = Task.Factory.StartNew(async () =>
            {
                await ResetIndicatorChartRange(TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe));
            });
        }

        public void Close()
        {
            if (this.Id == "ChartView")
            {
                NotificationController.Instance.ShowToast(
                    "Invalid Action",
                    "Main Chart cannot be closed.",
                    Avalonia.Controls.Notifications.NotificationType.Warning
                );
                return;
            }
            ParentTraderViewModel?.CloseChartView(this);
        }

        public void AddIndicator(string indicatorName)
        {
            SelectedIndicator = indicatorName;
            AddIndicatorCommand.Execute(null);
        }

        public void RemoveIndicatorByName(string name)
        {
            var indicatorId = _activeIndicatorsIdsToNameTable.FirstOrDefault(t => t.Value == name).Key;
            if (indicatorId != null)
            {
                _ = RemoveIndicatorAsync(indicatorId, true);
            }
        }

        public void Rename()
        {
            var textEditViewModel = new TextEditorViewModel(Title);
            AppController
                .Instance.DialogManager.CreateDialog()
                .WithTitle("Rename Chart")
                .WithContent(textEditViewModel)
                .WithActionButton(
                    "Save",
                    _ =>
                    {
                        Title = textEditViewModel.Text.Trim();
                    },
                    true,
                    "Flat"
                )
                .WithActionButton("Close", _ => { }, true, "Primary")
                .Dismiss()
                .ByClickingBackground()
                .TryShow();
        }

        internal void AddKeyBinding(KeyBinding keybinding)
        {
            KeyBindingAddedEvent?.Invoke(keybinding);
        }

        internal ReadOnlyDictionary<string, string> GetActiveIndicatorTable()
        {
            return new ReadOnlyDictionary<string, string>(_activeIndicatorIdsToScriptNameTable);
        }

        private async void _activeIndicatorsControl_IndicatorRestarted(string id, string name, string options)
        {
            _logger.Information("Restarting indicator: {IndicatorId} ({IndicatorName})", id, name);

            if (AppController.Instance.DoyenIndicatorManager == null)
            {
                _logger.Error("Cannot restart indicator: DoyenIndicatorManager is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager)} is not initialized."
                );
            }
            if (AppController.Instance.DoyenIndicatorManager.IndicatorClient == null)
            {
                _logger.Error("Cannot restart indicator: IndicatorClient is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager.IndicatorClient)} is not initialized."
                );
            }
            if (_symbol == null)
            {
                _logger.Error("Cannot restart indicator: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
            }

            await AppController.Instance.DoyenIndicatorManager.IndicatorClient.StopIndicatorAsync(id);
            if (_indicatorCharts.TryGetValue(id, out var chart) && chart != null)
            {
                string script = _activeIndicatorIdsToScriptNameTable[id];
                ClearChart(id, chart);

                // Save updated indicator configuration
                SaveIndicatorConfiguration(name, options);

                id = Guid.NewGuid().ToString();
                var response =
                    await AppController.Instance.DoyenIndicatorManager!.IndicatorClient!.InitializeIndicatorAsync(
                        id,
                        _symbol,
                        script
                    );
                if (response != null)
                {
                    await StartIndicator(id, script, options);
                    AddActiveIndicator(name, id);
                    _logger.Information("Indicator restarted successfully: {IndicatorId} ({IndicatorName})", id, name);
                }
                else
                {
                    _logger.Error("Failed to restart indicator: {IndicatorName}", name);
                }
            }
        }

        private async void _activeIndicatorsControl_IndicatorStopped(string id)
        {
            _logger.Information("Stopping indicator: {IndicatorId}", id);
            await RemoveIndicatorAsync(id, true);
        }

        private async Task RemoveIndicatorAsync(string id, bool deleteFile = false)
        {
            if (AppController.Instance.DoyenIndicatorManager == null)
            {
                _logger.Error("Cannot remove indicator: DoyenIndicatorManager is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager)} is not initialized."
                );
            }
            if (AppController.Instance.DoyenIndicatorManager.IndicatorClient == null)
            {
                _logger.Error("Cannot remove indicator: IndicatorClient is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager.IndicatorClient)} is not initialized."
                );
            }

            await AppController.Instance.DoyenIndicatorManager.IndicatorClient.StopIndicatorAsync(id);
            if (_indicatorCharts.TryGetValue(id, out var chart) && chart != null)
            {
                string indicatorName = _activeIndicatorIdsToScriptNameTable[id];

                // Remove saved indicator configuration
                if (deleteFile)
                {
                    RemoveIndicatorConfiguration(indicatorName);
                }
                ClearChart(id, chart);
                _logger.Information(
                    "Indicator removed successfully: {IndicatorId} ({IndicatorName})",
                    id,
                    indicatorName
                );
                IndicatorRemovedEvent?.Invoke(id);
            }
        }

        private void ClearChart(string id, IDoyenIndicatorChart chart)
        {
            chart.Clear();
            string name = _activeIndicatorsIdsToNameTable[id];
            _activeIndicatorIdsToScriptNameTable.Remove(id);
            _activeIndicatorsIdsToNameTable.Remove(id);
            _indicatorCharts.Remove(id);
        }

        protected override async void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (_isSubscribing || _isLoading)
                return; // Prevents re-entrancy issues during subscription changes
            if (e.PropertyName == nameof(SelectedExchange))
            {
                if (_symbol == null)
                {
                    _logger.Error("Cannot change exchange: Symbol is not initialized");
                    throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
                }

                _logger.Debug("Exchange changed to {Exchange} for symbol {Symbol}", SelectedExchange, _symbol);
                if (ConfigurationController.Instance.AppConfiguration.UsageDataCollection)
                {
                    await AppController.Instance.CommunityApi.AddChartActionAsync(
                        _symbol,
                        SelectedExchange.ToString(),
                        SelectedTimeframe.ToString()
                    );
                }

                await ResubscribeAsync();
            }
            else if (e.PropertyName == nameof(SelectedTimeframe))
            {
                if (_symbol == null)
                {
                    _logger.Error("Cannot change timeframe: Symbol is not initialized");
                    throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
                }

                _logger.Debug("Timeframe changed to {Timeframe} for symbol {Symbol}", SelectedTimeframe, _symbol);
                if (ConfigurationController.Instance.AppConfiguration.UsageDataCollection)
                {
                    await AppController.Instance.CommunityApi.AddChartActionAsync(
                        _symbol,
                        SelectedExchange.ToString(),
                        SelectedTimeframe.ToString()
                    );
                }

                await ResubscribeAsync();
            }
        }

        private async Task ResubscribeAsync()
        {
            if (_symbol == null)
            {
                _logger.Error("Cannot resubscribe: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
            }
            await UnsubscribeSymbolAsync();
            await SubscribeSymbolAsync(_symbol);
        }

        internal async Task SubscribeSymbolAsync(string symbol, bool addPriceDisplay = true)
        {
            await _updateLock.WaitAsync();
            try
            {
                _logger.Information(
                    "Subscribing to symbol: {Symbol} on exchange {Exchange} with timeframe {Timeframe}",
                    symbol,
                    SelectedExchange,
                    SelectedTimeframe
                );

                if (_isSubscribing)
                {
                    _logger.Debug("Already subscribing to symbol, skipping");
                    return;
                }
                else
                {
                    _isSubscribing = true;
                }

                if (!symbol.Contains('-'))
                {
                    _logger.Error("Invalid symbol format: {Symbol}", symbol);
                    throw new InvalidOperationException($"{nameof(symbol)} Symbol is not valid.");
                }

                _symbol = symbol;

                if (ConfigurationController.Instance.SymbolConfiguration == null)
                {
                    _logger.Error("Cannot subscribe to symbol: SymbolConfiguration is null");
                    throw new InvalidOperationException("SymbolConfiguration is null.");
                }

                _symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(_symbol);
                if (_symbolSettings == null)
                {
                    _logger.Error("Cannot find symbol settings for {Symbol}", _symbol);
                    throw new InvalidOperationException(
                        $"{nameof(DoyenChartViewModel)} SymbolSettings is null for symbol: {_symbol}."
                    );
                }

                _symbolSettings.SymbolSettingsChanged += _symbolSettings_SymbolSettingsChanged;

                if (_symbolSettings.IncludedExchanges == null || !_symbolSettings.IncludedExchanges.Any())
                {
                    _logger.Debug("No included exchanges found for {Symbol}, defaulting to All", _symbol);
                    _symbolSettings.IncludedExchanges = new List<CEExchangeType>() { CEExchangeType.All };
                }

                var validExchanges = new List<Models.DoyenExchange>();
                foreach (var exchange in AccountsController.Instance.DoyenExchangesByType)
                {
                    if (
                        exchange.Value.Configuration.ChartingEnabled
                        && (
                            _symbolSettings.IncludedExchanges.Contains(CEExchangeType.All)
                            || _symbolSettings.IncludedExchanges.Contains(exchange.Key)
                        )
                    )
                    {
                        validExchanges.Add(exchange.Value);
                        _logger.Debug("Added valid exchange for charting: {Exchange}", exchange.Key);
                    }
                }

                _logger.Information(
                    "Found {ExchangeCount} valid exchanges for symbol {Symbol}",
                    validExchanges.Count,
                    _symbol
                );

                if (
                    !AccountsController.Instance.MasterCandlesticks.TryGetValue(
                        DoyenMasterCandlesticks.GetHashKey(_symbol, SelectedTimeframe),
                        out DoyenMasterCandlesticks? master
                    )
                )
                {
                    _logger.Debug(
                        "Creating new master candlesticks for {Symbol} {Timeframe}",
                        _symbol,
                        SelectedTimeframe
                    );
                    master = new DoyenMasterCandlesticks(_symbol, SelectedTimeframe);
                    AccountsController.Instance.MasterCandlesticks.Add(master.HashKey, master);
                }

                if (SelectedExchange == CEExchangeType.All)
                {
                    _logger.Debug("Processing all exchanges for symbol {Symbol}", _symbol);
                    _candlestickMaster = master;
                    _candlestickMaster!.Clear();
                    _candlestickMaster.RequestReloadHistoricalCandlesEvent +=
                        _candlestickMaster_RequestReloadHistoricalCandlesEvent;

                    await Parallel.ForEachAsync(
                        validExchanges,
                        async (validExchange, cancel) =>
                        {
                            await GetHistoricalDataByTimeframe(validExchange);
                        }
                    );

                    // Load saved indicators for this symbol
                    await LoadSavedIndicators();

                    if (ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay && addPriceDisplay)
                    {
                        string? priceDisplay = null;
                        if (_indicatorCharts.Any())
                        {
                            priceDisplay = Indicators.FirstOrDefault(t => t == "PriceDisplay");
                        }
                        if (priceDisplay == null)
                        {
                            if (AppController.Instance.DoyenIndicatorManager == null)
                            {
                                _logger.Error("Cannot add price display: DoyenIndicatorManager is not initialized");
                                throw new InvalidOperationException(
                                    $"{nameof(AppController.Instance.DoyenIndicatorManager)} is not initialized."
                                );
                            }
                            if (AppController.Instance.DoyenIndicatorManager.IndicatorClient == null)
                            {
                                _logger.Error("Cannot add price display: IndicatorClient is not initialized");
                                throw new InvalidOperationException(
                                    $"{nameof(AppController.Instance.DoyenIndicatorManager.IndicatorClient)} is not initialized."
                                );
                            }
                            string inputId = Guid.NewGuid().ToString();
                            var response =
                                await AppController.Instance.DoyenIndicatorManager.IndicatorClient.InitializeIndicatorAsync(
                                    inputId,
                                    symbol,
                                    "PriceDisplay"
                                );
                            if (response != null)
                            {
                                await StartIndicator(
                                    response.Id,
                                    AddActiveIndicator("PriceDisplay", response.Id),
                                    response.OptionsJsonDataRequest
                                );
                                SaveIndicatorConfiguration("PriceDisplay", response.OptionsJsonDataRequest);
                                _logger.Debug("Added PriceDisplay indicator for symbol {Symbol}", symbol);
                            }
                        }
                    }

                    _candlestickMaster!.CandlestickUpdateEvent +=
                        ExchangeClient_AveragedExchange_CandlestickUpdateEvent;

                    if (ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay)
                    {
                        await ResetIndicatorChartRange(TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe), false);
                    }
                    else
                    {
                        ResetRawDataChartRange(
                            TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe),
                            CEExchangeType.All
                        );
                    }

                    await Parallel.ForEachAsync(
                        validExchanges,
                        async (validExchange, cancel) =>
                        {
                            await SubscribeByTimeframe(validExchange);
                        }
                    );
                }
                else
                {
                    _logger.Debug(
                        "Processing single exchange {Exchange} for symbol {Symbol}",
                        SelectedExchange,
                        _symbol
                    );
                    Models.DoyenExchange? thisExchange = AccountsController.Instance.GetExchange(
                        SelectedExchange.ToString()
                    );
                    if (thisExchange == null)
                    {
                        _logger.Error("Exchange {Exchange} not found or not initialized", SelectedExchange);
                        throw new InvalidOperationException(
                            $"{nameof(Models.DoyenExchange)} for {SelectedExchange} is not initialized."
                        );
                    }

                    await GetHistoricalDataByTimeframe(thisExchange);

                    // Load saved indicators for this symbol
                    await LoadSavedIndicators();

                    if (ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay)
                    {
                        if (!_indicatorCharts.Any())
                        {
                            var priceDisplay = Indicators.FirstOrDefault(t => t == "PriceDisplay");
                            if (priceDisplay != null)
                            {
                                if (AppController.Instance.DoyenIndicatorManager == null)
                                {
                                    _logger.Error("Cannot add price display: DoyenIndicatorManager is not initialized");
                                    throw new InvalidOperationException(
                                        $"{nameof(AppController.Instance.DoyenIndicatorManager)} is not initialized."
                                    );
                                }
                                if (AppController.Instance.DoyenIndicatorManager.IndicatorClient == null)
                                {
                                    _logger.Error("Cannot add price display: IndicatorClient is not initialized");
                                    throw new InvalidOperationException(
                                        $"{nameof(AppController.Instance.DoyenIndicatorManager.IndicatorClient)} is not initialized."
                                    );
                                }
                                string inputId = Guid.NewGuid().ToString();
                                var response =
                                    await AppController.Instance.DoyenIndicatorManager.IndicatorClient.InitializeIndicatorAsync(
                                        inputId,
                                        symbol,
                                        "PriceDisplay"
                                    );
                                if (response != null)
                                {
                                    await StartIndicator(
                                        response.Id,
                                        AddActiveIndicator("PriceDisplay", response.Id),
                                        response.OptionsJsonDataRequest
                                    );
                                    _logger.Debug("Added PriceDisplay indicator for symbol {Symbol}", symbol);
                                }
                            }

                            thisExchange.CandlestickUpdateEvent += ExchangeClient_SingleExchange_CandlestickUpdateEvent;
                        }
                    }
                    else
                    {
                        thisExchange.CandlestickUpdateEvent += ExchangeClient_SingleExchange_CandlestickUpdateEvent;
                    }

                    if (ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay)
                    {
                        await ResetIndicatorChartRange(TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe), false);
                    }
                    else
                    {
                        ResetRawDataChartRange(
                            TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe),
                            SelectedExchange
                        );
                    }
                    await SubscribeByTimeframe(thisExchange);
                }

                _isSubscribing = false;
                _logger.Information(
                    "Successfully subscribed to symbol {Symbol} on exchange {Exchange} with timeframe {Timeframe}",
                    symbol,
                    SelectedExchange,
                    SelectedTimeframe
                );
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to subscribe to symbol {Symbol}: {ErrorMessage}", symbol, ex.Message);
                _isSubscribing = false;
                throw;
            }
            finally
            {
                _updateLock.Release();
            }

            if (!_activeIndicatorIdsToScriptNameTable.ContainsValue("PriceDisplay"))
            {
                _ = Task.Factory.StartNew(async () =>
                {
                    await Task.Delay(1000);
                    await ResetIndicatorChartRange(TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe));
                });
            }
        }

        private async void _candlestickMaster_RequestReloadHistoricalCandlesEvent(
            string symbol,
            CECandlestickTimeFrame timeframe
        )
        {
            await ResubscribeAsync();
        }

        private string AddActiveIndicator(string indicatorName, string indicatorId)
        {
            bool added = false;
            int iterations = 1;
            string indicatorNameOriginal = indicatorName;
            do
            {
                if (!_activeIndicatorsIdsToNameTable.ContainsValue(indicatorName))
                {
                    _activeIndicatorsIdsToNameTable[indicatorId] = indicatorName;
                    _activeIndicatorIdsToScriptNameTable[indicatorId] = indicatorNameOriginal;
                    return indicatorName;
                }
                else
                {
                    indicatorName = $"{indicatorNameOriginal}{iterations++}";
                }
            } while (added == false);

            _logger.Error(
                "Failed to add active indicator {IndicatorName} after multiple attempts",
                indicatorNameOriginal
            );
            throw new Exception($"Failed to add active indicator {indicatorName} after multiple attempts.");
        }

        private void _symbolSettings_SymbolSettingsChanged(SymbolSettings settings)
        {
            _logger.Debug("Symbol settings changed for {Symbol}", settings.Symbol);
            // Might be useful later for handling symbol settings changes
        }

        internal async Task UnsubscribeSymbolAsync()
        {
            if (_symbol == null)
            {
                _logger.Error("Cannot unsubscribe: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
            }

            _logger.Information("Unsubscribing from symbol: {Symbol}", _symbol);

            if (_candlestickMaster != null)
            {
                _candlestickMaster.RequestReloadHistoricalCandlesEvent -=
                    _candlestickMaster_RequestReloadHistoricalCandlesEvent;
                _candlestickMaster.CandlestickUpdateEvent -= ExchangeClient_AveragedExchange_CandlestickUpdateEvent;
                _candlestickMaster.CandlestickUpdateEvent -= ExchangeClient_SingleExchange_CandlestickUpdateEvent;
            }

            var validExchanges = AccountsController
                .Instance.DoyenExchangesByType.Where(t =>
                    _symbolSettings!.IncludedExchanges!.Contains(CEExchangeType.All)
                    || _symbolSettings.IncludedExchanges.Contains(t.Key)
                )
                .ToDictionary();
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.ExchangeClient != null && validExchanges.ContainsKey(account.Exchange))
                {
                    if (
                        account.ExchangeClient.PublicWebSocket != null
                        && account.ExchangeClient.PublicWebSocket.State == Websockets.CEWebSocketState.Connected
                    )
                    {
                        await UnsubscribeByTimeframe(account.ExchangeClient);
                    }
                }
            }
            foreach (var indicator in _activeIndicatorIdsToScriptNameTable.Keys)
            {
                if (_indicatorCharts.TryGetValue(indicator, out var chart) && chart != null)
                {
                    await RemoveIndicatorAsync(indicator);
                }
            }
            _candlestickPlotTable.Clear();
            AvaPlot.Plot.Clear();
            AvaPlot.Refresh();
        }

        private void AddExchangeIfMissing(CECandlestick candle)
        {
            if (!_exchangesInternal.Contains(candle.Exchange))
            {
                _exchangesInternal.Add(candle.Exchange);
                if (Exchanges == null)
                {
                    _logger.Error("Cannot add exchange: Exchanges collection is not initialized");
                    throw new InvalidOperationException($"{nameof(Exchanges)} Exchanges is not initialized.");
                }
                Exchanges.Add(candle.Exchange);
                _logger.Debug("Added exchange {Exchange} to collection", candle.Exchange);
            }
        }

        [RelayCommand]
        private async Task ToggleAutoScroll()
        {
            IsAutoScrollEnabled = !IsAutoScrollEnabled;
            AutoScrollIcon = IsAutoScrollEnabled ? "CheckboxMarkedCircle" : "CheckboxBlankCircleOutline";
            _logger.Information("Auto-scroll set to {AutoScrollEnabled}", IsAutoScrollEnabled);
            if (IsAutoScrollEnabled)
            {
                await ResetIndicatorChartRange(TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe));
            }
        }

        [RelayCommand]
        private async Task AddIndicator()
        {
            if (SelectedIndicator != null)
            {
                _logger.Information(
                    "Adding indicator: {IndicatorName} for symbol {Symbol}",
                    SelectedIndicator,
                    _symbol
                );

                if (AppController.Instance.DoyenIndicatorManager == null)
                {
                    _logger.Error("Cannot add indicator: DoyenIndicatorManager is not initialized");
                    throw new InvalidOperationException(
                        $"{nameof(AppController.Instance.DoyenIndicatorManager)} is not initialized."
                    );
                }
                if (AppController.Instance.DoyenIndicatorManager.IndicatorClient == null)
                {
                    _logger.Error("Cannot add indicator: IndicatorClient is not initialized");
                    throw new InvalidOperationException(
                        $"{nameof(AppController.Instance.DoyenIndicatorManager.IndicatorClient)} is not initialized."
                    );
                }
                if (_symbol == null)
                {
                    _logger.Error("Cannot add indicator: Symbol is not initialized");
                    throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
                }

                var response =
                    await AppController.Instance.DoyenIndicatorManager!.IndicatorClient!.InitializeIndicatorAsync(
                        Guid.NewGuid().ToString(),
                        _symbol,
                        SelectedIndicator
                    );
                if (response != null && response.Success)
                {
                    var scriptSettingsViewer = new ScriptSettingsViewModel(response.OptionsJsonDataRequest);
                    AppController
                        .Instance.DialogManager.CreateDialog()
                        .WithContent(scriptSettingsViewer)
                        .WithActionButton(
                            "Start",
                            async _ =>
                            {
                                // Save indicator configuration when adding
                                scriptSettingsViewer.SaveCommand.Execute(null);
                                string name = AddActiveIndicator(SelectedIndicator, response.Id);
                                SaveIndicatorConfiguration(name, scriptSettingsViewer.Json);
                                await StartIndicator(response.Id, name, scriptSettingsViewer.Json);
                                _logger.Information("Indicator started successfully: {IndicatorName}", name);
                                IndicatorAddedEvent?.Invoke(name, response.Id);
                            },
                            true,
                            "Flat"
                        )
                        .WithActionButton("Close", _ => { }, true, "Primary")
                        .Dismiss()
                        .ByClickingBackground()
                        .TryShow();
                }
                else
                {
                    _logger.Error("Failed to initialize indicator: {IndicatorName}", SelectedIndicator);
                }
            }
        }

        private async Task StartIndicator(string id, string name, string options)
        {
            _logger.Debug("Starting indicator: {IndicatorId} ({IndicatorName})", id, name);

            if (AppController.Instance.DoyenIndicatorManager == null)
            {
                _logger.Error("Cannot start indicator: DoyenIndicatorManager is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager)} is not initialized."
                );
            }
            if (AppController.Instance.DoyenIndicatorManager.IndicatorClient == null)
            {
                _logger.Error("Cannot start indicator: IndicatorClient is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager.IndicatorClient)} is not initialized."
                );
            }
            if (_symbol == null)
            {
                _logger.Error("Cannot start indicator: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
            }

            List<CECandlestick>? historicalDataCEArray = null;
            if (SelectedExchange == CEExchangeType.All)
            {
                historicalDataCEArray = _candlestickMaster!.GetAveragedCandlesticks();
            }
            else
            {
                Models.DoyenExchange? thisExchange = AccountsController.Instance.GetExchange(
                    SelectedExchange.ToString()
                );
                if (thisExchange == null)
                {
                    _logger.Error("Cannot start indicator: Exchange {Exchange} not found", SelectedExchange);
                    throw new Exception($"No exchange found with name {SelectedExchange}");
                }
                int timePeriodSeconds = TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe);
                historicalDataCEArray = await thisExchange.GetHistoricalCandlesticksListAsync(
                    _symbol,
                    timePeriodSeconds
                );
            }

            var historicalDataArray = historicalDataCEArray
                .Select(t => new DoyenCandlestick()
                {
                    Open = (double)t.Open,
                    High = (double)t.High,
                    Low = (double)t.Low,
                    Close = (double)t.Close,
                    TimeStart = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(t.StartTime),
                    TimeEnd = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(t.EndTime),
                    Exchange = AppController.Instance.DoyenIndicatorManager.GetExchangeFromCex(SelectedExchange),
                    Timestamp = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(t.ReceivedTimestamp),
                    Timeframe = Doyen.Scripting.Converters.CeTimeframesByEnum[SelectedTimeframe],
                })
                .ToArray();

            var start = await AppController.Instance.DoyenIndicatorManager.IndicatorClient.StartIndicatorAsync(
                id,
                historicalDataArray,
                options
            );
            if (!start.Success)
            {
                _logger.Error("Failed to start indicator: {IndicatorName} - {Reason}", name, start.Reason);
                throw new Exception($"Failed to start Indicator script {name}");
            }

            if (!_indicatorCharts.TryGetValue(id, out var chart) || chart == null)
            {
                if (start.HistoricalData != null && start.HistoricalData.Any())
                {
                    switch (start.HistoricalData.First().Type)
                    {
                        case IndicatorMessageType.MessageCandlestick:
                            chart = new CandlestickChart(
                                AvaPlot,
                                SelectedExchange,
                                start.HistoricalData.ToDictionary(t => t.StartTimestamp.Seconds)
                            );
                            break;
                        case IndicatorMessageType.MessageLine:
                            chart = new LineSegmentChart(
                                AvaPlot,
                                SelectedExchange,
                                start.HistoricalData.ToDictionary(t => t.StartTimestamp.Seconds)
                            );
                            break;
                        case IndicatorMessageType.MessageBar:
                            chart = new BarChart(
                                AvaPlot,
                                SelectedExchange,
                                start.HistoricalData.ToDictionary(t => t.StartTimestamp.Seconds)
                            );
                            break;
                    }
                }
                _indicatorCharts.Add(id, chart);
            }
            if (chart == null)
            {
                _logger.Error("Chart is null after indicator initialization for {IndicatorId}", id);
                throw new InvalidOperationException("Chart cannot be null after initialization.");
            }
            chart.LoadTimespan(TimeSpan.FromSeconds(TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe)));
            chart.LoadHistorical();
            ActiveIndicatorsControl.AddIndicator(id, name, options);

            _logger.Information("Indicator started successfully: {IndicatorId} ({IndicatorName})", id, name);

            _ = Task.Factory.StartNew(async () =>
            {
                await Task.Delay(500);
                await ResetIndicatorChartRange(TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe));
            });
        }

        private void SaveIndicatorConfiguration(string indicatorName, string options)
        {
            try
            {
                if (_symbol == null)
                    return;

                string symbolFolder = Path.Combine(Paths.IndicatorsConfiguration, _symbol.Replace("-", "_"), Id);
                Directory.CreateDirectory(symbolFolder);

                string filePath = Path.Combine(symbolFolder, $"{indicatorName}.json");
                File.WriteAllText(filePath, options);

                _logger.Debug(
                    "Saved indicator configuration: {IndicatorName} for symbol {Symbol}",
                    indicatorName,
                    _symbol
                );
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Error saving indicator configuration: {IndicatorName} for symbol {Symbol}",
                    indicatorName,
                    _symbol
                );
            }
        }

        private void RemoveIndicatorConfiguration(string indicatorName)
        {
            try
            {
                if (_symbol == null)
                    return;

                string symbolFolder = Path.Combine(Paths.IndicatorsConfiguration, _symbol.Replace("-", "_"), Id);
                string filePath = Path.Combine(symbolFolder, $"{indicatorName}.json");

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    _logger.Debug(
                        "Removed indicator configuration: {IndicatorName} for symbol {Symbol}",
                        indicatorName,
                        _symbol
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Error removing indicator configuration: {IndicatorName} for symbol {Symbol}",
                    indicatorName,
                    _symbol
                );
            }
        }

        private async Task LoadSavedIndicators()
        {
            try
            {
                if (_symbol == null)
                    return;

                string symbolFolder = Path.Combine(Paths.IndicatorsConfiguration, _symbol.Replace("-", "_"), Id);

                if (!Directory.Exists(symbolFolder))
                {
                    _logger.Debug("No saved indicators folder found for symbol: {Symbol}", _symbol);
                    return;
                }

                var indicatorFiles = Directory.GetFiles(symbolFolder, "*.json");
                _logger.Information(
                    "Loading {IndicatorCount} saved indicators for symbol {Symbol} chart {chartId}",
                    indicatorFiles.Length,
                    _symbol,
                    Id
                );

                foreach (var filePath in indicatorFiles)
                {
                    try
                    {
                        string indicatorName = Path.GetFileNameWithoutExtension(filePath);
                        string scriptName = Regex.Replace(indicatorName, "\\d+", "");
                        string options = File.ReadAllText(filePath);

                        // Check if this indicator exists in available indicators
                        if (!Indicators.Contains(scriptName))
                        {
                            _logger.Warning(
                                "Indicator {ScriptName} not found in available indicators, skipping",
                                scriptName
                            );
                            continue;
                        }

                        string id = Guid.NewGuid().ToString();

                        var response =
                            await AppController.Instance.DoyenIndicatorManager!.IndicatorClient!.InitializeIndicatorAsync(
                                id,
                                _symbol,
                                scriptName
                            );

                        if (response != null && response.Success)
                        {
                            await StartIndicator(response.Id, indicatorName, options);
                            AddActiveIndicator(indicatorName, id);
                            _logger.Debug(
                                "Loaded saved indicator: {ScriptName} for symbol {Symbol}",
                                scriptName,
                                _symbol
                            );
                        }
                        else
                        {
                            _logger.Warning(
                                "Failed to initialize saved indicator {ScriptName}: {Reason}",
                                scriptName,
                                response?.Reason
                            );
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, "Error loading indicator from file: {FilePath}", filePath);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error loading saved indicators for symbol: {Symbol}", _symbol);
            }
        }

        private async void ExchangeClient_AveragedExchange_CandlestickUpdateEvent(CECandlestick candle)
        {
            if (AvaPlot == null)
            {
                _logger.Error("Cannot update candlestick: AvaPlot is not initialized");
                throw new InvalidOperationException($"{nameof(AvaPlot)} AvaPlot is not initialized.");
            }
            if (AvaPlot.Plot == null)
            {
                _logger.Error("Cannot update candlestick: AvaPlot.Plot is not initialized");
                throw new InvalidOperationException($"{nameof(CandlestickPlot)} AvaPlot.Plot is not initialized.");
            }
            if (_candlestickMaster == null)
            {
                _logger.Error("Cannot update candlestick: CandlestickMaster is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(_candlestickMaster)} CandlestickMaster is not initialized."
                );
            }

            if (candle.Symbol == _symbol)
            {
                await _updateLock.WaitAsync();
                try
                {
                    if (candle.Timeframe != SelectedTimeframe)
                    {
                        return;
                    }
                    CECandlestick averagedCandle = _candlestickMaster.GetAveragedCandlestick(candle.StartTime);
                    AddExchangeIfMissing(candle);
                    if (ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay)
                    {
                        await UpdatePlotsFromCandlestick(averagedCandle);
                    }
                    else
                    {
                        lock (AvaPlot.Plot.Sync)
                        {
                            bool scrollAfter = false;                            
                            if (
                                _candlestickPlotTable.Any()
                                && AvaPlot.Plot.PlottableList.Any()
                                && _candlestickPlotTable.TryGetValue(candle.StartTime, out CandlestickPlot? plot)
                                && plot != null
                            )
                            {
                                AvaPlot.Plot.Remove(plot);
                                _candlestickPlotTable.Remove(candle.StartTime);
                            }
                            else
                            {                                
                                if (IsAutoScrollEnabled)
                                {
                                    scrollAfter = true;
                                }
                            }
                            
                            if (averagedCandle == null)
                            {
                                _logger.Error(
                                    "Averaged candle is null for {Symbol} at {StartTime}",
                                    candle.Symbol,
                                    candle.StartTime
                                );
                                throw new InvalidOperationException($"{nameof(averagedCandle)} cannot be null.");
                            }
                            OHLC datapoint = new ScottPlot.OHLC()
                            {
                                Open = (double)averagedCandle.Open,
                                High = (double)averagedCandle.High,
                                Low = (double)averagedCandle.Low,
                                Close = (double)averagedCandle.Close,
                                DateTime = averagedCandle.StartTime.DateTime,
                                TimeSpan = (averagedCandle.EndTime - averagedCandle.StartTime),
                            };
                            plot = AvaPlot.Plot.Add.Candlestick(new OHLC[1] { datapoint });
                            _candlestickPlotTable.Add(candle.StartTime, plot);
                            
                            if (scrollAfter)
                            {
                                ResetRawDataChartRange(
                                    TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe),
                                    SelectedExchange
                                );
                            }
                            AvaPlot.Refresh();
                        }
                    }
                }
                finally
                {
                    if (!_isDisposed)
                    {
                        _updateLock.Release();
                    }
                }
            }
        }

        private async void ExchangeClient_SingleExchange_CandlestickUpdateEvent(CECandlestick candle)
        {
            if (AvaPlot == null)
            {
                _logger.Error("Cannot update single exchange candlestick: AvaPlot is not initialized");
                throw new InvalidOperationException($"{nameof(AvaPlot)} AvaPlot is not initialized.");
            }
            if (AvaPlot.Plot == null)
            {
                _logger.Error("Cannot update single exchange candlestick: AvaPlot.Plot is not initialized");
                throw new InvalidOperationException($"{nameof(CandlestickPlot)} AvaPlot.Plot is not initialized.");
            }

            if (candle.Symbol == _symbol && candle.Exchange == SelectedExchange)
            {
                await _updateLock.WaitAsync();
                try
                {
                    if (candle.Timeframe != SelectedTimeframe || candle.Exchange != SelectedExchange)
                    {
                        return;
                    }
                    AddExchangeIfMissing(candle);
                    if (ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay)
                    {
                        await UpdatePlotsFromCandlestick(candle);
                    }
                    else
                    {
                        lock (AvaPlot.Plot.Sync)
                        {
                            if (_candlestickPlotTable.TryGetValue(candle.StartTime, out CandlestickPlot? plot))
                            {
                                AvaPlot.Plot.Remove(plot);
                                _candlestickPlotTable.Remove(candle.StartTime);
                            }
                            plot = AvaPlot.Plot.Add.Candlestick(
                                new OHLC[1]
                                {
                                    new ScottPlot.OHLC()
                                    {
                                        Open = (double)candle.Open,
                                        High = (double)candle.High,
                                        Low = (double)candle.Low,
                                        Close = (double)candle.Close,
                                        DateTime = candle.StartTime.DateTime,
                                        TimeSpan = (candle.EndTime - candle.StartTime),
                                    },
                                }
                            );
                            _candlestickPlotTable.Add(candle.StartTime, plot);
                            AvaPlot.Refresh();
                        }
                    }
                }
                finally
                {
                    if (!_isDisposed)
                    {
                        _updateLock.Release();
                    }
                }
            }
        }

        private async Task UpdatePlotsFromCandlestick(CECandlestick candle)
        {
            if (candle.Symbol == null)
            {
                _logger.Error("Cannot update plots: candle symbol is null");
                throw new InvalidOperationException($"{nameof(candle.Symbol)} cannot be null.");
            }
            if (AppController.Instance.DoyenIndicatorManager == null)
            {
                _logger.Error("Cannot update plots: DoyenIndicatorManager is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager)} is not initialized."
                );
            }
            if (AppController.Instance.DoyenIndicatorManager.IndicatorClient == null)
            {
                _logger.Error("Cannot update plots: IndicatorClient is not initialized");
                throw new InvalidOperationException(
                    $"{nameof(AppController.Instance.DoyenIndicatorManager.IndicatorClient)} is not initialized."
                );
            }

            DataMessage[0].Open = (double)candle.Open;
            DataMessage[0].High = (double)candle.High;
            DataMessage[0].Low = (double)candle.Low;
            DataMessage[0].Close = (double)candle.Close;
            DataMessage[0].TimeStart = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(candle.StartTime);
            DataMessage[0].TimeEnd = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(
                candle.EndTime
            );
            DataMessage[0].Exchange = AppController.Instance.DoyenIndicatorManager.GetExchangeFromCex(candle.Exchange);
            DataMessage[0].Timestamp = Google.Protobuf.WellKnownTypes.Timestamp.FromDateTimeOffset(DateTimeOffset.Now);
            DataMessage[0].Timeframe = AppController.Instance.DoyenIndicatorManager.GetTimeframeFromCex(
                candle.Timeframe
            );
            DataMessage[0].Symbol = candle.Symbol;
            DataMessage[0].VolumeBase = (double)candle.BaseVolume;
            DataMessage[0].VolumeQuote = (double)candle.QuoteVolume;
            var plotData = await AppController.Instance.DoyenIndicatorManager.IndicatorClient.ProcessDataAsync(
                candle.Symbol,
                candle.StartTime.ToUnixTimeMilliseconds(),
                DataMessage
            );
            foreach (var indicator in _indicatorCharts)
            {
                if (indicator.Value == null)
                    continue;
                foreach (var data in plotData)
                {
                    if (data.Id == indicator.Key && data.Type == indicator.Value.MessageType)
                    {
                        // New plot segment && autoscroll
                        if (indicator.Value.Update(data) && IsAutoScrollEnabled)
                        {
                            await ResetIndicatorChartRange(
                                TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe),
                                false
                            );
                        }
                    }
                }
            }
        }

        private async Task GetHistoricalDataByTimeframe(Models.DoyenExchange exchange)
        {
            if (_symbol == null)
            {
                _logger.Error("Cannot get historical data: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
            }

            int timeFrameSeconds = TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe);
            try
            {
                _logger.Debug(
                    "Getting historical data for {Symbol} on {Exchange} with timeframe {TimeframeSeconds}s",
                    _symbol,
                    exchange.Configuration.Exchange,
                    timeFrameSeconds
                );

                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1)))
                {
                    await exchange.GetHistoricalCandlesticksAsEventsAsync(_symbol, timeFrameSeconds);
                }
            }
            catch (TaskCanceledException)
            {
                _logger.Debug(
                    "Historical data request cancelled due to timeout for {Symbol} on {Exchange}",
                    _symbol,
                    exchange.Configuration.Exchange
                );
            }
            catch (OperationCanceledException)
            {
                _logger.Debug(
                    "Historical data request operation cancelled for {Symbol} on {Exchange}",
                    _symbol,
                    exchange.Configuration.Exchange
                );
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Error getting historical data for {Symbol} on {Exchange}: {ErrorMessage}",
                    _symbol,
                    exchange.Configuration.Exchange,
                    ex.Message
                );
                throw;
            }
        }

        private async Task SubscribeByTimeframe(Models.DoyenExchange exchange)
        {
            if (_symbol == null)
            {
                _logger.Error("Cannot subscribe by timeframe: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
            }

            int timeFrameSeconds = TimeframeHelper.GetTimeFrameSeconds(SelectedTimeframe);
            _logger.Debug(
                "Subscribing to candlesticks for {Symbol} on {Exchange} with timeframe {TimeframeSeconds}s",
                _symbol,
                exchange.Configuration.Exchange,
                timeFrameSeconds
            );
            await exchange.SubscribeCandlesAsync(_symbol, timeFrameSeconds);
        }

        private async Task UnsubscribeByTimeframe(Models.DoyenExchange exchange)
        {
            if (_symbol == null)
            {
                _logger.Error("Cannot unsubscribe by timeframe: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
            }

            switch (SelectedTimeframe)
            {
                case CECandlestickTimeFrame.OneMinute:
                    await exchange.UnsubscribeCandlesAsync(_symbol, 60);
                    break;
                case CECandlestickTimeFrame.FiveMinutes:
                    await exchange.UnsubscribeCandlesAsync(_symbol, 300);
                    break;
                case CECandlestickTimeFrame.FifteenMinutes:
                    await exchange.UnsubscribeCandlesAsync(_symbol, 900);
                    break;
                case CECandlestickTimeFrame.OneHour:
                    await exchange.UnsubscribeCandlesAsync(_symbol, 3600);
                    break;
                case CECandlestickTimeFrame.FourHours:
                    await exchange.UnsubscribeCandlesAsync(_symbol, 14400);
                    break;
                case CECandlestickTimeFrame.OneDay:
                    await exchange.UnsubscribeCandlesAsync(_symbol, 86400);
                    break;
            }
            _logger.Debug(
                "Unsubscribed from candlesticks for {Symbol} on {Exchange} with timeframe {Timeframe}",
                _symbol,
                exchange.Configuration.Exchange,
                SelectedTimeframe
            );
        }

        private async Task ResetIndicatorChartRange(double seconds, bool lockUpdate = true)
        {
            if (lockUpdate)
            {
                await _updateLock.WaitAsync();
            }
            try
            {
                DateTime now = DateTime.UtcNow.AddSeconds(seconds) - _utcOffset;
                DateTime start = now.AddMinutes(-(seconds / 60d) * 60);

                double low = double.MaxValue;
                double high = double.MinValue;

                double startTime = 0d;
                double endTime = 0d;

                foreach (var chart in _indicatorCharts.Values)
                {
                    if (chart == null)
                        continue;
                    var visibleYRange = chart.GetVisibleYRange(seconds, start, now);
                    var visibleXRange = chart.GetVisibleXRange(start, now);
                    startTime = visibleXRange.start;
                    endTime = visibleXRange.end;
                    if (visibleYRange.low < low)
                    {
                        low = visibleYRange.low;
                    }
                    if (visibleYRange.high > high)
                    {
                        high = visibleYRange.high;
                    }
                }
                AvaPlot.Plot.Axes.SetLimitsY(low, high);
                AvaPlot.Plot.Axes.SetLimitsX(startTime, endTime);
            }
            finally
            {
                if (!_isDisposed && lockUpdate)
                {
                    _updateLock.Release();
                }
            }
        }

        private void ResetRawDataChartRange(double seconds, CEExchangeType exchange)
        {
            if (_symbol == null)
            {
                _logger.Error("Cannot set initial chart range: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(_symbol)} Symbol is not initialized.");
            }

            DateTime now = DateTime.Now;
            DateTime start = now.AddMinutes(-(seconds / 60d) * 60);
            double scottStart = 0d;
            double scottNow = 0d;

            decimal lowPrice = 0m;
            decimal highPrice = 0m;
            if (_candlestickMaster != null)
            {
                List<CECandlestick> candles = new List<CECandlestick>();
                if (exchange == CEExchangeType.All)
                {
                    candles = _candlestickMaster.GetAveragedCandlesticks();
                }
                else if (
                    _candlestickMaster.CandlesticksByExchangeTable.TryGetValue(
                        exchange,
                        out DoyenMasterCandlestickTable? table
                    )
                )
                {
                    candles = table.Candles.Values.ToList();
                }
                else
                {
                    Log.Information("No candlestick table found for exchange {Exchange}", exchange);
                }
                var relevantCandles = candles.Where(t => t.StartTime >= start).ToList();
                // If there is no recent data then reset the start and end times to the most recent candle
                if (relevantCandles.Any())
                {
                    now = relevantCandles.Max(t => t.EndTime.DateTime);
                    start = now.AddMinutes(-(seconds / 60d) * 60);
                    lowPrice = relevantCandles.Min(t => t.Low);
                    highPrice = relevantCandles.Max(t => t.High);
                }
            }
            else
            {
                if (exchange == CEExchangeType.All)
                {
                    foreach (var account in AccountsController.Instance.LoadedAccounts())
                    {
                        var exchangeClient = AccountsController.Instance.GetAccount(account)?.ExchangeClient;
                        if (
                            exchangeClient != null
                            && exchangeClient.SymbolQuotesTable.TryGetValue(_symbol, out CEQuote? quote)
                        )
                        {
                            decimal price = (quote.Ask + quote.Bid) / 2m;
                            lowPrice = price * 0.95m;
                            highPrice = price * 1.05m;
                        }
                    }
                }
                else
                {
                    var exchangeClient = AccountsController.Instance.GetExchange(exchange.ToString());
                    if (
                        exchangeClient != null
                        && exchangeClient.SymbolQuotesTable.TryGetValue(_symbol, out CEQuote? quote)
                    )
                    {
                        decimal price = (quote.Ask + quote.Bid) / 2m;
                        lowPrice = price * 0.95m;
                        highPrice = price * 1.05m;
                    }
                }
            }

            foreach (var axis in AvaPlot.Plot.Axes.GetXAxes())
            {
                if (axis is ScottPlot.AxisPanels.DateTimeXAxis dateAxis)
                {
                    List<double> tickVersions = dateAxis!
                        .ConvertToCoordinateSpace(new List<DateTime>() { start, now })
                        .ToList();
                    scottStart = tickVersions[0];
                    scottNow = tickVersions[1];
                }
            }

            AvaPlot.Plot.Axes.SetLimitsX(scottStart, scottNow);
            AvaPlot.Plot.Axes.SetLimitsY((double)(lowPrice), (double)(highPrice));
        }

        public string SaveLayout()
        {
            ChartLayout layout = new ChartLayout() { Id = Id ?? Guid.NewGuid().ToString() };
            layout.Title = Title;
            layout.Symbol = _symbol;
            layout.SelectedTimeframe = SelectedTimeframe;
            layout.SelectedExchange = SelectedExchange;
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string layout)
        {
            _isLoading = true;
            _logger.Debug("Loading chart layout");

            ChartLayout? chartLayout = JsonSerializer.Deserialize<ChartLayout>(layout);
            if (chartLayout == null)
            {
                _logger.Error("Failed to deserialize chart layout");
                throw new InvalidDataException($"{nameof(ChartLayout)} json file could not be deserialized.");
            }
            if (chartLayout.Title != null)
            {
                Title = chartLayout.Title;
            }
            _symbol = chartLayout.Symbol;
            SelectedTimeframe = chartLayout.SelectedTimeframe;
            SelectedExchange = chartLayout.SelectedExchange;
            CurrentLayout = chartLayout;
            _isLoading = false;

            _logger.Information(
                "Chart layout loaded for symbol {Symbol} with exchange {Exchange} and timeframe {Timeframe}",
                _symbol,
                SelectedExchange,
                SelectedTimeframe
            );
        }

        public new void Dispose()
        {
            _logger.Debug("Disposing DoyenChartViewModel");
            _isDisposed = true;

            if (_symbolSettings != null)
            {
                _symbolSettings.SymbolSettingsChanged -= _symbolSettings_SymbolSettingsChanged;
            }
            if (_candlestickMaster != null)
            {
                _candlestickMaster.RequestReloadHistoricalCandlesEvent -=
                    _candlestickMaster_RequestReloadHistoricalCandlesEvent;
                _candlestickMaster.CandlestickUpdateEvent -= ExchangeClient_AveragedExchange_CandlestickUpdateEvent;
                _candlestickMaster.CandlestickUpdateEvent -= ExchangeClient_SingleExchange_CandlestickUpdateEvent;
            }
            if (ActiveIndicatorsControl != null)
            {
                ActiveIndicatorsControl.IndicatorRestarted -= _activeIndicatorsControl_IndicatorRestarted;
                ActiveIndicatorsControl.IndicatorStopped -= _activeIndicatorsControl_IndicatorStopped;
            }
            _updateLock.Dispose();
            OnDisposedEvent?.Invoke();
        }
    }
}
