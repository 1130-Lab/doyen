/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels.Utility;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class HotKeysEditorViewModel : FontScalableViewModel, IDisposable
    {
        internal List<DoyenHotkey> GetHotkeys()
        {
            List<DoyenHotkey> hotkeys = new List<DoyenHotkey>();
            if (ConfigurationController.Instance.HotkeyConfiguration.TraderHotKeys == null)
            {
                hotkeys.AddRange(HotkeysHelper.DefaultTraderHotKeys);
            }
            else
            {
                hotkeys.AddRange(ConfigurationController.Instance.HotkeyConfiguration.TraderHotKeys);
            }
            if (ConfigurationController.Instance.HotkeyConfiguration.AccountHotKeys == null)
            {
                hotkeys.AddRange(HotkeysHelper.DefaultAccountHotKeys);
            }
            else
            {
                hotkeys.AddRange(ConfigurationController.Instance.HotkeyConfiguration.AccountHotKeys);
            }
            if (ConfigurationController.Instance.HotkeyConfiguration.GlobalHotKeys == null)
            {
                hotkeys.AddRange(HotkeysHelper.DefaultGlobalHotkeys);
            }
            else
            {
                hotkeys.AddRange(ConfigurationController.Instance.HotkeyConfiguration.GlobalHotKeys);
            }
            return hotkeys;
        }
    }
}
