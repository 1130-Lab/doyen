/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Doyen.Views;
using SequelFilter;
using System;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class GridFilterEnabledViewModel : FontScalableTool, IGridFilterViewModel
    {
        public event GridFilterUpdatedHandler? GridFilterUpdated;
        public delegate void GridFilterUpdatedHandler(GridFilterEnabledViewModel sender, GridFilter newFilter);
        public GridFilterUserControl? AvaloniaGridControl { get; set; }
        public Action<string>? OnExceptionThrown { get; set; }
        public GridFilter GridFilter { get; set; } = new GridFilter();
        public ExecutableExpression? GridFilterExpression { get; set; } = null;
        public string? GridFilterString { get; set; } = null;

        // Font scaling properties
        [ObservableProperty]
        private double _largeFontSize = AppController.Instance.LargeFontSize;

        [ObservableProperty]
        private double _normalFontSize = AppController.Instance.NormalFontSize;

        [ObservableProperty]
        private double _smallFontSize = AppController.Instance.SmallFontSize;

        private bool _fontScalingInitialized = false;

        protected GridFilterEnabledViewModel()
        {
            if (!Avalonia.Controls.Design.IsDesignMode)
            {
                InitializeFontScaling();
            }
        }

        private void InitializeFontScaling()
        {
            if (!_fontScalingInitialized)
            {
                AppController.Instance.OnFontsResize += Instance_OnFontsResize;
                Instance_OnFontsResize(); // Initialize current font sizes
                _fontScalingInitialized = true;
            }
        }

        private void Instance_OnFontsResize()
        {
            LargeFontSize = AppController.Instance.LargeFontSize;
            NormalFontSize = AppController.Instance.NormalFontSize;
            SmallFontSize = AppController.Instance.SmallFontSize;
        }

        public void UpdateGridFilter(GridFilter newFilter)
        {
            try
            {
                GridFilterUpdated?.Invoke(this, newFilter);
                GridFilter = newFilter;
                GridFilterString = GridFilter.GetFilterString();
                if (string.IsNullOrEmpty(GridFilterString) || GridFilterString.Equals("() "))
                {
                    GridFilterExpression = null;
                }
                else
                {
                    GridFilterExpression = SequelFilterParser.Parse(GridFilterString);
                }
                ApplyGridFilter();
            }
            catch
            {
                OnExceptionThrown?.Invoke("There is an error in the given filter. Please try again.");
            }
        }

        public virtual void ApplyGridFilter()
        {
            throw new NotImplementedException();
        }

        public virtual new void Dispose()
        {
            if (_fontScalingInitialized)
            {
                AppController.Instance.OnFontsResize -= Instance_OnFontsResize;
                _fontScalingInitialized = false;
            }
        }
    }
}
