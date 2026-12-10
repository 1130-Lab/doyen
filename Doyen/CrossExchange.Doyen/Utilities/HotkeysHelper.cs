/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Collections.Generic;
using CrossExchange.Doyen.Models;

namespace CrossExchange.Doyen.Utilities
{
    internal class HotkeysHelper
    {
        internal static List<DoyenHotkey> DefaultGlobalHotkeys = new List<DoyenHotkey>
        {
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToAccountTab,
                Name = "Account Tab",
                Description = "Switch to Account Tab",
                Modifier = "Ctrl",
                Key = "1"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToTradingTab,
                Name = "Trading Tab",
                Description = "Switch to Trading Tab",
                Modifier = "Ctrl",
                Key = "2"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToAlgorithmsTab,
                Name = "Algorithms Tab",
                Description = "Switch to Algorithms Tab",
                Modifier = "Ctrl",
                Key = "3"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToSettingsTab,
                Name = "Settings Tab",
                Description = "Switch to Settings Tab",
                Modifier = "Ctrl",
                Key = "4"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToOpenOrdersTab,
                Name = "Open Orders Tab",
                Description = "Switch to Open Orders Tab",
                Modifier = "Ctrl",
                Key = "Q"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToOrderHistoryTab,
                Name = "Order History Tab",
                Description = "Switch to Order History Tab",
                Modifier = "Ctrl",
                Key = "W"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToTradeHistoryTab,
                Name = "Trade History Tab",
                Description = "Switch to Trade History Tab",
                Modifier = "Ctrl",
                Key = "E"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToNewsTab,
                Name = "News Tab",
                Description = "Switch to News Tab",
                Modifier = "Ctrl",
                Key = "R"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.SwitchToChatTab,
                Name = "Chat Tab",
                Description = "Switch to Chat Tab",
                Modifier = "Ctrl",
                Key = "T"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Global,
                GlobalHotkeyCommand = GlobalHotkeyCommandType.CancelAllOrders,
                Name = "Cancel All Orders",
                Description = "Cancels all orders on all exchanges.",
                Modifier = "Ctrl",
                Key = "`"
            },
        };

        internal static List<DoyenHotkey> DefaultTraderHotKeys = new List<DoyenHotkey>()
        {
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.IncrementPrice,
                Name = "Increment Price",
                Description = "Increase price by asset price increment.",
                Modifier = "Alt",
                Key = "Up"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.DecrementPrice,
                Name = "Decrement Price",
                Description = "Decrease price by asset price increment.",
                Modifier = "Alt",
                Key = "Down"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.IncrementQuantity,
                Name = "Increment Quantity",
                Description = "Increase size by asset size increment.",
                Modifier = "Alt",
                Key = "Right"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.DecrementQuantity,
                Name = "Decrease Quantity",
                Description = "Decrease size by asset size increment.",
                Modifier = "Alt",
                Key = "Left"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.NextExchange,
                Name = "Next Exchange",
                Description = "Select the next exchange in the list.",
                Modifier = "Alt",
                Key = "W"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.PrevExchange,
                Name = "Prev. Exchange",
                Description = "Select previous exchange in the list.",
                Modifier = "Alt",
                Key = "S"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.NextOrderType,
                Name = "Next Order Type",
                Description = "Select the next order type in the list.",
                Modifier = "Alt",
                Key = "A"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.PrevOrderType,
                Name = "Prev. Order Type",
                Description = "Select the previous order type in the list.",
                Modifier = "Alt",
                Key = "D"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.SendBuyOrder,
                Name = "Send Buy Order",
                Description = "Send a buy order with the currently entered order information.",
                Modifier = "None",
                Key = "None"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.SendSellOrder,
                Name = "Send Sell Order",
                Description = "Send a sell order with the currently entered order information.",
                Modifier = "None",
                Key = "None"
            },
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Trading,
                TraderHotkeyCommand = TraderHotkeyCommandType.CancelLastOrder,
                Name = "Cancel Last Order",
                Description = "Cancels the last sent order.",
                Modifier = "Alt",
                Key = "X"
            },
        };

        internal static List<DoyenHotkey> DefaultAccountHotKeys = new List<DoyenHotkey>()
        {
            new DoyenHotkey
            {
                Context = Controllers.DoyenUIContextType.Account,
                AccountHotkeyCommand = AccountHotkeyCommandType.Refresh,
                Name = "Refresh",
                Description = "Refresh the account balance grid.",
                Modifier = "Alt",
                Key = "R"
            }
        };

        internal static Dictionary<string, Avalonia.Input.Key> AvaloniaKeyMap = new Dictionary<string, Avalonia.Input.Key>()
        {
            { "None", Avalonia.Input.Key.None },
            { "A", Avalonia.Input.Key.A },
            { "B", Avalonia.Input.Key.B },
            { "C", Avalonia.Input.Key.C },
            { "D", Avalonia.Input.Key.D },
            { "E", Avalonia.Input.Key.E },
            { "F", Avalonia.Input.Key.F },
            { "G", Avalonia.Input.Key.G },
            { "H", Avalonia.Input.Key.H },
            { "I", Avalonia.Input.Key.I },
            { "J", Avalonia.Input.Key.J },
            { "K", Avalonia.Input.Key.K },
            { "L", Avalonia.Input.Key.L },
            { "M", Avalonia.Input.Key.M },
            { "N", Avalonia.Input.Key.N },
            { "O", Avalonia.Input.Key.O },
            { "P", Avalonia.Input.Key.P },
            { "Q", Avalonia.Input.Key.Q },
            { "R", Avalonia.Input.Key.R },
            { "S", Avalonia.Input.Key.S },
            { "T", Avalonia.Input.Key.T },
            { "U", Avalonia.Input.Key.U },
            { "V", Avalonia.Input.Key.V },
            { "W", Avalonia.Input.Key.W },
            { "X", Avalonia.Input.Key.X },
            { "Y", Avalonia.Input.Key.Y },
            { "Z", Avalonia.Input.Key.Z },
            { "0", Avalonia.Input.Key.D0 },
            { "1", Avalonia.Input.Key.D1 },
            { "2", Avalonia.Input.Key.D2 },
            { "3", Avalonia.Input.Key.D3 },
            { "4", Avalonia.Input.Key.D4 },
            { "5", Avalonia.Input.Key.D5 },
            { "6", Avalonia.Input.Key.D6 },
            { "7", Avalonia.Input.Key.D7 },
            { "8", Avalonia.Input.Key.D8 },
            { "9", Avalonia.Input.Key.D9 },
            { "`", Avalonia.Input.Key.OemTilde },
            { "-", Avalonia.Input.Key.OemMinus },
            { "=", Avalonia.Input.Key.OemPlus },
            { "[", Avalonia.Input.Key.OemOpenBrackets },
            { "]", Avalonia.Input.Key.OemCloseBrackets },
            { "\\", Avalonia.Input.Key.OemPipe },
            { ";", Avalonia.Input.Key.OemSemicolon },
            { "'", Avalonia.Input.Key.OemQuotes },
            { ",", Avalonia.Input.Key.OemComma },
            { ".", Avalonia.Input.Key.OemPeriod },
            { "/", Avalonia.Input.Key.OemQuestion },
            { "Up", Avalonia.Input.Key.Up },
            { "Down", Avalonia.Input.Key.Down },
            { "Left", Avalonia.Input.Key.Left },
            { "Right", Avalonia.Input.Key.Right },
            { "Shift (left)", Avalonia.Input.Key.LeftShift },
            { "Ctrl (left)", Avalonia.Input.Key.LeftCtrl },
            { "Alt (left)", Avalonia.Input.Key.LeftAlt },
            { "Shift (right)", Avalonia.Input.Key.RightShift },
            { "Ctrl (right)", Avalonia.Input.Key.RightCtrl },
            { "Alt (right)", Avalonia.Input.Key.RightAlt },
            { "Space", Avalonia.Input.Key.Space },
            { "Enter", Avalonia.Input.Key.Enter },
            { "Tab", Avalonia.Input.Key.Tab },
            { "Esc", Avalonia.Input.Key.Escape },
            { "Backspace", Avalonia.Input.Key.Back },
            { "Delete", Avalonia.Input.Key.Delete },
            { "Insert", Avalonia.Input.Key.Insert },
            { "Home", Avalonia.Input.Key.Home },
            { "End", Avalonia.Input.Key.End },
            { "PageUp", Avalonia.Input.Key.PageUp },
            { "PageDown", Avalonia.Input.Key.PageDown },
            { "F1", Avalonia.Input.Key.F1 },
            { "F2", Avalonia.Input.Key.F2 },
            { "F3", Avalonia.Input.Key.F3 },
            { "F4", Avalonia.Input.Key.F4 },
            { "F5", Avalonia.Input.Key.F5 },
            { "F6", Avalonia.Input.Key.F6 },
            { "F7", Avalonia.Input.Key.F7 },
            { "F8", Avalonia.Input.Key.F8 },
            { "F9", Avalonia.Input.Key.F9 },
            { "F10", Avalonia.Input.Key.F10 },
            { "F11", Avalonia.Input.Key.F11 },
            { "F12", Avalonia.Input.Key.F12 },
            { "NumPad0", Avalonia.Input.Key.NumPad0 },
            { "NumPad1", Avalonia.Input.Key.NumPad1 },
            { "NumPad2", Avalonia.Input.Key.NumPad2 },
            { "NumPad3", Avalonia.Input.Key.NumPad3 },
            { "NumPad4", Avalonia.Input.Key.NumPad4 },
            { "NumPad5", Avalonia.Input.Key.NumPad5 },
            { "NumPad6", Avalonia.Input.Key.NumPad6 },
            { "NumPad7", Avalonia.Input.Key.NumPad7 },
            { "NumPad8", Avalonia.Input.Key.NumPad8 },
            { "NumPad9", Avalonia.Input.Key.NumPad9 },
            { "NumPadAdd", Avalonia.Input.Key.Add },
            { "NumPadSubtract", Avalonia.Input.Key.Subtract },
            { "NumPadMultiply", Avalonia.Input.Key.Multiply },
            { "NumPadDivide", Avalonia.Input.Key.Divide },
            { "NumPadDecimal", Avalonia.Input.Key.Decimal },
            { "NumPadEnter", Avalonia.Input.Key.Enter },
            { "PrintScreen", Avalonia.Input.Key.PrintScreen },
            { "Pause", Avalonia.Input.Key.Pause }
        };

        internal static Dictionary<string, Avalonia.Input.KeyModifiers> AvaloniaKeyModifiersMap = new Dictionary<string, Avalonia.Input.KeyModifiers>()
        {
            { "None", Avalonia.Input.KeyModifiers.None },
            { "Shift", Avalonia.Input.KeyModifiers.Shift },
            { "Ctrl", Avalonia.Input.KeyModifiers.Control },
            { "Alt", Avalonia.Input.KeyModifiers.Alt },
            { "Meta", Avalonia.Input.KeyModifiers.Meta }
        };

        internal static Dictionary<Avalonia.Input.Key, string> InverseAvaloniaKeyMap = new Dictionary<Avalonia.Input.Key, string>()
        {
            { Avalonia.Input.Key.None, "None" },
            { Avalonia.Input.Key.A, "A" },
            { Avalonia.Input.Key.B, "B" },
            { Avalonia.Input.Key.C, "C" },
            { Avalonia.Input.Key.D, "D" },
            { Avalonia.Input.Key.E, "E" },
            { Avalonia.Input.Key.F, "F" },
            { Avalonia.Input.Key.G, "G" },
            { Avalonia.Input.Key.H, "H" },
            { Avalonia.Input.Key.I, "I" },
            { Avalonia.Input.Key.J, "J" },
            { Avalonia.Input.Key.K, "K" },
            { Avalonia.Input.Key.L, "L" },
            { Avalonia.Input.Key.M, "M" },
            { Avalonia.Input.Key.N, "N" },
            { Avalonia.Input.Key.O, "O" },
            { Avalonia.Input.Key.P, "P" },
            { Avalonia.Input.Key.Q, "Q" },
            { Avalonia.Input.Key.R, "R" },
            { Avalonia.Input.Key.S, "S" },
            { Avalonia.Input.Key.T, "T" },
            { Avalonia.Input.Key.U, "U" },
            { Avalonia.Input.Key.V, "V" },
            { Avalonia.Input.Key.W, "W" },
            { Avalonia.Input.Key.X, "X" },
            { Avalonia.Input.Key.Y, "Y" },
            { Avalonia.Input.Key.Z, "Z" },
            { Avalonia.Input.Key.D0, "0" },
            { Avalonia.Input.Key.D1, "1" },
            { Avalonia.Input.Key.D2, "2" },
            { Avalonia.Input.Key.D3, "3" },
            { Avalonia.Input.Key.D4, "4" },
            { Avalonia.Input.Key.D5, "5" },
            { Avalonia.Input.Key.D6, "6" },
            { Avalonia.Input.Key.D7, "7" },
            { Avalonia.Input.Key.D8, "8" },
            { Avalonia.Input.Key.D9, "9" },
            { Avalonia.Input.Key.OemTilde, "`" },
            { Avalonia.Input.Key.OemMinus, "-" },
            { Avalonia.Input.Key.OemPlus, "=" },
            { Avalonia.Input.Key.OemOpenBrackets, "[" },
            { Avalonia.Input.Key.OemCloseBrackets, "]" },
            { Avalonia.Input.Key.OemPipe, "\\" },
            { Avalonia.Input.Key.OemSemicolon, ";" },
            { Avalonia.Input.Key.OemQuotes, "'" },
            { Avalonia.Input.Key.OemComma, "," },
            { Avalonia.Input.Key.OemPeriod, "." },
            { Avalonia.Input.Key.OemQuestion, "/" },
            { Avalonia.Input.Key.Up, "Up" },
            { Avalonia.Input.Key.Down, "Down" },
            { Avalonia.Input.Key.Left, "Left" },
            { Avalonia.Input.Key.Right, "Right" },
            { Avalonia.Input.Key.LeftShift, "Shift (left)" },
            { Avalonia.Input.Key.LeftCtrl, "Ctrl (left)" },
            { Avalonia.Input.Key.LeftAlt, "Alt (left)" },
            { Avalonia.Input.Key.RightShift, "Shift (right)" },
            { Avalonia.Input.Key.RightCtrl, "Ctrl (right)" },
            { Avalonia.Input.Key.RightAlt, "Alt (right)" },
            { Avalonia.Input.Key.Space, "Space" },
            { Avalonia.Input.Key.Enter, "Enter" },
            { Avalonia.Input.Key.Tab, "Tab" },
            { Avalonia.Input.Key.Escape, "Esc" },
            { Avalonia.Input.Key.Back, "Backspace" },
            { Avalonia.Input.Key.Delete, "Delete" },
            { Avalonia.Input.Key.Insert, "Insert" },
            { Avalonia.Input.Key.Home, "Home" },
            { Avalonia.Input.Key.End, "End" },
            { Avalonia.Input.Key.PageUp, "PageUp" },
            { Avalonia.Input.Key.PageDown, "PageDown" },
            { Avalonia.Input.Key.F1, "F1" },
            { Avalonia.Input.Key.F2, "F2" },
            { Avalonia.Input.Key.F3, "F3" },
            { Avalonia.Input.Key.F4, "F4" },
            { Avalonia.Input.Key.F5, "F5" },
            { Avalonia.Input.Key.F6, "F6" },
            { Avalonia.Input.Key.F7, "F7" },
            { Avalonia.Input.Key.F8, "F8" },
            { Avalonia.Input.Key.F9, "F9" },
            { Avalonia.Input.Key.F10, "F10" },
            { Avalonia.Input.Key.F11, "F11" },
            { Avalonia.Input.Key.F12, "F12" },
            { Avalonia.Input.Key.NumPad0, "NumPad0" },
            { Avalonia.Input.Key.NumPad1, "NumPad1" },
            { Avalonia.Input.Key.NumPad2, "NumPad2" },
            { Avalonia.Input.Key.NumPad3, "NumPad3" },
            { Avalonia.Input.Key.NumPad4, "NumPad4" },
            { Avalonia.Input.Key.NumPad5, "NumPad5" },
            { Avalonia.Input.Key.NumPad6, "NumPad6" },
            { Avalonia.Input.Key.NumPad7, "NumPad7" },
            { Avalonia.Input.Key.NumPad8, "NumPad8" },
            { Avalonia.Input.Key.NumPad9, "NumPad9" },
            { Avalonia.Input.Key.Add, "NumPadAdd" },
            { Avalonia.Input.Key.Subtract, "NumPadSubtract" },
            { Avalonia.Input.Key.Multiply, "NumPadMultiply" },
            { Avalonia.Input.Key.Divide, "NumPadDivide" },
            { Avalonia.Input.Key.Decimal, "NumPadDecimal" },
            { Avalonia.Input.Key.PrintScreen, "PrintScreen" },
            { Avalonia.Input.Key.Pause, "Pause" }
        };

        internal static Dictionary<Avalonia.Input.KeyModifiers, string> InverseAvaloniaKeyModifiersMap = new Dictionary<Avalonia.Input.KeyModifiers, string>()
        {
            { Avalonia.Input.KeyModifiers.None, "None" },
            { Avalonia.Input.KeyModifiers.Shift, "Shift" },
            { Avalonia.Input.KeyModifiers.Control, "Ctrl" },
            { Avalonia.Input.KeyModifiers.Alt, "Alt" },
            { Avalonia.Input.KeyModifiers.Meta, "Meta" }
        };
    }

    public enum GlobalHotkeyCommandType
    {
        None,
        SwitchToAccountTab,
        SwitchToTradingTab,
        SwitchToAlgorithmsTab,
        SwitchToSettingsTab,
        SwitchToOpenOrdersTab,
        SwitchToOrderHistoryTab,
        SwitchToTradeHistoryTab,
        SwitchToChatTab,
        SwitchToNewsTab,
        CycleWindow,
        CancelAllOrders,
        SetWindowGroup1,
        SelectWindowGroup1,
        SetWindowGroup2,
        SelectWindowGroup2,
        SetWindowGroup3,
        SelectWindowGroup3,
        SetWindowGroup4,
        SelectWindowGroup4
    }

    public enum TraderHotkeyCommandType
    {
        None,
        IncrementPrice,
        DecrementPrice,
        IncrementQuantity,
        DecrementQuantity,
        NextOrderType,
        PrevOrderType,
        NextExchange,
        PrevExchange,
        SendBuyOrder,
        SendSellOrder,
        CancelLastOrder,
        CycleTab,
        SetTabGroup1,
        SetTabGroup2,
        SetTabGroup3,
        SetTabGroup4,
        SelectTabGroup1,
        SelectTabGroup2,
        SelectTabGroup3,
        SelectTabGroup4
    }

    public enum AccountHotkeyCommandType
    {
        None,
        Refresh
    }
}
