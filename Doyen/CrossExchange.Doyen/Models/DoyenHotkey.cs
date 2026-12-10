/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Text.Json.Serialization;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;

namespace CrossExchange.Doyen.Models
{
    public class DoyenHotkey
    {
        public DoyenUIContextType? Context { get; set; }
        public TraderHotkeyCommandType TraderHotkeyCommand { get; set; } = TraderHotkeyCommandType.None;
        public AccountHotkeyCommandType AccountHotkeyCommand { get; set; } = AccountHotkeyCommandType.None;
        public GlobalHotkeyCommandType GlobalHotkeyCommand { get; set; } = GlobalHotkeyCommandType.None;
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Modifier { get; set; }
        public string? Key { get; set; }

        private Avalonia.Input.Key _avaloniaKey = Avalonia.Input.Key.None;
        [JsonIgnore]
        public Avalonia.Input.Key AvaloniaKey
        {
            get
            {
                if(Key != null)
                {
                    _avaloniaKey = HotkeysHelper.AvaloniaKeyMap[Key];
                }
                return _avaloniaKey;
            }
        }

        private Avalonia.Input.KeyModifiers _avaloniaModifier = Avalonia.Input.KeyModifiers.None;
        [JsonIgnore]
        public Avalonia.Input.KeyModifiers AvaloniaModifier
        {
            get
            {
                if (Modifier != null)
                {
                    _avaloniaModifier = HotkeysHelper.AvaloniaKeyModifiersMap[Modifier];
                }
                return _avaloniaModifier;
            }
        }
    }
}
