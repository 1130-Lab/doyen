/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Interfaces;
using CrossExchange.Doyen.Scripting.Indicators;
using CrossExchange.WebAPI.Shared;
using Doyen.Interop;
using Serilog;
using SukiUI.Controls;
using SukiUI.Dialogs;
using SukiUI.Toasts;
using System.Security;

#if !(FREE || DEBUG_FREE)
using CrossExchange.Doyen.Scripting.Algorithms;
#endif

namespace CrossExchange.Doyen.Controllers
{
    internal class AppController
    {
        private static readonly ILogger _logger = Log.ForContext<AppController>();
        private static AppController? _instance = new Lazy<AppController>().Value;
        internal static AppController Instance =>
            _instance ?? throw new InvalidOperationException("AppController instance is not initialized.");

        internal string ApplicationName =
#if FREE || DEBUG_FREE
            "Doyen Core"
#else
            "Doyen Premium"
#endif
        ;

        internal bool DumpChecksum = false;

        internal string ApplicationVersion =>
            Assembly.GetExecutingAssembly().GetName().Version!.ToString()
            ?? throw new InvalidOperationException("AppController version is not set.");

        internal readonly CancellationTokenSource AppCancellationTokenSource = new CancellationTokenSource();
        internal bool LoggedIn = false;
        internal bool IsClosing = false;

        // When a user logs in with the command line or from the manager, we populate this field so that the landing page can detect it and log in the user without showing the login page.
        internal SecureString Password = new SecureString();
        internal bool IsPythonInstalled = false;
        internal string SessionId = string.Empty;
        internal ScriptHostManager? ScriptHostManager;
        internal IAlgorithmManager? DoyenAlgorithmManager;
        internal DoyenIndicatorManager? DoyenIndicatorManager;
        internal Dictionary<string, Assembly> LoadedAssemblies = new Dictionary<string, Assembly>();

        internal ISukiToastManager ToastManager
        {
            get
            {
                if (
                    Views.MainWindow.Instance == null
                    || Views.MainWindow.Instance.ViewModel == null
                    || Views.MainWindow.Instance.ViewModel.ToastManager == null
                )
                {
                    _logger.Error("MainWindow or ToastManager is not initialized when accessing ToastManager");
                    throw new InvalidOperationException("MainWindow or ToastManager is not initialized.");
                }
                return Views.MainWindow.Instance.ViewModel.ToastManager;
            }
        }

        internal ISukiDialogManager DialogManager
        {
            get
            {
                if (
                    Views.MainWindow.Instance == null
                    || Views.MainWindow.Instance.ViewModel == null
                    || Views.MainWindow.Instance.ViewModel.DialogManager == null
                )
                {
                    _logger.Error("MainWindow or DialogManager is not initialized when accessing DialogManager");
                    throw new InvalidOperationException("MainWindow or DialogManager is not initialized.");
                }
                return Views.MainWindow.Instance.ViewModel.DialogManager;
            }
        }

        private SukiWindow? _mainWindow;
        internal SukiWindow? MainWindow
        {
            get => _mainWindow;
            set
            {
                _mainWindow = value;
                if (_mainWindow != null)
                {
                    _logger.Information("MainWindow set successfully");
                    _mainWindow.Closed += (s, e) =>
                    {
                        if (Platform == PlatformType.Desktop)
                        {
                            _logger.Information("MainWindow closed, setting to null");
                            MainWindow = null;
                        }
                    };
                    _mainWindow.Resized += _mainWindow_Resized;
                    _windows.Add(_mainWindow);
                }
                else
                {
                    _logger.Warning("MainWindow set to null");
                }
            }
        }

        private List<SukiWindow> _windows = new List<SukiWindow>();

        private PlatformType _platform = PlatformType.Unknown;
        internal PlatformType Platform
        {
            get
            {
                if (_platform == PlatformType.Unknown)
                {
                    if (Avalonia.Controls.Design.IsDesignMode)
                    {
                        _platform = PlatformType.Desktop;
                        _logger.Debug("Platform detected as Desktop (Design Mode)");
                    }
                    else
                    {
                        if (OperatingSystem.IsMacOS() || OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
                        {
                            _platform = PlatformType.Desktop;
                            _logger.Information("Platform detected as Desktop");
                        }
                        else if (OperatingSystem.IsAndroid())
                        {
                            _platform = PlatformType.Android;
                            _logger.Information("Platform detected as Android");
                        }
                        else if (OperatingSystem.IsIOS())
                        {
                            _platform = PlatformType.iOS;
                            _logger.Information("Platform detected as iOS");
                        }
                        else if (OperatingSystem.IsBrowser())
                        {
                            _platform = PlatformType.Web;
                            _logger.Information("Platform detected as Web");
                        }
                        else
                        {
                            _logger.Warning("Platform could not be detected, remaining as Unknown");
                        }
                    }
                }
                return _platform;
            }
        }

        internal required DoyenCommunityApi CommunityApi = new DoyenCommunityApi(
            ConfigurationController.Instance.RoutesConfiguration.BaseApiUrl,
            ConfigurationController.Instance.RoutesConfiguration.BaseApiVersion
        );

        internal async Task InitializeAsync()
        {
            try
            {
                _logger.Information("Starting AppController initialization for platform: {Platform}", Platform);

                switch (Platform)
                {
                    case PlatformType.Desktop:
                        _logger.Debug("Clearing and loading accounts");
                        AccountsController.Instance.ClearAccounts();
                        await AccountsController.Instance.LoadAccountsAsync();

#if !(FREE || DEBUG_FREE)
                        await InitializeAlgorithmsAsync();
#else
                        _logger.Information("Algorithms feature is disabled, using null manager");
                        DoyenAlgorithmManager = new NullAlgorithmManager();
#endif

                        // Initialize Indicators (always enabled for now)
                        _logger.Information("Initializing indicators");
                        InitializeIndicatorsAsync();
                        break;

                    case PlatformType.Android:
                        _logger.Error("Android platform initialization attempted but not implemented");
                        throw new NotImplementedException("Android platform is not yet implemented.");
                    case PlatformType.iOS:
                        _logger.Error("iOS platform initialization attempted but not implemented");
                        throw new NotImplementedException("iOS platform is not yet implemented.");
                    case PlatformType.Web:
                        _logger.Error("Web platform initialization attempted but not implemented");
                        throw new NotImplementedException("Web platform is not yet implemented.");
                    default:
                        _logger.Warning("Unknown platform during initialization: {Platform}", Platform);
                        break;
                }

                _logger.Information("AppController initialization completed successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to initialize AppController");
                throw;
            }
        }

        private async Task InitializeAlgorithmsAsync()
        {
#if !(FREE || DEBUG_FREE)
            try
            {
                if (DoyenAlgorithmManager != null)
                {
                    _logger.Debug("Disposing existing algorithm manager");
                    await DoyenAlgorithmManager.DisposeAsync();
                }

                _logger.Debug("Creating new algorithm manager");
                List<string> ignoreList = new List<string>();

                if (ScriptHostManager != null)
                {
                    _logger.Debug("Disposing existing script host manager");
                    ScriptHostManager.Dispose();
                    ScriptHostManager = null;
                }

                _logger.Debug("Creating script host manager for algorithms");
                ScriptHostManager =
#if DEBUG
                    new ScriptHostManager("ScriptHosts.dev.json");
#else
                    new ScriptHostManager();
#endif

                ScriptHostConfiguration? algorithmConfig =
                    ScriptHostManager.Configuration.ScriptHosts.FirstOrDefault(t =>
                        t.Type == ScriptHostType.Algorithms
                    );
                if (algorithmConfig == null)
                {
                    _logger.Error("Algorithm script host configuration is not set");
                    throw new InvalidOperationException("Algorithm script host configuration is not set.");
                }

                ignoreList = algorithmConfig.IgnoreList ?? new List<string>();

                (string serverAddress, string clientAddress) = GetAlgorithmAddresses(algorithmConfig);

                _logger.Information(
                    "Initializing algorithm manager with server: {ServerAddress}, client: {ClientAddress}",
                    serverAddress,
                    clientAddress
                );

                DoyenAlgorithmManager = new DoyenAlgorithmManager(serverAddress, clientAddress);

                await DoyenAlgorithmManager.Initialize(
                    AccountsController.Instance.DoyenExchangesByType.Values,
                    ignoreList
                );

                // Manager is now confirmed ready — ensure scripts directory exists and is populated.
                Paths.EnsureAlgorithmScriptsCopied();

                _logger.Information("Algorithm manager initialized successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to initialize algorithms");
                throw;
            }
#else
            await Task.CompletedTask;
#endif
        }

#if !(FREE || DEBUG_FREE)
        private (string server, string client) GetAlgorithmAddresses(ScriptHostConfiguration host)
        {
            if (host == null)
            {
                _logger.Error("Script host configuration is null when getting algorithm addresses");
                throw new ArgumentNullException(nameof(host), "Script host configuration cannot be null.");
            }

            var serverAddress = host
                .ProcessStartInfo.Arguments?.FirstOrDefault(t => t.StartsWith("--server"))
                ?.Split(' ')[1];
            if (serverAddress == null)
            {
                _logger.Error("Server address is not set in the script host configuration");
                throw new InvalidOperationException("Server address is not set in the script host configuration.");
            }

            var clientAddress = host
                .ProcessStartInfo.Arguments?.FirstOrDefault(t => t.StartsWith("--client"))
                ?.Split(' ')[1];
            if (clientAddress == null)
            {
                _logger.Error("Client address is not set in the script host configuration");
                throw new InvalidOperationException("Client address is not set in the script host configuration.");
            }

            return ($"http://{serverAddress}", $"http://{clientAddress}");
        }
#endif

        private void InitializeIndicatorsAsync()
        {
            try
            {
                // Initialize script host manager if not already done (for algorithms)
                if (ScriptHostManager == null)
                {
                    _logger.Debug("Creating script host manager for indicators");
                    string configFile =
#if DEBUG || DEBUG_FREE
                        "ScriptHosts.dev.json";
#else
                        "ScriptHosts.json";
#endif
                    ScriptHostManager = new ScriptHostManager(configFile);
                }

                if (DoyenIndicatorManager != null)
                {
                    _logger.Debug("Disposing existing indicator manager");
                    DoyenIndicatorManager.Dispose();
                }

                _logger.Debug("Creating new indicator manager");
                DoyenIndicatorManager = new DoyenIndicatorManager();

                ScriptHostConfiguration? indicatorConfig = ScriptHostManager.Configuration.ScriptHosts.FirstOrDefault(
                    t => t.Type == ScriptHostType.Indicators
                );
                if (indicatorConfig == null)
                {
                    _logger.Error("Indicator script host configuration is not set");
                    throw new InvalidOperationException("Indicator script host configuration is not set.");
                }

                string indicatorAddress = GetIndicatorAddress(indicatorConfig);
                _logger.Information(
                    "Initializing indicator manager with address: {IndicatorAddress}",
                    indicatorAddress
                );

                DoyenIndicatorManager.Initialize(indicatorAddress, indicatorConfig.IgnoreList);
                _logger.Information("Indicator manager initialized successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to initialize indicators");
                throw;
            }
        }

        private string GetIndicatorAddress(ScriptHostConfiguration host)
        {
            if (host == null)
            {
                _logger.Error("Script host configuration is null when getting indicator address");
                throw new ArgumentNullException(nameof(host), "Script host configuration cannot be null.");
            }

            var address = host
                .ProcessStartInfo.Arguments?.FirstOrDefault(t => t.StartsWith("--address"))
                ?.Split(' ')[1];
            if (address == null)
            {
                _logger.Error("Server address is not set in the script host configuration");
                throw new InvalidOperationException("Server address is not set in the script host configuration.");
            }

            return $"http://{address}";
        }

        internal SukiWindow CreateNewWindow(ObservableObject control, string? title = "New Window")
        {
            try
            {
                if (Platform == PlatformType.Desktop)
                {
                    if (MainWindow == null)
                    {
                        _logger.Error("MainWindow is null when creating new window");
                        throw new InvalidOperationException($"{nameof(MainWindow)} is null.");
                    }

                    _logger.Information("Creating new window with title: {Title}", title);
                    SukiWindow window = new SukiWindow();
                    window.Width = 800;
                    window.Height = 600;
                    window.Title = title;
                    window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                    window.WindowState = WindowState.Normal;
                    window.Content = control;
                    window.Show();
                    _windows.Add(window);
                    _logger.Information("New window created successfully");
                    return window;
                }

                _logger.Error("CreateNewWindow called on unsupported platform: {Platform}", Platform);
                throw new NotImplementedException();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to create new window with title: {Title}", title);
                throw;
            }
        }

        internal void DeleteWindow(SukiWindow window)
        {
            try
            {
                if (Platform == PlatformType.Desktop)
                {
                    _windows.Remove(window);
                    _logger.Information("Deleted window successfully");
                    return;
                }

                _logger.Error("DeleteWindow called on unsupported platform: {Platform}", Platform);
                throw new NotImplementedException();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to create new window with title: {Title}", window.Title);
                throw;
            }
        }

        internal Action? OnFontsResize;

        internal async Task InitializeUiScale()
        {
            CalculateFontSizes();
            if (Scale != 1.0)
            {
                await DialogManager
                    .CreateDialog()
                    .WithTitle("Compatibility Warning")
                    .WithContent(
                        "Doyen is recommended with 100% scaling. Your current scaling is set to "
                            + (MainWindow!.DesktopScaling * 100).ToString("F0")
                            + "%. Some UI elements may appear too small or too large. You can adjust the scaling in your system display settings."
                    )
                    .WithOkResult("Okay")
                    .TryShowAsync();
            }
            OnFontsResize?.Invoke();
        }

        private void _mainWindow_Resized(object? sender, WindowResizedEventArgs e)
        {
            CalculateFontSizes();
            OnFontsResize?.Invoke();
        }

        private const double _largeFontSize = 16;
        private const double _normalFontSize = 14;
        private const double _smallFontSize = 12;

        internal double LargeFontSize { get; set; } = _largeFontSize;
        internal double NormalFontSize { get; set; } = _normalFontSize;
        internal double SmallFontSize { get; set; } = _smallFontSize;

        internal double LargeIconSize { get; set; } = 32;
        internal double NormalIconSize { get; set; } = 24;
        internal double SmallIconSize { get; set; } = 16;

        internal double LargeButtonWidth { get; set; } = 100;
        internal double NormalButtonWidth { get; set; } = 80;
        internal double SmallButtonWidth { get; set; } = 60;

        internal double Scale { get; set; } = 1.0;

        private void CalculateFontSizes()
        {
            if (MainWindow != null)
            {
                double dpiScale = Math.Max(0.8, Math.Min(2.0, MainWindow.DesktopScaling));
                Scale = (1 / dpiScale);
            }
            LargeButtonWidth = Math.Max(80, LargeButtonWidth * Scale);
            NormalButtonWidth = Math.Max(60, NormalButtonWidth * Scale);
            SmallButtonWidth = Math.Max(40, SmallButtonWidth * Scale);
            LargeIconSize = Math.Max(16, LargeIconSize * Scale);
            NormalIconSize = Math.Max(16, NormalIconSize * Scale);
            SmallIconSize = Math.Max(16, SmallIconSize * Scale);
            LargeFontSize = Math.Max(8, _largeFontSize * Scale);
            NormalFontSize = Math.Max(8, _normalFontSize * Scale);
            SmallFontSize = Math.Max(8, _smallFontSize * Scale);
        }
    }

    internal enum PlatformType
    {
        Unknown,
        Desktop,
        Android,
        iOS,
        Web,
    };
}
