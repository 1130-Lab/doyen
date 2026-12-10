/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{
    internal partial class SymbolTraderView : UserControl, IDoyenSingleInstanceView
    {
        private SymbolTraderViewModel? _viewModel => DataContext as SymbolTraderViewModel;
        private const string HotkeyContext = "Trader";

        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public string? InstanceKey { get; private set; }

        public bool RequireGetKey => true;

        public SymbolTraderView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (_viewModel == null)
            {
                throw new Exception("SymbolTraderView must have a SymbolTraderViewModel as its DataContext.");
            }
            _viewModel.DockableAddedEvent += _viewModel_DockableAddedEvent;
            _viewModel.HotkeysUpdateEvent += LoadHotkeys;
            LoadHotkeys();
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            base.OnUnloaded(e);
            Cleanup();
        }

        private void _viewModel_DockableAddedEvent(object sender, Dock.Model.Core.Events.DockableAddedEventArgs args)
        {
            DockHelper.RemoveDockableMargin(this);
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);            
            DockHelper.RemoveDockableMargin(this);
        }

        private void LoadHotkeys()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            
            if (_viewModel == null)
                throw new Exception("SymbolTraderView must have a SymbolTraderViewModel as its DataContext.");
            
            string contextKey = $"{HotkeyContext}_{_viewModel.Symbol}";
            HotkeysController.Instance.HotkeyService.UnregisterAllInContext(contextKey);
            
            foreach (DoyenHotkey traderHotkey in ConfigurationController.Instance.HotkeyConfiguration.TraderHotKeys)
            {
                var command = _viewModel.GetCommand(traderHotkey.TraderHotkeyCommand);
                if (command != null)
                {
                    HotkeysController.Instance.HotkeyService.RegisterHotkey(
                        traderHotkey.AvaloniaKey,
                        traderHotkey.AvaloniaModifier,
                        command,
                        contextKey
                    );
                }
            }
        }

        private void Cleanup()
        {
            if (_viewModel == null) return;
            
            string contextKey = $"{HotkeyContext}_{_viewModel.Symbol}";
            HotkeysController.Instance.HotkeyService.UnregisterAllInContext(contextKey);
            
            _viewModel.DockableAddedEvent -= _viewModel_DockableAddedEvent;
            _viewModel.HotkeysUpdateEvent -= LoadHotkeys;
        }

        public string GetKey(ObservableObject viewModel)
        {
            if (viewModel != null && viewModel is SymbolTraderViewModel trader)
            {
                InstanceKey = $"{nameof(SymbolTraderViewModel)}_{trader.Symbol}";
                return InstanceKey;
            }
            throw new InvalidOperationException("The provided view model is not of type SymbolTraderViewModel.");
        }
    }
}
