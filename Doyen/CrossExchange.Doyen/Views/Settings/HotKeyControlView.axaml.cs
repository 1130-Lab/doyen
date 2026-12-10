/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using CrossExchange.Doyen.ViewModels;
using System;

namespace CrossExchange.Doyen.Views
{
    internal partial class HotKeySettingControlView : UserControl, IDisposable
    {
        internal HotKeyControlViewModel? ViewModel => DataContext as HotKeyControlViewModel;

        public HotKeySettingControlView()
        {
            InitializeComponent();
        }

        public void Dispose()
        {
            if (ViewModel != null)
            {
                ViewModel.Dispose();
            }
        }
    }
}