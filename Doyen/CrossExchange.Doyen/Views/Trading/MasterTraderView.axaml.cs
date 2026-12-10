/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;

namespace CrossExchange.Doyen.Views
{
    internal partial class MasterTraderView : UserControl
    {
        private static bool _isInitialized = false;
        public MasterTraderView()
        {
            InitializeComponent();
        }

        protected override void OnGotFocus(GotFocusEventArgs e)
        {
            base.OnGotFocus(e);
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.Trading);
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (!_isInitialized)
            {
                _isInitialized = true;
                LayoutsController.Instance.LoadLayout(nameof(SymbolTabControlLayout));
            }
        }
    }
}