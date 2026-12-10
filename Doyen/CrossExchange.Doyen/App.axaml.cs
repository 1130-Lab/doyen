/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using AntiCrack_DotNet;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.Doyen.Views;
using EncryptedApp.Common.AntiCrack_DotNet;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;

namespace CrossExchange.Doyen
{
    public partial class App : Application
    {
        private static readonly ILogger _logger = Log.ForContext<App>();
        private static Dictionary<string, Assembly> _loadedAssemblies = new Dictionary<string, Assembly>();
        private static CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();
        private static IAntiCrackMonitor _antiSniff = new AntiSniff(_cancellationTokenSource);
        private static IAntiCrackMonitor _antiDebug = new AntiDebug(_cancellationTokenSource);

        public override void Initialize()
        {
            try
            {
                // Configure Serilog before anything else
                Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.Debug()
                    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Information)
                    .Enrich.FromLogContext()
                    .WriteTo.File(Paths.Logs + "/",
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 7,
                        shared: true)
                    .CreateLogger();

                _logger.Information("Starting Doyen application initialization");

                AvaloniaXamlLoader.Load(this);
                AppDomain.CurrentDomain.ProcessExit += (s, e) => OnApplicationExit(s, e);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => OnApplicationExit(s, e);

                _logger.Information("Application initialization completed successfully");
            }
            catch (Exception ex)
            {
                if (Log.Logger != null)
                {
                    _logger.Fatal(ex, "Critical error during application initialization");
                }
                else
                {
                    Console.WriteLine($"Critical initialization error: {ex}");
                }
                throw;
            }
        }

        public override void OnFrameworkInitializationCompleted()
        {
            try
            {
                _logger.Information("Starting framework initialization");

                _antiSniff.Start();
                _antiSniff.OnDetected += (source) =>
                {
                    _logger.Warning("Anti-sniff detected: {Source}", source);
                    Environment.Exit(1);
                };

#if !DEBUG && !DEBUG_FREE
                _antiDebug.Start();
                _antiDebug.OnDetected += (source) =>
                {
                    _logger.Warning("Anti-debug detected: {Source}", source);
                    Environment.Exit(1);
                };
                _logger.Information("Anti-debug protection enabled");
#else
                _logger.Information("Anti-debug protection disabled in DEBUG mode");
#endif 

                if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    _logger.Information("Configuring desktop application lifetime");
                    
                    desktop.Exit += OnApplicationExit;
                    // Line below is needed to remove Avalonia data validation.
                    // Without this line you will get duplicate validations from both Avalonia and CT
                    BindingPlugins.DataValidators.RemoveAt(0);
                    
                    if (desktop.Args != null)
                    {
                        int argIdx = 0;
                        foreach(var arg in desktop.Args)
                        {
                            switch (arg)
                            {
                                case "--dump-checksum":
                                    AppController.Instance.DumpChecksum = true;
                                    _logger.Information("Checksum dump mode enabled via command line");
                                    break;
                                case "--with-login":
                                    ConfigurationController.Instance.Username = desktop.Args[argIdx + 1];
                                    foreach(char c in desktop.Args[argIdx + 2])
                                    {
                                        AppController.Instance.Password.AppendChar(c);
                                    }
                                    AppController.Instance.Password.MakeReadOnly();
                                    _logger.Information("Password mode enabled via command line");
                                    break;
                            }
                            argIdx++;
                        }
                    }

                    desktop.MainWindow = new MainWindow();
                    _logger.Information("Main window created successfully");
                }
                else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
                {
                    _logger.Information("Configuring single view application lifetime");
                    
                    singleViewPlatform.MainView = new MainView
                    {
                        DataContext = new MainViewModel()
                    };
                    _logger.Information("Single view main view created successfully");
                }
                else
                {
                    _logger.Warning("Unknown application lifetime type: {LifetimeType}", ApplicationLifetime?.GetType().Name ?? "null");
                }

                base.OnFrameworkInitializationCompleted();
                _logger.Information("Framework initialization completed successfully");
            }
            catch (Exception ex)
            {
                _logger.Fatal(ex, "Critical error during framework initialization");
                throw;
            }
        }

        private void OnApplicationExit(object? sender, EventArgs e)
        {
            try
            {
                _logger.Information("Application exit initiated. Sender: {SenderType}", sender?.GetType().Name ?? "null");

                // Ensure Python server is stopped when the application exits
                if (AppController.Instance.ScriptHostManager != null)
                {
                    _logger.Information("Disposing script host manager");
                    AppController.Instance.ScriptHostManager.Dispose();
                }
                else
                {
                    _logger.Debug("Script host manager was null during exit");
                }

                _logger.Information("Application exit cleanup completed successfully");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error occurred during application exit cleanup");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        internal static void Restart(bool admin = false)
        {
            string exePath = Process.GetCurrentProcess().MainModule!.FileName;
            string fileName = Path.GetFileNameWithoutExtension(exePath);
            var pinfo = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = string.Empty,
                UseShellExecute = true
            };
            if(admin)
            {
                pinfo.Verb = "runas";
            }
            Process.Start(pinfo);
            Environment.Exit(0);
        }
    }
}