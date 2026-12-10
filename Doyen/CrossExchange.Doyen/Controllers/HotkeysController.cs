/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using CrossExchange.Doyen.Services;

namespace CrossExchange.Doyen.Controllers
{
    internal class HotkeysController
    {
        private static HotkeysController? _instance = new Lazy<HotkeysController>(() => new HotkeysController()).Value;
        internal static HotkeysController Instance => _instance ??= new HotkeysController();

        internal event HotkeysUpdate? HotkeysUpdateEvent;
        internal delegate void HotkeysUpdate();

        internal void NotifyHotkeysUpdated()
        {
            HotkeysUpdateEvent?.Invoke();
        }

        /// <summary>
        /// Gets the centralized hotkey service for direct access to registration/unregistration.
        /// </summary>
        internal HotkeyService HotkeyService => Services.HotkeyService.Instance;
    }
}
