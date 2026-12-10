/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models.Utility;
using System;

namespace CrossExchange.Doyen.ViewModels.Utility
{
    /// <summary>
    /// Base ViewModel class that provides font scaling functionality.
    /// All ViewModels should inherit from this class to enable automatic font scaling.
    /// </summary>
    public abstract partial class FontScalableViewModel : ObservableObject, IFontScalable, IDisposable
    {
        private bool _disposed = false;

        [ObservableProperty]
        private double _largeFontSize = AppController.Instance.LargeFontSize;

        [ObservableProperty]
        private double _normalFontSize = AppController.Instance.NormalFontSize;

        [ObservableProperty]
        private double _smallFontSize = AppController.Instance.SmallFontSize;

        [ObservableProperty]
        private double _largeIconSize = AppController.Instance.LargeIconSize;

        [ObservableProperty]
        private double _normalIconSize = AppController.Instance.NormalIconSize;

        [ObservableProperty]
        private double _smallIconSize = AppController.Instance.SmallIconSize;

        [ObservableProperty]
        private double _largeButtonWidth = AppController.Instance.LargeButtonWidth;

        [ObservableProperty]
        private double _normalButtonWidth = AppController.Instance.NormalButtonWidth;

        [ObservableProperty]
        private double _smallButtonWidth = AppController.Instance.SmallButtonWidth;

        [ObservableProperty]
        private double _uiScale = 1.0;

        protected FontScalableViewModel()
        {
            if (!Avalonia.Controls.Design.IsDesignMode)
            {
                AppController.Instance.OnFontsResize += Instance_OnFontsResize;
                Instance_OnFontsResize(); // Initialize current font sizes
            }
        }

        private void Instance_OnFontsResize()
        {
            LargeIconSize = AppController.Instance.LargeIconSize;
            NormalIconSize = AppController.Instance.NormalIconSize;
            SmallIconSize = AppController.Instance.SmallIconSize;
            LargeFontSize = AppController.Instance.LargeFontSize;
            NormalFontSize = AppController.Instance.NormalFontSize;
            SmallFontSize = AppController.Instance.SmallFontSize;
            LargeButtonWidth = AppController.Instance.LargeButtonWidth;
            NormalButtonWidth = AppController.Instance.NormalButtonWidth;
            SmallButtonWidth = AppController.Instance.SmallButtonWidth;
            UiScale = AppController.Instance.Scale;
        }

        public virtual void Dispose()
        {
            if (!_disposed)
            {
                AppController.Instance.OnFontsResize -= Instance_OnFontsResize;
                _disposed = true;
            }
        }
    }
}
