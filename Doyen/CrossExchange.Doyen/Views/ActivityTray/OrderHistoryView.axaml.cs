/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Collections;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.ViewModels;
using SukiUI.Toasts;
using System;
using System.IO;
using System.Linq;

namespace CrossExchange.Doyen.Views
{
    internal partial class OrderHistoryView : GridFilterUserControl, IDoyenSingleInstanceView, IDisposable
    {
        private OrderHistoryViewModel? _viewModel => DataContext as OrderHistoryViewModel;

        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public string? InstanceKey => "OrderHistory";

        public bool RequireGetKey => false;

        public OrderHistoryView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (_viewModel == null) throw new Exception("OrderHistoryView must have a OrderHistoryViewModel as its DataContext.");
            KeyBindings.Add(new Avalonia.Input.KeyBinding()
            {
                Command = new RelayCommand(() => _viewModel.SaveLayout()),
                Gesture = KeyGesture.Parse("Ctrl+S")
            });
            KeyBindings.Add(new Avalonia.Input.KeyBinding()
            {
                Command = new RelayCommand(() => {
                    if (File.Exists("./test.json"))
                    {
                        _viewModel.LoadLayout(File.ReadAllText("./test.json"));
                    }
                }),
                Gesture = KeyGesture.Parse("Ctrl+L")
            });
            if (_gridFilterView == null) throw new Exception("OrderHistoryView must have a GridFilterView as a child.");
            if (_gridFilterViewModel == null) throw new Exception("OrderHistoryView must have a GridFilterViewModel as a child.");
            DataGrids.Add(dg_OrderHistory);
            _gridFilterViewModel.LoadFilterProperties(new DoyenOrder());
            OrderHistoryGridStackPanel.Children.Insert(0, _gridFilterView);
            _viewModel.OnExceptionThrown += OnExceptionThrown;
            _gridFilterViewModel.OnFilterChangedEvent += Gfvm_OnFilterChangedEvent;
            _viewModel.AvaloniaGridControl = this;
            _viewModel.InitializeLayout();
            ApplyDefaultSort();
        }

        private void OnExceptionThrown(string message)
        {
            NotificationController.Instance.Show($"Order History", message, Avalonia.Controls.Notifications.NotificationType.Warning);
        }

        private void Gfvm_OnFilterChangedEvent(GridFilter filter)
        {
            if (_viewModel == null) throw new Exception("AccountView must have a AccountViewModel as its DataContext.");
            _viewModel.UpdateGridFilter(filter);
        }

        private void ApplyDefaultSort()
        {
            DataGridSortDescription? realSortDescriptionBid = dg_OrderHistory.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals("OrderTime"));
            realSortDescriptionBid = DataGridSortDescription.FromPath("OrderTime", System.ComponentModel.ListSortDirection.Descending);
            dg_OrderHistory.CollectionView.SortDescriptions.Add(realSortDescriptionBid);
        }

        public void Dispose()
        {
            if (_viewModel != null && _gridFilterViewModel != null)
            {
                _viewModel.OnExceptionThrown -= OnExceptionThrown;
                _gridFilterViewModel.OnFilterChangedEvent -= Gfvm_OnFilterChangedEvent;
                _viewModel.Dispose();
            }
            if (_gridFilterViewModel != null)
            {
                _gridFilterViewModel.Dispose();
            }
            DataGrids.Clear();
            DataContext = null;
            _gridFilterView = null;
            _gridFilterViewModel = null;
        }

        public string GetKey(ObservableObject viewModel)
        {
            return "OrderHistory";
        }
    }
}