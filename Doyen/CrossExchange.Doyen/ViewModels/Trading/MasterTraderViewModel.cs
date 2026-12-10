/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Views;
using Dock.Model.Mvvm.Controls;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class MasterTraderViewModel : Tool, IAsyncDisposable
    {
        [ObservableProperty]
        private object? _symbolSelectionControl;

        [ObservableProperty]
        private object? _tabControl;

        // Font scaling properties
        [ObservableProperty]
        private double _largeFontSize = AppController.Instance.LargeFontSize;

        [ObservableProperty]
        private double _normalFontSize = AppController.Instance.NormalFontSize;

        [ObservableProperty]
        private double _smallFontSize = AppController.Instance.SmallFontSize;

        private bool _fontScalingInitialized = false;

        private DoyenTabControlViewModel _tabControlViewModel => (TabControl as DoyenTabControlView)?.DataContext as DoyenTabControlViewModel ?? throw new InvalidOperationException($"{nameof(MasterTraderViewModel)} TabControl is not of type {nameof(DoyenTabControlView)}.");
        private SymbolSelectionViewModel _symbolSelectionViewModel => (SymbolSelectionControl as SymbolSelectionView)?.DataContext as SymbolSelectionViewModel ?? throw new InvalidOperationException($"{nameof(MasterTraderViewModel)} TabControl is not of type {nameof(DoyenTabControlView)}.");

        public MasterTraderViewModel()
        {
            if (!Avalonia.Controls.Design.IsDesignMode)
            {
                InitializeFontScaling();
            }
            
            SymbolSelectionControl = new SymbolSelectionView();
            TabControl = new DoyenTabControlView();
            if (SymbolSelectionControl is null) throw new InvalidOperationException($"{nameof(MasterTraderViewModel)} SymbolSelectionControl is null.");
            _symbolSelectionViewModel.SymbolSelectedEvent += SymbolSelectionControl_SymbolSelectedEvent;
            _tabControlViewModel.TabCreatedEvent += _tabControlViewModel_TabCreatedEvent;
            _tabControlViewModel.TabDeletedEvent += _tabControlViewModel_TabDeletedEvent;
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

        private void _tabControlViewModel_TabCreatedEvent(DoyenSymbolTab tabHeaderView)
        {
            if (tabHeaderView.Symbol != null)
            {
                _symbolSelectionViewModel.SetSymbolActive(tabHeaderView.Symbol);
            }
        }

        private void _tabControlViewModel_TabDeletedEvent(DoyenSymbolTab tabHeaderView)
        {
            if (tabHeaderView.Symbol != null)
            {
                _symbolSelectionViewModel.SetSymbolInactive(tabHeaderView.Symbol);
            }
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
        }

        private async void SymbolSelectionControl_SymbolSelectedEvent(string symbol)
        {
            if(TabControl is null) throw new InvalidOperationException($"{nameof(MasterTraderViewModel)} TabControl is null.");
            await _tabControlViewModel.AddTab(symbol);
        }

        public async ValueTask DisposeAsync()
        {
            if (_fontScalingInitialized)
            {
                AppController.Instance.OnFontsResize -= Instance_OnFontsResize;
                _fontScalingInitialized = false;
            }
            
            if (_symbolSelectionViewModel != null)
            {
                _symbolSelectionViewModel.SymbolSelectedEvent -= SymbolSelectionControl_SymbolSelectedEvent;
            }
            await _tabControlViewModel.DisposeAsync();
        }
    }
}
