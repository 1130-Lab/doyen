/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;

namespace CrossExchange.Doyen.Controllers
{
    internal class SymbolsController
    {
        private static SymbolsController? _instance = new Lazy<SymbolsController>(() => new SymbolsController()).Value;
        internal static SymbolsController Instance => _instance ??= new SymbolsController();

        internal event SymbolsUpdate? SymbolsUpdateEvent;
        internal delegate void SymbolsUpdate();

        internal void NotifySymbolsUpdated()
        {
            SymbolsUpdateEvent?.Invoke();
        }
    }
}
