/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Doyen.Views;
using Serilog;
using SukiUI.Controls;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class DoyenMasterViewModel : FontScalableViewModel, ISerializedLayout, IAsyncDisposable
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenMasterViewModel>();

        internal event SwitchToTabHandler? SwitchToTabEvent;
        internal delegate void SwitchToTabHandler(string tabName);

        internal event ResizeHandler? ResizedEvent;
        internal delegate void ResizeHandler(double width, double height);

        private double _width = 1920;
        private double _height = 1080;

        [ObservableProperty]
        private SukiSideMenuItem? _sideMenuSelection;

        private DoyenLandingPageViewModel? _landingPageModel { get; set; }
        private AccountViewModel? _accountModel { get; set; }
        private MasterTraderViewModel? _masterTraderModel { get; set; }
#if !(FREE || DEBUG_FREE)
        private AlgorithmManagerViewModel? _algorithmManagerModel { get; set; }
#endif
        private BacktestManagerViewModel? _backtestManagerModel { get; set; }
        private SettingsViewModel? _settingsModel { get; set; }
        private AccountActivityTrayViewModel? _activityTrayModel { get; set; }

        [ObservableProperty]
        private object? _selectedView = null;

        [ObservableProperty]
        private object? _activityTray = null;

        // Properties for UI visibility
        public bool IsAlgorithmsVisible =>
#if FREE || DEBUG_FREE
            false;
#else
            true;
#endif
        public bool IsNewsVisible =>
#if FREE || DEBUG_FREE
            false;
#else
            true;
#endif

        public DoyenMasterViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            _logger.Debug("Initializing DoyenMasterViewModel");
            LayoutsController.Instance.AddControl(nameof(MainWindowLayout), this);
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SideMenuSelection))
            {
                _logger.Debug("Side menu selection changed to: {MenuHeader}", SideMenuSelection?.Header);

                switch (SideMenuSelection!.Header)
                {
                    case "Home":
                        SwitchToHomeTab();
                        break;
                    case "Account":
                        SwitchToAccountTab();
                        break;
                    case "Trade":
                        SwitchToTraderTab();
                        break;
                    case "Algorithms":
                        SwitchToAlgorithmsTab();
                        break;
                    case "Backtesting":
                        SwitchToBacktestingTab();
                        break;
                    case "Settings":
                        SwitchToSettingsTab();
                        break;
                }
            }
            base.OnPropertyChanged(e);
        }

        internal void SwitchToHomeTab()
        {
            _logger.Debug("Switching to Home tab");
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.Home);
            SelectedView =
                _landingPageModel ?? throw new InvalidOperationException("LandingPageModel is not initialized.");
        }

        internal void SwitchToAccountTab()
        {
            _logger.Debug("Switching to Account tab");
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.Account);
            SelectedView = _accountModel ?? throw new InvalidOperationException("AccountModel is not initialized.");
        }

        internal void SwitchToTraderTab()
        {
            _logger.Debug("Switching to Trader tab");
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.Trading);
            SelectedView =
                _masterTraderModel ?? throw new InvalidOperationException("MasterTraderModel is not initialized.");
        }

        internal void SwitchToAlgorithmsTab()
        {
#if !(FREE || DEBUG_FREE)
            _logger.Debug("Switching to Algorithms tab");
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.Algorithms);
            SelectedView =
                _algorithmManagerModel
                ?? throw new InvalidOperationException("AlgorithmManagerModel is not initialized.");
#else
            _logger.Warning("Algorithms tab access denied: feature not available");
            NotificationController.Instance.Show(
                "Feature Unavailable",
                "Algorithms feature is not available in this build or your subscription.",
                Avalonia.Controls.Notifications.NotificationType.Warning
            );
            return;
#endif
        }

        internal void SwitchToBacktestingTab()
        {
            _logger.Debug("Switching to Backtesting tab");
            SelectedView = _backtestManagerModel
                ?? throw new InvalidOperationException("BacktestManagerModel is not initialized.");
        }

        internal void SwitchToSettingsTab()
        {
            _logger.Debug("Switching to Settings tab");
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.Settings);
            SelectedView = _settingsModel ?? throw new InvalidOperationException("SettingsModel is not initialized.");
        }

        public DoyenLayout? CurrentLayout { get; set; }

        internal RelayCommand GetCommand(GlobalHotkeyCommandType command)
        {
            _logger.Debug("Getting command for hotkey: {Command}", command);

            return command switch
            {
                GlobalHotkeyCommandType.SwitchToAccountTab => new RelayCommand(() =>
                {
                    SwitchToTabEvent?.Invoke("Account");
                }),
                GlobalHotkeyCommandType.SwitchToTradingTab => new RelayCommand(() =>
                {
                    SwitchToTabEvent?.Invoke("Trade");
                }),
                GlobalHotkeyCommandType.SwitchToAlgorithmsTab => new RelayCommand(() =>
                {
                    SwitchToTabEvent?.Invoke("Algorithms");
                }),
                GlobalHotkeyCommandType.SwitchToSettingsTab => new RelayCommand(() =>
                {
                    SwitchToTabEvent?.Invoke("Settings");
                }),
                GlobalHotkeyCommandType.SwitchToOpenOrdersTab => new RelayCommand(() =>
                {
                    if (_activityTrayModel == null)
                    {
                        _logger.Error("Cannot switch to open orders tab: Activity tray view model is not initialized");
                        throw new InvalidOperationException("Activity tray view model is not initialized.");
                    }
                    _activityTrayModel?.SwitchToOpenOrdersTab();
                }),
                GlobalHotkeyCommandType.SwitchToOrderHistoryTab => new RelayCommand(() =>
                {
                    if (_activityTrayModel == null)
                    {
                        _logger.Error(
                            "Cannot switch to order history tab: Activity tray view model is not initialized"
                        );
                        throw new InvalidOperationException("Activity tray view model is not initialized.");
                    }
                    _activityTrayModel?.SwitchToOrderHistoryTab();
                }),
                GlobalHotkeyCommandType.SwitchToTradeHistoryTab => new RelayCommand(() =>
                {
                    if (_activityTrayModel == null)
                    {
                        _logger.Error(
                            "Cannot switch to trade history tab: Activity tray view model is not initialized"
                        );
                        throw new InvalidOperationException("Activity tray view model is not initialized.");
                    }
                    _activityTrayModel?.SwitchToTradeHistoryTab();
                }),
#if !(FREE || DEBUG_FREE)
                GlobalHotkeyCommandType.SwitchToNewsTab => new RelayCommand(() =>
                {
                    if (_activityTrayModel == null)
                    {
                        _logger.Error("Cannot switch to news tab: Activity tray view model is not initialized");
                        throw new InvalidOperationException("Activity tray view model is not initialized.");
                    }
                    _activityTrayModel?.SwitchToNewsTab();
                }),
#endif
                _ => new RelayCommand(() =>
                {
                    _logger.Warning("Command {Command} not implemented", command);
                    Trace.WriteLine($"Command {command} not implemented.");
                }),
            };
        }

        internal void Resized(double width, double height)
        {
            _width = width;
            _height = height;
        }

        internal double GetWidth() => _width;

        internal double GetHeight() => _height;

        public void LoadLayout(string layout)
        {
            _logger.Debug("Loading main window layout");

            MainWindowLayout? mainWindowLayout = JsonSerializer.Deserialize<MainWindowLayout>(layout);
            if (mainWindowLayout == null)
            {
                _logger.Error("Failed to deserialize MainWindowLayout");
                throw new InvalidDataException($"{nameof(MainWindowLayout)} json file could not be deserialized.");
            }

            if (MainWindow.Instance == null)
            {
                _logger.Error("Cannot load layout: MainWindow instance is null");
                throw new InvalidDataException($"{nameof(MainWindow)} cannot be null.");
            }

            if (MainWindow.Instance.MainViewModel == null)
            {
                _logger.Error("Cannot load layout: MainViewModel instance is null");
                throw new InvalidDataException($"{nameof(MainWindow.MainViewModel)} cannot be null.");
            }

            MainWindow.Instance.Position = new PixelPoint(mainWindowLayout.X, mainWindowLayout.Y);
            CurrentLayout = mainWindowLayout;
            _width = mainWindowLayout.Width;
            _height = mainWindowLayout.Height;
            ResizedEvent?.Invoke(mainWindowLayout.Width, mainWindowLayout.Height);

            _logger.Information(
                "Main window layout loaded: {Width}x{Height} at ({X},{Y})",
                mainWindowLayout.Width,
                mainWindowLayout.Height,
                mainWindowLayout.X,
                mainWindowLayout.Y
            );
        }

        public string SaveLayout()
        {
            _logger.Debug("Saving main window layout");

            if (MainWindow.Instance == null)
            {
                _logger.Error("Cannot save layout: MainWindow instance is null");
                throw new InvalidDataException($"{nameof(MainWindow)} cannot be null.");
            }

            if (MainWindow.Instance.MainViewModel == null)
            {
                _logger.Error("Cannot save layout: MainViewModel instance is null");
                throw new InvalidDataException($"{nameof(MainWindow.MainViewModel)} cannot be null.");
            }

            MainWindowLayout mainWindowLayout = new MainWindowLayout
            {
                Width = _width,
                Height = _height,
                X = MainWindow.Instance.Position.X,
                Y = MainWindow.Instance.Position.Y,
            };
            string json = JsonSerializer.Serialize(mainWindowLayout);
            CurrentLayout = mainWindowLayout;

            _logger.Information(
                "Main window layout saved: {Width}x{Height} at ({X},{Y})",
                mainWindowLayout.Width,
                mainWindowLayout.Height,
                mainWindowLayout.X,
                mainWindowLayout.Y
            );

            return json;
        }

        internal async Task Initialize()
        {
            _logger.Information("Initializing DoyenMasterViewModel components");

            _landingPageModel = new DoyenLandingPageViewModel();
            _accountModel = new AccountViewModel();
            _masterTraderModel = new MasterTraderViewModel();

#if !(FREE || DEBUG_FREE)
            _algorithmManagerModel = new AlgorithmManagerViewModel();
            _logger.Debug("Algorithm manager initialized");
            await _algorithmManagerModel.LoadAlgorithms();
            _logger.Debug("Algorithm manager algorithms loaded");
#else
            await Task.CompletedTask;
#endif

            _backtestManagerModel = new BacktestManagerViewModel();
            _logger.Debug("Backtest manager initialized");

            _settingsModel = new SettingsViewModel();
            _activityTrayModel = new AccountActivityTrayViewModel();
            SelectedView = _landingPageModel;
            ActivityTray = _activityTrayModel;

            _logger.Information("DoyenMasterViewModel initialization completed");
        }

        public async ValueTask DisposeAsync()
        {
            _logger.Debug("Disposing DoyenMasterViewModel");

            if (_accountModel != null)
            {
                _accountModel.Dispose();
                _accountModel = null;
            }
            if (_masterTraderModel != null)
            {
                await _masterTraderModel.DisposeAsync();
                _masterTraderModel = null;
            }
#if !(FREE || DEBUG_FREE)
            if (_algorithmManagerModel != null)
            {
                _algorithmManagerModel = null;
            }
#endif
            if (_backtestManagerModel != null)
            {
                _backtestManagerModel = null;
            }
            if (_settingsModel != null)
            {
                _settingsModel.Dispose();
                _settingsModel = null;
            }
            if (_activityTrayModel != null)
            {
                _activityTrayModel.Dispose();
                _activityTrayModel = null;
            }

            _logger.Information("DoyenMasterViewModel disposed successfully");
        }
    }
}
