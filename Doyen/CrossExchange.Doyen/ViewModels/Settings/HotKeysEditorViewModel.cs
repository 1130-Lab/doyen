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
