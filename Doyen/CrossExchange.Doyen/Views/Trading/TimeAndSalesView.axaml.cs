/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Linq;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{
    internal partial class TimeAndSalesView : GridFilterUserControl, IDoyenSingleInstanceView, IDisposable
    {
        private TimeAndSalesViewModel? _viewModel => DataContext as TimeAndSalesViewModel;

        public string? InstanceKey { get; private set; }
        public bool RequireGetKey => true;
        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public TimeAndSalesView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            if (_gridFilterView == null) throw new Exception("TimeAndSalesView must have a GridFilterView as a child.");
            if (_gridFilterViewModel == null) throw new Exception("TimeAndSalesView must have a GridFilterViewModel as a child.");
            if (_viewModel == null) throw new Exception("TimeAndSalesView must have a TimeAndSalesViewModel as its DataContext.");
            DataGrids.Add(dg_TimeAndSales);
            _gridFilterViewModel.LoadFilterProperties(new DoyenTrade());
            TimeAndSalesGridStackPanel.Children.Insert(0, _gridFilterView);
            _gridFilterViewModel.OnFilterChangedEvent += Gfvm_OnFilterChangedEvent;
            _viewModel.AvaloniaGridControl = this;
            _viewModel.KeyBindingAddedEvent += _viewModel_KeyBindingAddedEvent;
            _viewModel.OnDisposedEvent += Dispose;

            _viewModel.InitializeLayout();

            ApplyDefaultSort();
        }

        private void _viewModel_KeyBindingAddedEvent(Avalonia.Input.KeyBinding keybinding)
        {
            KeyBindings.Add(keybinding);
        }

        private void Gfvm_OnFilterChangedEvent(GridFilter filter)
        {
            if (_viewModel == null) throw new Exception("DepthOfBookView must have a DepthOfBookViewModel as its DataContext.");
            _viewModel.UpdateGridFilter(filter);
        }

        private void ApplyDefaultSort()
        {
            DataGridSortDescription? realSortDescriptionBid = dg_TimeAndSales.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals("Timestamp"));
            realSortDescriptionBid = DataGridSortDescription.FromPath("Timestamp", System.ComponentModel.ListSortDirection.Descending);
            dg_TimeAndSales.CollectionView.SortDescriptions.Add(realSortDescriptionBid);
        }

        public string GetKey(ObservableObject viewModel)
        {
            if (viewModel is TimeAndSalesViewModel timeAndSalesViewModel)
            {
                InstanceKey = $"{nameof(TimeAndSalesView)}_{timeAndSalesViewModel.Symbol}";
                return InstanceKey;
            }
            throw new InvalidOperationException("The provided view model is not of type TimeAndSalesViewModel.");
        }

        public void Dispose()
        {
            if (_viewModel != null)
            {
                _viewModel.KeyBindingAddedEvent -= _viewModel_KeyBindingAddedEvent;
            }
            if (_gridFilterViewModel != null)
            {
                _gridFilterViewModel.OnFilterChangedEvent -= Gfvm_OnFilterChangedEvent;
                _gridFilterViewModel.Dispose();
            }
            if (_gridFilterView != null)
            {
                _gridFilterView.Dispose();
            }
            DataGrids.Clear();
            OnDeletedEvent?.Invoke(this);
        }
    }
}