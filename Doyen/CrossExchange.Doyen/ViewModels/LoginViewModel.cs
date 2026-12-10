/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Doyen.Views;
using CrossExchange.WebAPI.Shared.Models.Public;
using CrossExchange.WebAPI.Shared.Models.Shared;
using EncryptedApp.Common;
using Serilog;
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class LoginViewModel : FontScalableViewModel, ISerializedLayout
    {
        private static readonly ILogger _logger = Log.ForContext<LoginViewModel>();

        public DoyenLayout? CurrentLayout { get; set; }

        internal event LoginResult? OnLoginEvent;
        internal delegate void LoginResult(bool success, string errors);

        [ObservableProperty]
        private string _usernameText = string.Empty;

        [ObservableProperty]
        private string _passwordText = string.Empty;

        [ObservableProperty]
        private bool _loading;

        [ObservableProperty]
        private bool _loginSucceeded;

        [ObservableProperty]
        private string _currentlyLoadingMessage = "Attempting login...";

        internal string DoyenApplicationName =>
            "Doyen " + Assembly.GetExecutingAssembly().GetName().Version!.ToString()
            ?? throw new InvalidOperationException("AppController version is not set.");

        public LoginViewModel()
        {
            _logger.Information("LoginViewModel initialized");
        }

        partial void OnLoginSucceededChanged(bool value)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                LoginCommand.NotifyCanExecuteChanged();
            }
            else
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() => LoginCommand.NotifyCanExecuteChanged());
            }
        }

        private bool CanLogin() => !LoginSucceeded;

        public void LoadLayout(string layout) { }

        public string SaveLayout()
        {
            return string.Empty;
        }

        [RelayCommand(CanExecute = nameof(CanLogin))]
        internal async Task Login()
        {
            if (string.IsNullOrEmpty(UsernameText) || string.IsNullOrEmpty(PasswordText))
            {
                _logger.Warning("Login attempted with empty username or password");
                OnLoginEvent?.Invoke(false, "Username and password cannot be empty.");
                return;
            }

            _logger.Information("Login attempt for user: {Username}", UsernameText);

            try
            {
                LoginResponse? result = await AppController.Instance.CommunityApi.LoginAsync(
                    UsernameText,
                    PasswordText
                );
                if (result != null && result.Token != null)
                {
                    _logger.Information("Login successful for user: {Username}", UsernameText);
                    LoginSucceeded = true;
                    Loading = true;
                    await Task.Factory.StartNew(async () => await Initialize(UsernameText!, result));
                }
                else
                {
                    _logger.Warning("Login failed for user {Username}: No token received", UsernameText);
                    OnLoginEvent?.Invoke(false, "Invalid username or password.");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error: {ErrorMessage}", UsernameText, ex.Message);
                OnLoginEvent?.Invoke(false, ex.Message);
                return;
            }
        }

        private async Task Initialize(string username, LoginResponse loginResponse)
        {
            try
            {
                _logger.Information("Starting application initialization for user: {Username}", username);

                if (MainWindow.Instance == null)
                {
                    _logger.Error("MainWindow instance is not initialized during login");
                    throw new InvalidOperationException("MainWindow instance is not initialized.");
                }

                SetLoadingMessage("Validating application integrity . . .");
                _logger.Debug("Calculating application checksum");

                byte[] checksum = await Task.FromResult<byte[]>(
                    EncryptionUtility.GetSHA512ChecksumSubsampledFromFolder(
                        Directory.GetCurrentDirectory(),
                        128,
                        1024 * 1024 * 10
                    )
                );
                if (AppController.Instance.DumpChecksum)
                {
                    File.WriteAllBytes($"{Paths.Logs}/checksum.bin", checksum);
                    _logger.Debug("Application checksum dumped to file");
                }

#if RELEASE || FREE 
                SetLoadingMessage("Fetching modules . . .");
                _logger.Information(
                    "Fetching application modules for {ApplicationName} v{ApplicationVersion}",
                    AppController.Instance.ApplicationName,
                    AppController.Instance.ApplicationVersion
                );

                ApplicationVersion version = new ApplicationVersion()
                {
                    Name = AppController.Instance.ApplicationName,
                    Version = AppController.Instance.ApplicationVersion,
                    ModulesVersion = "0.5.2.0",
                    Filename = string.Empty,
                    Description = string.Empty,
                    Architecture = ApplicationHelper.GetArchitecture(),
                    Changelog = string.Empty,
                    OperatingSystem = ApplicationHelper.GetOperatingSystem(),
                    ReleaseDate = DateTime.UtcNow,
                };
                var versionInfo = await AppController.Instance.CommunityApi.GetVersionInfoAsync(version);
                var modules = await AppController.Instance.CommunityApi.GetModulesAsync(
                    new ApplicationModulesRequest() { ApplicationVersion = version, Checksum = checksum }
                );

                SetLoadingMessage("Loading modules . . .");
                _logger.Information("Loading {ModuleCount} application modules", modules.Count);

                for (int i = 0; i < modules.Count; i++)
                {
                    var module = modules[i];
                    if (module.TempKey == null || module.Data == null)
                    {
                        _logger.Error("Module {ModuleName} is missing required data", module.Name);
                        throw new InvalidOperationException($"Module {module.Name} is missing required data.");
                    }

                    byte[]? decryptedChecksumKey = EncryptionUtility.DecryptBytesAes(
                        module.TempKey,
                        checksum,
                        i == modules.Count - 1
                    );
                    if (decryptedChecksumKey == null)
                    {
                        _logger.Error("Failed to decrypt checksum key for module {ModuleName}", module.Name);
                        throw new Exception("Failed to decrypt checksum key.");
                    }

                    byte[]? decryptedData = EncryptionUtility.DecryptBytesAes(module.Data, decryptedChecksumKey);
                    if (decryptedData == null)
                    {
                        _logger.Error("Failed to decrypt module data for {ModuleName}", module.Name);
                        throw new Exception("Failed to decrypt module data.");
                    }

                    var assembly = Assembly.Load(decryptedData);
                    AppController.Instance.LoadedAssemblies.Add(assembly.FullName!, assembly);
                    _logger.Debug("Loaded module: {ModuleName} ({AssemblyName})", module.Name, assembly.FullName);
                }

                AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
                {
                    if (AppController.Instance.LoadedAssemblies.ContainsKey(args.Name))
                    {
                        return AppController.Instance.LoadedAssemblies[args.Name];
                    }
                    return null;
                };
                _logger.Information("Application modules loaded successfully");
#endif
                SetLoadingMessage("Loading configurations . . .");
                _logger.Debug("Loading user configurations");
                ConfigurationController.Instance.LoadOrCreateConfiguration(
                    username ?? throw new InvalidOperationException("User data directory called before username set."),
                    loginResponse
                );

                SetLoadingMessage("Loading layouts . . .");
                _logger.Debug("Loading application layouts");
                LayoutsController.Instance.LayoutLoading += Instance_LayoutLoading;

                SetLoadingMessage("Loading accounts . . .");
                _logger.Debug("Loading user accounts");
                AccountsController.Instance.AccountLoadingEvent += AccountsController_AccountLoadingEvent;
                await AppController.Instance.InitializeAsync();

                LayoutsController.Instance.Load(
                    ConfigurationController.Instance.Username
                        ?? throw new InvalidOperationException("User data directory called before username set.")
                );

                SetLoadingMessage("Connecting to hubs . . .");
                _logger.Information("Connecting to communication hubs for user {Username}", username);

                if (loginResponse.Token == null)
                {
                    _logger.Error("Login response token is null during hub connection");
                    throw new InvalidOperationException("Login response token is null.");
                }

                await HubsController.Instance.ConnectHubs(ConfigurationController.Instance.Username, loginResponse);
                AppController.Instance.LoggedIn = true;

                if (ConfigurationController.Instance.AppConfiguration.UsageDataCollection)
                {
                    _logger.Debug("Starting user session for usage data collection");
                    var sessionInfo = await AppController.Instance.CommunityApi.StartUserSessionAsync();
                    AppController.Instance.SessionId = sessionInfo?.SessionId ?? string.Empty;
                }

                _logger.Information("Application initialization completed successfully for user: {Username}", username);
                OnLoginEvent?.Invoke(true, string.Empty);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Application initialization failed for user {Username}: {ErrorMessage}",
                    username,
                    ex.Message
                );
                OnLoginEvent?.Invoke(false, ex.Message);
            }
        }

        private void SetLoadingMessage(string message)
        {
            if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                CurrentlyLoadingMessage = message;
            }
            else
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() => SetLoadingMessage(message));
            }
        }

        private void AccountsController_AccountLoadingEvent(string accountName)
        {
            _logger.Debug("Loading account: {AccountName}", accountName);
            CurrentlyLoadingMessage = $"Initializing {accountName} . . .";
        }

        private void Instance_LayoutLoading(string name)
        {
            _logger.Debug("Loading layout: {LayoutName}", name);
            CurrentlyLoadingMessage = $"Loading layout {name}... ";
        }
    }
}
