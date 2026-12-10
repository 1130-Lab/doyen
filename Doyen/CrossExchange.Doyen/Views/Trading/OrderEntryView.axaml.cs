/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{
    internal partial class OrderEntryView : UserControl, IDoyenSingleInstanceView
    {
        private OrderEntryViewModel? _viewModel => DataContext as OrderEntryViewModel;
        public string? InstanceKey { get; private set; }
        public bool RequireGetKey => true;
        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public OrderEntryView()
        {
            InitializeComponent();
            lbl_CurrentBaseBalance.PointerPressed += Lbl_CurrentBaseBalance_PointerPressed;
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            if (_viewModel == null) throw new Exception("OrderEntryView must have a OrderEntryViewModel as its DataContext.");
            _viewModel.KeyBindingAddedEvent += _viewModel_KeyBindingAddedEvent;
            _viewModel.OnDisposedEvent += Cleanup;
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            base.OnUnloaded(e);
            Cleanup();
        }

        private void _viewModel_KeyBindingAddedEvent(KeyBinding keybinding)
        {
            KeyBindings.Add(keybinding);
        }

        private void Lbl_CurrentBaseBalance_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            var orderEntryViewModel = DataContext as OrderEntryViewModel;
            if (orderEntryViewModel == null)
            {
                throw new InvalidOperationException("OrderEntryView must have a OrderEntryViewModel as its DataContext.");
            }
            orderEntryViewModel.CurrentBaseBalanceClicked();
        }

        public string GetKey(ObservableObject viewModel)
        {
            if(viewModel is OrderEntryViewModel orderEntryViewModel)
            {
                InstanceKey = $"{nameof(OrderEntryView)}_{orderEntryViewModel.CurrentSymbol}";
                return InstanceKey;
            }
            throw new InvalidOperationException("The provided view model is not of type OrderEntryViewModel.");
        }

        private void Cleanup()
        {
            if (_viewModel != null)
            {
                _viewModel.OnDisposedEvent -= Cleanup;
                _viewModel.KeyBindingAddedEvent -= _viewModel_KeyBindingAddedEvent;
            }
            
            lbl_CurrentBaseBalance.PointerPressed -= Lbl_CurrentBaseBalance_PointerPressed;
            OnDeletedEvent?.Invoke(this);
        }

        private void txt_PointerReleased_BaseBalance(object? sender, Avalonia.Input.PointerReleasedEventArgs e)
        {
            if(_viewModel == null)
            {
                throw new InvalidOperationException("OrderEntryView must have a OrderEntryViewModel as its DataContext.");
            }
            if(_viewModel.CurrentBaseBalance == null)
            {
                _viewModel.CurrentBaseBalance = "0";
            }
            _viewModel.SetOrderQuantity(decimal.Parse(_viewModel.CurrentBaseBalance));
        }

        private void txt_PointerReleased_QuoteBalance(object? sender, Avalonia.Input.PointerReleasedEventArgs e)
        {
            if(_viewModel == null)
            {
                throw new InvalidOperationException("OrderEntryView must have a OrderEntryViewModel as its DataContext.");
            }
            if(_viewModel.CurrentQuoteBalance == null)
            {
                _viewModel.CurrentQuoteBalance = "0";
            }
            _viewModel.SetOrderQuantityFromNotional(decimal.Parse(_viewModel.CurrentQuoteBalance));
        }
    }
}