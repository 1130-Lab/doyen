/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels.Utility;
using SukiUI.Dialogs;
using SukiUI.Toasts;
using System;
using System.Reflection;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class MainWindowModel : FontScalableViewModel
    {
        [ObservableProperty]
        private SukiToastManager? _toastManager = new SukiToastManager();

        [ObservableProperty]
        private SukiDialogManager? _dialogManager = new SukiDialogManager();

        public MainWindowModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
        }
    }
}
