/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.WebAPI.Shared.Models.Shared;
using Serilog;
using SukiUI.Dialogs;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Views;

internal partial class LoginView : UserControl
{
    private static readonly ILogger _logger = Log.ForContext<LoginView>();
    private LoginViewModel _viewModel => DataContext as LoginViewModel ?? throw new InvalidOperationException("LoginViewModel is not set as DataContext for LoginView.");

    private SynchronizationContext _syncContext = SynchronizationContext.Current ?? new SynchronizationContext();

    public LoginView()
    {
        InitializeComponent();
    }

    protected override async void OnInitialized()
    {
        base.OnInitialized();
        await AppController.Instance.InitializeUiScale();

        if (AppController.Instance.Password != null)
        {
            _viewModel.UsernameText = ConfigurationController.Instance.Username!;

            _viewModel.PasswordText = EncryptionHelper.ReadSecureString(AppController.Instance.Password) ?? string.Empty;
            AppController.Instance.Password = null!;
            GC.Collect();
        }

        // Check if Python 3 is installed
        if (ApplicationHelper.IsPython3Installed(out var pythonPath, out var version) && pythonPath != null && version != null)
        {
            InstallPipDependencies(pythonPath, version);
        }
        else
        {
            _logger.Information("Python 3 is not installed. Prompting user to download...");
            await ShowPythonDownloadDialog();
            AppController.Instance.IsPythonInstalled = ApplicationHelper.IsPython3Installed(out var _, out var _);
            if (!AppController.Instance.IsPythonInstalled)
            {
                ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay = false;
            }
        }    
    }

    private void InstallPipDependencies(string pythonPath, string pythonVersion)
    {
        _viewModel.Loading = true;
        _viewModel.CurrentlyLoadingMessage = "Checking Python dependencies...";
        _ = Task.Factory.StartNew(() =>
        {
            try
            {
                _logger.Information("Python 3 is installed at {PythonPath} with version {PythonVersion}", pythonPath, pythonVersion);
                _logger.Information("Installing pip dependencies...");
                if (ApplicationHelper.InstallPipDependencies())
                {
                    ConfigurationController.Instance.AppConfiguration.InstalledPythonDependencies = true;
                    _syncContext.Post(_ => {
                        _logger.Information("Pip dependencies installed successfully.");
                        ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay = false;
                        if (_viewModel.PasswordText != string.Empty)
                        {
                            if (_viewModel.PasswordText != string.Empty)
                            {
                                _viewModel.LoginCommand.Execute(null);
                            }
                        }
                    }, null);
                }
            }
            catch (Exception ex)
            {
                _syncContext.Post(_ =>
                {
                    _logger.Error(ex, "Failed to install pip dependencies.");
                    NotificationController.Instance.Show("Error", $"Failed to install Python dependencies: {ex.Message}\n\nPlease ensure pip is installed and try again.", Avalonia.Controls.Notifications.NotificationType.Error);
                }, null);
            }
            _syncContext.Post(_ => _viewModel.Loading = false, null);
        });
    }

    private async System.Threading.Tasks.Task ShowPythonDownloadDialog()
    {
        try
        {
            // Get platform-specific information
            string osName = ApplicationHelper.GetOperatingSystem();
            string architecture = ApplicationHelper.GetArchitecture();

            string fileName;
            string downloadUrl;
            string architectureName = architecture switch
            {
                "x86" => "",
                "x64" => "-amd64",
                "ARM64" => "-arm64",
                "ARM" => "",
                _ => architecture
            };
            switch(osName)
            {
                case "Windows":
                    
                    fileName = $"python-3.13.12{architectureName}.exe";
                     downloadUrl = $"https://www.python.org/ftp/python/3.13.12/{fileName}";
                    break;
                case "Linux":
                    fileName = $"Python-3.13.12.tgz";
                    downloadUrl = $"https://www.python.org/ftp/python/3.13.12/{fileName}";
                    break;
                case "MacOS":
                    fileName = $"python-3.13.12-macos11.pkg";
                    downloadUrl = $"https://www.python.org/ftp/python/3.13.12/{fileName}";
                    break;
                default:
                    throw new NotSupportedException("Unsupported operating system for Python installation.");
            }

            var pythonVersion = new ApplicationVersion()
            {
                Name = "Python",
                Version = "3.13.12",
                ModulesVersion = "N/A",
                Filename = fileName, 
                ReleaseDate = DateTime.UtcNow, 
                OperatingSystem = osName,
                Architecture = architecture,
                Description = "Python 3 is required to run indicators and algorithms. If Python is already installed and you're seeing this message, please restart Doyen as an Administrator or allow the application to run Python via some other method.",
                Changelog = "Python 3.13 or higher is required for this application."
            };

            CancellationTokenSource downloadCts = new CancellationTokenSource();

            // Create download view model
            var downloadViewModel = new DownloadViewModel(pythonVersion, urlOverride: downloadUrl);
            downloadViewModel.FileDownloaded += async (filePath) =>
            {
                downloadCts.Cancel();
                downloadCts = new CancellationTokenSource();
                var installDialog = await AppController.Instance.DialogManager
                    .CreateDialog()
                    .WithTitle("Python Downloaded")
                    .WithContent($"Python installer has been downloaded to:\n{filePath}\n\nWould you like to install it now?")
                    .WithActionButton("Install Now", _ =>
                    {
                        try
                        {
                            if (ApplicationHelper.StartApplication(filePath))
                            {
                                AppController.Instance.IsPythonInstalled = true;
                                downloadCts.Cancel();
                                InstallPipDependencies("(New Installation)", "3.13.12");
                            }
                            else
                            {
                                downloadCts.Cancel();
                                NotificationController.Instance.Show("Installation Error", 
                                    "Installation failed. Please try installing Python manually.", 
                                    Avalonia.Controls.Notifications.NotificationType.Error);
                            }
                        }
                        catch (Exception ex)
                        {
                            NotificationController.Instance.Show("Installation Error", 
                                $"Failed to start installer: {ex.Message}", 
                                Avalonia.Controls.Notifications.NotificationType.Error);
                        }
                    })
                    .WithActionButton("Install Manually", _ =>
                    {
                        // Open folder containing the installer
                        var folderPath = System.IO.Path.GetDirectoryName(filePath);
                        if (folderPath != null)
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = folderPath,
                                UseShellExecute = true,
                                Verb = "open"
                            });
                        }
                    }, true)
                    .WithOkResult("Close")
                    .TryShowAsync(downloadCts.Token);
            };

            // Show download dialog
            await AppController.Instance.DialogManager
                .CreateDialog()
                .WithTitle("Install Python 3")
                .WithContent(downloadViewModel)
                .WithActionButton("Download Now", _ =>
                {
                    downloadViewModel.DownloadFileCommand.Execute(null);
                }, false, "Primary")
                .WithActionButton("Download Manually", _ =>
                {
                    // Open Python download page
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "https://www.python.org/downloads/",
                        UseShellExecute = true,
                        Verb = "open"
                    });
                }, true, "Primary")     
                .WithOkResult("Cancel")
                .TryShowAsync(downloadCts.Token);
        }
        catch (Exception ex)
        {
            NotificationController.Instance.Show("Error", 
                $"Failed to retrieve Python installer: {ex.Message}\n\nPlease download Python 3 manually from python.org", 
                Avalonia.Controls.Notifications.NotificationType.Error);
            _viewModel.LoginCommand.Execute(null);
        }
    }

    private void Btn_Restart_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        App.Restart();
    }
}
