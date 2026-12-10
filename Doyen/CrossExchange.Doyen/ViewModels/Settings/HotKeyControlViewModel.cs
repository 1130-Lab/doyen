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
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Utilities;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class HotKeyControlViewModel : ObservableObject, IDisposable
    {
        [ObservableProperty]
        private string _hotKeyName = "Hotkey Name";

        [ObservableProperty]
        private string _hotKeyModifier = "Shift";

        [ObservableProperty]
        private List<string> _hotKeyModifiers = HotkeysHelper.AvaloniaKeyModifiersMap.Keys.ToList();

        [ObservableProperty]
        private List<string> _hotKeys = HotkeysHelper.AvaloniaKeyMap.Keys.ToList();

        [ObservableProperty]
        private string? _hotKeySelected = string.Empty;

        [ObservableProperty]
        private string? _hotKeyModifierSelected = string.Empty;

        [ObservableProperty]
        private string? _hotKeyDescription = string.Empty;

        [ObservableProperty]
        private bool _hasChanges = false;

        private DoyenHotkey? _hotkey;

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            switch (e.PropertyName)
            {
                case nameof(HasChanges):
                    break;
                case nameof(HotKeySelected):
                case nameof(HotKeyModifierSelected):
                    HasChanges = true;
                    break;
            }
        }

        internal void LoadHotkey(DoyenHotkey hotkey)
        {
            _hotkey = hotkey;
            HotKeyName = hotkey.Name ?? "Invalid";
            HotKeySelected = HotkeysHelper.InverseAvaloniaKeyMap[hotkey.AvaloniaKey];
            HotKeyModifierSelected = HotkeysHelper.InverseAvaloniaKeyModifiersMap[hotkey.AvaloniaModifier];
            HotKeyDescription = hotkey.Description ?? "Invalid";
            HasChanges = false;
        }

        [RelayCommand]
        internal void SaveHotkey()
        {
            if(_hotkey == null)
            {
                return;
            }
            _hotkey.Key = HotKeySelected;
            _hotkey.Modifier = HotKeyModifierSelected;
            HasChanges = false;
            NotificationController.Instance.Show("Hotkey Setting", $"{_hotkey.Name} hotkey updated successfully.", Avalonia.Controls.Notifications.NotificationType.Success);
            HotkeysController.Instance.NotifyHotkeysUpdated();
        }

        public void Dispose()
        {
            HotKeyModifiers?.Clear();
            HotKeys?.Clear();
            HotKeySelected = null;
            HotKeyModifierSelected = null;
            HotKeyDescription = null;
        }
    }
}
