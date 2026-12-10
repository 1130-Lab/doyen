/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Serilog;

namespace CrossExchange.Doyen.Services
{
    /// <summary>
    /// Central, in-app hotkey registry. Cross-platform (within app focus).
    /// For system-wide/global hotkeys use a native hook library such as SharpHook.
    /// </summary>
    internal sealed class HotkeyService : IDisposable
    {
        private static readonly ILogger _logger = Log.ForContext<HotkeyService>();
        private readonly object _sync = new object();
        private readonly Dictionary<HotkeyKey, (ICommand Command, string? Context)> _map = new Dictionary<HotkeyKey, (ICommand, string?)>();
        private Window? _attachedWindow;

        internal static HotkeyService Instance { get; } = new HotkeyService();

        private HotkeyService()
        {
            _logger.Debug("HotkeyService instance created");
        }

        /// <summary>
        /// Attaches the hotkey service to a main window to listen for key events.
        /// </summary>
        public void AttachToMainWindow(Window mainWindow)
        {
            if (mainWindow == null) throw new ArgumentNullException(nameof(mainWindow));
            
            if (_attachedWindow != null)
            {
                _logger.Debug("Detaching from previous window");
                _attachedWindow.KeyDown -= OnWindowKeyDown;
            }
            
            _attachedWindow = mainWindow;
            _attachedWindow.KeyDown += OnWindowKeyDown;
            _logger.Information("HotkeyService attached to main window");
        }

        /// <summary>
        /// Detaches the hotkey service from the current window.
        /// </summary>
        public void Detach()
        {
            if (_attachedWindow != null)
            {
                _logger.Debug("Detaching from window");
                _attachedWindow.KeyDown -= OnWindowKeyDown;
                _attachedWindow = null;
            }
        }

        /// <summary>
        /// Registers a hotkey with the service.
        /// </summary>
        /// <param name="key">The key to register</param>
        /// <param name="modifiers">Key modifiers (Ctrl, Shift, Alt, etc.)</param>
        /// <param name="command">Command to execute when hotkey is pressed</param>
        /// <param name="context">Optional context/scope for the hotkey (e.g., view name)</param>
        /// <returns>True if registered successfully, false if conflict exists</returns>
        public bool RegisterHotkey(Key key, KeyModifiers modifiers, ICommand command, string? context = null)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            
            var hk = new HotkeyKey(key, modifiers);
            lock (_sync)
            {
                if (_map.ContainsKey(hk))
                {
                    _logger.Warning("Hotkey conflict: {Key}+{Modifiers} already registered", key, modifiers);
                    return false;
                }
                _map[hk] = (command, context);
                _logger.Debug("Registered hotkey: {Key}+{Modifiers} for context: {Context}", key, modifiers, context ?? "Global");
                return true;
            }
        }

        /// <summary>
        /// Unregisters a specific hotkey.
        /// </summary>
        public bool UnregisterHotkey(Key key, KeyModifiers modifiers)
        {
            var hk = new HotkeyKey(key, modifiers);
            lock (_sync)
            {
                bool removed = _map.Remove(hk);
                if (removed)
                {
                    _logger.Debug("Unregistered hotkey: {Key}+{Modifiers}", key, modifiers);
                }
                return removed;
            }
        }

        /// <summary>
        /// Unregisters all hotkeys registered for a specific context.
        /// </summary>
        /// <param name="context">The context to clear (e.g., view name)</param>
        public void UnregisterAllInContext(string context)
        {
            if (string.IsNullOrEmpty(context)) return;
            
            lock (_sync)
            {
                var keys = _map.Where(kv => string.Equals(kv.Value.Context, context, StringComparison.OrdinalIgnoreCase))
                               .Select(kv => kv.Key)
                               .ToList();
                
                foreach (HotkeyKey k in keys)
                {
                    _map.Remove(k);
                }
                
                if (keys.Count > 0)
                {
                    _logger.Debug("Unregistered {Count} hotkeys for context: {Context}", keys.Count, context);
                }
            }
        }

        /// <summary>
        /// Gets all registered hotkeys with their contexts.
        /// </summary>
        public IReadOnlyDictionary<(Key Key, KeyModifiers Modifiers), string?> GetRegisteredHotkeys()
        {
            lock (_sync)
            {
                return _map.ToDictionary(
                    kv => (kv.Key.Key, kv.Key.Modifiers),
                    kv => kv.Value.Context
                );
            }
        }

        private void OnWindowKeyDown(object? sender, KeyEventArgs e)
        {
            if (e == null) return;
            
            Key key = e.Key;
            KeyModifiers modifiers = e.KeyModifiers;

            var lookup = new HotkeyKey(key, modifiers);
            (ICommand Command, string? Context) pair;
            
            lock (_sync)
            {
                if (!_map.TryGetValue(lookup, out pair))
                {
                    return;
                }
            }

            var command = pair.Command;
            if (command == null) return;

            _logger.Debug("Hotkey triggered: {Key}+{Modifiers} for context: {Context}", key, modifiers, pair.Context ?? "Global");

            // Ensure execution on Avalonia UI thread
            Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    if (command.CanExecute(null))
                    {
                        command.Execute(null);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Error executing hotkey command for {Key}+{Modifiers}", key, modifiers);
                }
            }, DispatcherPriority.Background);

            e.Handled = true;
        }

        public void Dispose()
        {
            _logger.Debug("Disposing HotkeyService");
            Detach();
            lock (_sync)
            {
                _map.Clear();
            }
        }

        private readonly struct HotkeyKey : IEquatable<HotkeyKey>
        {
            public Key Key { get; }
            public KeyModifiers Modifiers { get; }

            public HotkeyKey(Key key, KeyModifiers modifiers)
            {
                Key = key;
                Modifiers = modifiers;
            }

            public bool Equals(HotkeyKey other) => Key == other.Key && Modifiers == other.Modifiers;
            public override bool Equals(object? obj) => obj is HotkeyKey other && Equals(other);
            public override int GetHashCode() => HashCode.Combine(Key, Modifiers);

            public override string ToString() => $"{Modifiers}+{Key}";
        }
    }
}
