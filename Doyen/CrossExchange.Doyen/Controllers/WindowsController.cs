/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using CrossExchange.Doyen.Models;

namespace CrossExchange.Doyen.Controllers
{
    internal class WindowsController : IDisposable
    {
        private static WindowsController? _instance = new Lazy<WindowsController>(() => new WindowsController()).Value;
        internal static WindowsController Instance => _instance ??= new WindowsController();

        internal Dictionary<int, List<DoyenWindow>> WindowGroupToWindowsTable { get; set; } = new Dictionary<int, List<DoyenWindow>>();
        internal Dictionary<DoyenWindow, int> WindowToWindowGroupTable { get; set; } = new Dictionary<DoyenWindow, int>();
        private Dictionary<Window, DoyenWindow> _avaloniaWindowToDoyenWindowTable { get; set; } = new Dictionary<Window, DoyenWindow>();

        private SemaphoreSlim _tablesLock = new SemaphoreSlim(1, 1);

        internal int CurrentWindowGroup { get; private set; } = 0;
        internal DoyenUIContextType CurrentWindowContext { get; private set; } = DoyenUIContextType.Unknown;

        internal void AddWindow(int group, DoyenWindow window)
        {
            if (window.Window == null) throw new ArgumentNullException(nameof(window.Window), "Window cannot be null.");
            _tablesLock.Wait();
            try
            {
                window.Window.GotFocus += Window_GotFocus;
                if (!WindowGroupToWindowsTable.ContainsKey(group))
                {
                    WindowGroupToWindowsTable[group] = new List<DoyenWindow>();
                }
                if (!WindowToWindowGroupTable.ContainsKey(window))
                {
                    WindowGroupToWindowsTable[group].Add(window);
                    WindowToWindowGroupTable.Add(window, group);
                    _avaloniaWindowToDoyenWindowTable.Add(window.Window, window);
                }
                else
                {
                    // If the window is already in a group, remove it from that group
                    int oldGroup = WindowToWindowGroupTable[window];
                    if (oldGroup != group)
                    {
                        WindowGroupToWindowsTable[oldGroup].Remove(window);
                        WindowGroupToWindowsTable[group].Add(window);
                        WindowToWindowGroupTable[window] = group;
                    }
                }
            }
            finally
            {
                _tablesLock.Release();
            }
        }

        private void Window_GotFocus(object? sender, Avalonia.Input.GotFocusEventArgs e)
        {
            if (sender == null) throw new ArgumentNullException(nameof(sender), "Sender cannot be null.");
            Window? parentWindow = (Window)sender ?? throw new Exception("Sender is not a Window");
            if (_avaloniaWindowToDoyenWindowTable.TryGetValue(parentWindow, out DoyenWindow? doyenWindow))
            {
                Trace.WriteLine("Window got focus: " + doyenWindow.Title);
                if (CurrentWindowGroup != doyenWindow.Group)
                {
                    UpdateFocus(doyenWindow);
                }
            }
            else throw new Exception("Window not found in the table.");
        }

        internal void UpdateFocus(DoyenWindow window)
        {
            CurrentWindowContext = window.Context;
            CurrentWindowGroup = window.Group;
            Trace.WriteLine("Window context changed: " + window.Context);
        }

        internal void UpdateFocus(DoyenUIContextType context)
        {
            CurrentWindowContext = context;
            Trace.WriteLine("Window context changed: " + context);
        }

        internal void RemoveWindow(DoyenWindow window)
        {
            _tablesLock.Wait();
            try
            {
                if (window.Window == null) throw new InvalidOperationException("Window cannot be null.");
                window.Window.GotFocus -= Window_GotFocus;
                if (WindowToWindowGroupTable.ContainsKey(window))
                {
                    if (window.Window == null) throw new InvalidOperationException("Window cannot be null.");
                    int group = WindowToWindowGroupTable[window];
                    WindowGroupToWindowsTable[group].Remove(window);
                    WindowToWindowGroupTable.Remove(window);
                    window.Window.GotFocus -= Window_GotFocus;
                }
            }
            finally
            {
                _tablesLock.Release();
            }
        }

        public void Dispose()
        {
            foreach(var window in WindowGroupToWindowsTable.Values)
            {
                foreach(var w in window)
                {
                    if (w.Window != null)
                    {
                        w.Window.GotFocus -= Window_GotFocus;
                    }
                }
            }
        }
    }

    public enum DoyenUIContextType
    {
        Unknown,
        Global,
        Home,
        Account,
        Trading,
        Algorithms,
        Settings,
        ActivityTray
    };
}
