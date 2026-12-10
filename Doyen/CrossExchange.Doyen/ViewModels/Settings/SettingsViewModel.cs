/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels.Utility;
using Dock.Model.Mvvm.Controls;
using SukiUI.Dialogs;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class SettingsViewModel : FontScalableTool, IDisposable
    {
        [ObservableProperty]
        private float _soundVolume = 0.5f;

        [ObservableProperty]
        private bool _encryptConfiguration = true;

        [ObservableProperty]
        private bool _encryptLayouts = true;

        [ObservableProperty]
        private List<string> _symbolsList = new List<string>();

        [ObservableProperty]
        private string _selectedBaseAssetSymbol = "USDT";

        [ObservableProperty]
        private bool _errorAlertSounds = true;

        [ObservableProperty]
        private bool _warningsAlertSounds = true;

        [ObservableProperty]
        private bool _messageAlertSounds = true;

        [ObservableProperty]
        private bool _usageDataEnabled = true;

        [ObservableProperty]
        private bool _doyenWebViewEnabled = true;

        [ObservableProperty]
        private bool _scriptedPriceDisplay = true;

        [ObservableProperty]
        private bool _showDockableTitles = false;

        [ObservableProperty]
        private bool _defaultLayout3x1 = false;

        private volatile bool _loaded = false;

        public SettingsViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            SymbolsList = AccountsController.Instance.GlobalAssets.ToList();
            ErrorAlertSounds = ConfigurationController.Instance.AppConfiguration.ErrorSoundEnabled;
            WarningsAlertSounds = ConfigurationController.Instance.AppConfiguration.WarningSoundEnabled;
            MessageAlertSounds = ConfigurationController.Instance.AppConfiguration.MessageSoundEnabled;
            SoundVolume = ConfigurationController.Instance.AppConfiguration.SoundVolume;
            EncryptConfiguration = ConfigurationController.Instance.AppConfiguration.EncryptConfiguration;
            EncryptLayouts = ConfigurationController.Instance.AppConfiguration.EncryptLayouts;
            SelectedBaseAssetSymbol = ConfigurationController.Instance.AppConfiguration.BaseAsset;
            UsageDataEnabled = ConfigurationController.Instance.AppConfiguration.UsageDataCollection;
            ScriptedPriceDisplay = ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay;
            ShowDockableTitles = ConfigurationController.Instance.AppConfiguration.ShowDockableTitles ?? false;
            DefaultLayout3x1 = ConfigurationController.Instance.AppConfiguration.Layout1x3 ?? false;
            _loaded = true;
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (
                _loaded
                && (
                    e.PropertyName == nameof(SoundVolume)
                    || e.PropertyName == nameof(EncryptConfiguration)
                    || e.PropertyName == nameof(EncryptLayouts)
                    || e.PropertyName == nameof(ErrorAlertSounds)
                    || e.PropertyName == nameof(WarningsAlertSounds)
                    || e.PropertyName == nameof(MessageAlertSounds)
                    || e.PropertyName == nameof(SelectedBaseAssetSymbol)
                    || e.PropertyName == nameof(UsageDataEnabled)
                    || e.PropertyName == nameof(DoyenWebViewEnabled)
                    || e.PropertyName == nameof(ScriptedPriceDisplay)
                    || e.PropertyName == nameof(ShowDockableTitles)
                    || e.PropertyName == nameof(DefaultLayout3x1)
                )
            )
            {
                UpdateGeneralSettings();
            }
        }

        [RelayCommand]
        private void OpenExchangeEditor()
        {
            AccountEditorViewModel view = new AccountEditorViewModel();
            AppController
                .Instance.DialogManager.CreateDialog()
                .WithTitle("Exchange Editor")
                .WithViewModel(dialog => view, false)
                .WithActionButton("Close", _ => { }, true, "Flat")
                .TryShow();
        }

        [RelayCommand]
        private void OpenHotkeyEditor()
        {
            HotKeysEditorViewModel view = new HotKeysEditorViewModel();
            AppController
                .Instance.DialogManager.CreateDialog()
                .WithTitle("Hotkey Editor")
                .WithViewModel(dialog => view, false)
                .WithActionButton("Close", _ => { }, true, "Flat")
                .Dismiss()
                .ByClickingBackground()
                .TryShow();
        }

        [RelayCommand]
        private void OpenSymbolEditor()
        {
            SymbolEditorViewModel view = new SymbolEditorViewModel();
            AppController
                .Instance.DialogManager.CreateDialog()
                .WithTitle("Symbol Editor")
                .WithViewModel(dialog => view, false)
                .WithActionButton("Close", _ => { }, true, "Flat")
                .Dismiss()
                .ByClickingBackground()
                .TryShow();
        }

        private void UpdateGeneralSettings()
        {
            ConfigurationController.Instance.AppConfiguration.WarningSoundEnabled = WarningsAlertSounds;
            ConfigurationController.Instance.AppConfiguration.ErrorSoundEnabled = ErrorAlertSounds;
            ConfigurationController.Instance.AppConfiguration.MessageSoundEnabled = MessageAlertSounds;
            ConfigurationController.Instance.AppConfiguration.SoundVolume = SoundVolume;
            ConfigurationController.Instance.AppConfiguration.BaseAsset = SelectedBaseAssetSymbol;
            ConfigurationController.Instance.AppConfiguration.EncryptConfiguration = EncryptConfiguration;
            ConfigurationController.Instance.AppConfiguration.EncryptLayouts = EncryptLayouts;
            ConfigurationController.Instance.AppConfiguration.UsageDataCollection = UsageDataEnabled;
            ConfigurationController.Instance.AppConfiguration.ScriptedPriceDisplay = ScriptedPriceDisplay;
            ConfigurationController.Instance.AppConfiguration.ShowDockableTitles = ShowDockableTitles;
            ConfigurationController.Instance.AppConfiguration.Layout1x3 = DefaultLayout3x1;
            ConfigurationController.Instance.SaveConfiguration();
        }

        public new void Dispose()
        {
            _loaded = false;
        }
    }
}
