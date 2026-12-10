/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Dock.Model.Mvvm.Controls;
using System;

namespace CrossExchange.Doyen.Models
{
    internal class FloatableDock : Tool
    {
        public event SendMeHome? SendMeHomeEvent;
        public delegate void SendMeHome(FloatableDock dock);

        internal bool RequiresReload { get; set; } = false;
        internal bool IsHome { get; private set; } = true;
        internal ToolDock? HomeDock { get; set; }

        private string? _homeKey;
        internal string HomeKey
        {
            get => _homeKey ?? throw new InvalidOperationException("HomeKey must be set before using this property.");
            set
            {
                _homeKey = value;
                WindowKey = value;
                CanFloat = true;
            }
        }
        private string? _windowKey;
        internal string WindowKey
        {
            get => _windowKey ?? throw new InvalidOperationException("WindowKey must be set before using this property.");
            set
            {
                if (_windowKey != value)
                {
                    bool init = _windowKey == null;
                    _windowKey = value;
                    IsHome = _windowKey == HomeKey;
                    CanClose = !IsHome;
                    CanFloat = IsHome;
                    HasWindowChanged = true;
                    if (!init)
                    {
                        RequiresReload = true;
                    }
                }
            }
        }

        internal bool HasWindowChanged { get; set; }

        public override bool OnClose()
        {
            SendMeHomeEvent?.Invoke(this);
            return base.OnClose();
        }

        public virtual void Reload()
        {
            throw new NotImplementedException("Reload method must be implemented in derived classes.");
        }
    }
}
