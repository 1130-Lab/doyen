/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Interfaces;
using CrossExchange.Doyen.Models;
using SukiUI.Dialogs;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.IO;
using System.Linq;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class AlgorithmListViewModel : GridFilterEnabledViewModel
    {
        // Events for communicating with parent view model
        public delegate void AlgorithmSelectedEventHandler(DoyenAlgorithm algorithm);
        public event AlgorithmSelectedEventHandler? AlgorithmSelected;

        public delegate void AlgorithmUpdatedEventHandler(DoyenAlgorithm algorithm);
        public event AlgorithmUpdatedEventHandler? AlgorithmUpdated;

        [ObservableProperty]
        private ObservableCollection<DoyenAlgorithm> _algorithms = new ObservableCollection<DoyenAlgorithm>();

        [ObservableProperty]
        private ObservableCollection<string> _algorithmScriptList = new ObservableCollection<string>();

        [ObservableProperty]
        private string _selectedAlgorithmScript = string.Empty;

        [ObservableProperty]
        private DoyenAlgorithm? _selectedAlgorithm;

        // Property for feature availability
        public string FeatureUnavailableMessage => "Algorithms feature is not available in this build or subscription.";

        // Handle row selection from the view
        internal void OnAlgorithmRowClicked(DoyenAlgorithm algorithm)
        {
            SelectedAlgorithm = algorithm;
            AlgorithmSelected?.Invoke(algorithm);
        }

        [RelayCommand]
        private async Task AddAlgorithm()
        {
            if (AppController.Instance.DoyenAlgorithmManager is NullAlgorithmManager)
            {
                NotificationController.Instance.Show(
                    "Feature Unavailable",
                    FeatureUnavailableMessage,
                    Avalonia.Controls.Notifications.NotificationType.Warning);
                return;
            }

            if (string.IsNullOrEmpty(SelectedAlgorithmScript))
                return;

            try
            {
                if (AppController.Instance.DoyenAlgorithmManager == null)
                    throw new InvalidOperationException("Algorithm manager not initialized");

                string algorithmId = Guid.NewGuid().ToString();
                var request = new global::Doyen.gRPC.Algorithms.InitializeAlgorithmRequest
                {
                    AlgoId = algorithmId,
                    Name = SelectedAlgorithmScript
                };

                DoyenAlgorithm? newAlgorithm = new DoyenAlgorithm();

                var response = await AppController.Instance.DoyenAlgorithmManager.InitializeAlgorithm(SelectedAlgorithmScript, request, newAlgorithm);

                if (response != null && response.Success && newAlgorithm != null)
                {
                    // Load saved settings for this script name if available
                    var savedSettings = LoadAlgorithmConfiguration(SelectedAlgorithmScript);
                    if (!string.IsNullOrEmpty(savedSettings))
                    {
                        newAlgorithm.Settings = savedSettings;
                    }

                    // Add to algorithms collection if not already present
                    if (!Algorithms.Contains(newAlgorithm))
                    {
                        Algorithms.Add(newAlgorithm);
                    }

                    AlgorithmUpdated?.Invoke(newAlgorithm);

                    // Show settings dialog before starting
                    OpenAlgorithmSettings(newAlgorithm);
                }
                else
                {
                    // Show error notification
                    NotificationController.Instance.Show("Error",
                        $"Failed to initialize algorithm: {response?.Reason}",
                        Avalonia.Controls.Notifications.NotificationType.Error);
                }
            }
            catch (Exception ex)
            {
                NotificationController.Instance.Show("Error",
                    $"Failed to add algorithm: {ex.Message}",
                    Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }

        [RelayCommand]
        private async Task StartAlgorithm(DoyenAlgorithm? algorithm = null)
        {
            var targetAlgorithm = algorithm ?? SelectedAlgorithm;
            if (targetAlgorithm == null) return;

            try
            {
                if (AppController.Instance.DoyenAlgorithmManager == null)
                    throw new InvalidOperationException("Algorithm manager not initialized");

                if (targetAlgorithm.State == AlgoState.Initialized)
                {
                    // Resume algorithm
                    var request = new global::Doyen.gRPC.Algorithms.StartAlgorithmRequest
                    {
                        AlgoId = targetAlgorithm.Id!,
                        OptionsJsonDataResponse = targetAlgorithm.Settings ?? "{}"
                    };

                    var response = await AppController.Instance.DoyenAlgorithmManager.StartAlgorithm(request);

                    if (response != null && response.Success)
                    {
                        targetAlgorithm.State = AlgoState.Running;

                        AlgorithmUpdated?.Invoke(targetAlgorithm);

                        NotificationController.Instance.Show("Success", 
                            $"Algorithm '{targetAlgorithm.Name}' started successfully", 
                            Avalonia.Controls.Notifications.NotificationType.Success);
                    }
                    else
                    {
                        NotificationController.Instance.Show("Error", 
                            $"Failed to start algorithm: {response?.Reason}", 
                            Avalonia.Controls.Notifications.NotificationType.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                NotificationController.Instance.Show("Error", 
                    $"Failed to start algorithm: {ex.Message}", 
                    Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }

        [RelayCommand]
        private async Task StopAlgorithm(DoyenAlgorithm? algorithm = null)
        {
            var targetAlgorithm = algorithm ?? SelectedAlgorithm;
            if (targetAlgorithm == null) return;

            try
            {
                if (AppController.Instance.DoyenAlgorithmManager == null)
                    throw new InvalidOperationException("Algorithm manager not initialized");

                var request = new global::Doyen.gRPC.Algorithms.StopAlgorithmRequest
                {
                    AlgoId = targetAlgorithm.Id!
                };

                var response = await AppController.Instance.DoyenAlgorithmManager.StopAlgorithm(request);

                if (response != null && response.Success)
                {
                    targetAlgorithm.State = AlgoState.Stopped;

                    AlgorithmUpdated?.Invoke(targetAlgorithm);

                    NotificationController.Instance.Show("Success", 
                        $"Algorithm '{targetAlgorithm.Name}' stopped successfully", 
                        Avalonia.Controls.Notifications.NotificationType.Success);

                    foreach(var order in targetAlgorithm.Orders)
                    {
                        var exchange = AccountsController.Instance.GetExchange(order.Value.ExchangeType);
                        if (exchange != null)
                        {
                            await exchange.CancelOrder(order.Value);
                        }
                    }
                }
                else
                {
                    NotificationController.Instance.Show("Error", 
                        $"Failed to stop algorithm: {response?.Reason}", 
                        Avalonia.Controls.Notifications.NotificationType.Error);
                }
            }
            catch (Exception ex)
            {
                NotificationController.Instance.Show("Error", 
                    $"Failed to stop algorithm: {ex.Message}", 
                    Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }

        [RelayCommand]
        private async Task PauseAlgorithm(DoyenAlgorithm? algorithm = null)
        {
            var targetAlgorithm = algorithm ?? SelectedAlgorithm;
            if (targetAlgorithm == null) return;

            try
            {
                if (AppController.Instance.DoyenAlgorithmManager == null)
                    throw new InvalidOperationException("Algorithm manager not initialized");

                if (targetAlgorithm.State == AlgoState.Running)
                {
                    var request = new global::Doyen.gRPC.Algorithms.PauseAlgorithmRequest
                    {
                        AlgoId = targetAlgorithm.Id!
                    };

                    var response = await AppController.Instance.DoyenAlgorithmManager.PauseAlgorithm(request);

                    if (response != null && response.Success)
                    {
                        targetAlgorithm.State = AlgoState.Paused;

                        AlgorithmUpdated?.Invoke(targetAlgorithm);

                        NotificationController.Instance.Show("Success", 
                            $"Algorithm '{targetAlgorithm.Name}' paused successfully", 
                            Avalonia.Controls.Notifications.NotificationType.Success);
                    }
                    else
                    {
                        NotificationController.Instance.Show("Error", 
                            $"Failed to pause algorithm: {response?.Reason}", 
                            Avalonia.Controls.Notifications.NotificationType.Error);
                    }
                }
                else if (targetAlgorithm.State == AlgoState.Paused)
                {
                    // Resume if already paused
                    var request = new global::Doyen.gRPC.Algorithms.ResumeAlgorithmRequest
                    {
                        AlgoId = targetAlgorithm.Id!
                    };

                    var response = await AppController.Instance.DoyenAlgorithmManager.ResumeAlgorithm(request);

                    if (response != null && response.Success)
                    {
                        targetAlgorithm.State = AlgoState.Running;

                        AlgorithmUpdated?.Invoke(targetAlgorithm);

                        NotificationController.Instance.Show("Success", 
                            $"Algorithm '{targetAlgorithm.Name}' resumed successfully", 
                            Avalonia.Controls.Notifications.NotificationType.Success);
                    }
                    else
                    {
                        NotificationController.Instance.Show("Error", 
                            $"Failed to resume algorithm: {response?.Reason}", 
                            Avalonia.Controls.Notifications.NotificationType.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                NotificationController.Instance.Show("Error", 
                    $"Failed to pause/resume algorithm: {ex.Message}", 
                    Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }

        [RelayCommand]
        private void OpenSettings(DoyenAlgorithm? algorithm = null)
        {
            var targetAlgorithm = algorithm ?? SelectedAlgorithm;
            if (targetAlgorithm == null) return;

            OpenAlgorithmSettings(targetAlgorithm);
        }

        [RelayCommand]
        private void DeleteAlgorithm(DoyenAlgorithm? algorithm = null)
        {
            var targetAlgorithm = algorithm ?? SelectedAlgorithm;
            if (targetAlgorithm == null) return;

            try
            {
                // Stop algorithm first if running
                if (targetAlgorithm.State == AlgoState.Running || targetAlgorithm.State == AlgoState.Paused)
                {
                    _ = StopAlgorithm(targetAlgorithm);
                }

                SelectedAlgorithm = Algorithms.FirstOrDefault() ?? new DoyenAlgorithm();

                // Remove from collection
                Algorithms.Remove(targetAlgorithm);

                NotificationController.Instance.Show("Success", 
                    $"Algorithm '{targetAlgorithm.Name}' deleted successfully", 
                    Avalonia.Controls.Notifications.NotificationType.Success);
            }
            catch (Exception ex)
            {
                NotificationController.Instance.Show("Error", 
                    $"Failed to delete algorithm: {ex.Message}", 
                    Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }

        private void SaveAlgorithmConfiguration(string scriptName, string settings)
        {
            try
            {
                if (string.IsNullOrEmpty(scriptName)) return;

                Directory.CreateDirectory(Paths.AlgorithmsConfiguration);

                string filePath = Path.Combine(Paths.AlgorithmsConfiguration, $"{scriptName}.json");
                File.WriteAllText(filePath, settings);

                System.Diagnostics.Trace.WriteLine($"[SaveAlgorithmConfiguration] Saved algorithm '{scriptName}' settings to '{filePath}'");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine($"[SaveAlgorithmConfiguration] Error saving algorithm configuration: {ex.Message}");
            }
        }

        private string? LoadAlgorithmConfiguration(string scriptName)
        {
            try
            {
                if (string.IsNullOrEmpty(scriptName)) return null;

                string filePath = Path.Combine(Paths.AlgorithmsConfiguration, $"{scriptName}.json");

                if (File.Exists(filePath))
                {
                    string settings = File.ReadAllText(filePath);
                    System.Diagnostics.Trace.WriteLine($"[LoadAlgorithmConfiguration] Loaded algorithm '{scriptName}' settings from '{filePath}'");
                    return settings;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine($"[LoadAlgorithmConfiguration] Error loading algorithm configuration: {ex.Message}");
            }

            return null;
        }

        private void OpenAlgorithmSettings(DoyenAlgorithm algorithm)
        {
            try
            {
                // Get algorithm options schema if available
                string optionsSchema = algorithm.Settings ?? "{}";

                // Create settings view model with existing settings or schema
                var settingsViewModel = new ScriptSettingsViewModel(optionsSchema);

                // Show settings dialog
                AppController.Instance.DialogManager.CreateDialog()
                    .WithTitle($"Algorithm Settings - {algorithm.Name}")
                    .WithContent(settingsViewModel)
                    .WithActionButton("Start", async _ =>
                    {
                        settingsViewModel.SaveCommand.Execute(null);

                        // Update algorithm settings
                        algorithm.Settings = settingsViewModel.Json;

                        // Save algorithm configuration when starting
                        if (!string.IsNullOrEmpty(algorithm.Name))
                        {
                            SaveAlgorithmConfiguration(algorithm.Name, settingsViewModel.Json);
                        }

                        await StartAlgorithm(algorithm);
                    }, true, "Flat")
                    .WithActionButton("Cancel", _ => { }, true, "Flat")
                    .Dismiss().ByClickingBackground()
                    .TryShow();
            }
            catch (Exception ex)
            {
                NotificationController.Instance.Show("Error", 
                    $"Failed to open settings: {ex.Message}", 
                    Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }
    }
}
