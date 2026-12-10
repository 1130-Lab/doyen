/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Collections;
using Avalonia.Input;
using Avalonia.Interactivity;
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
    internal partial class OpenOrdersView : GridFilterUserControl, IDoyenSingleInstanceView
    {
        private OpenOrdersViewModel? _viewModel => DataContext as OpenOrdersViewModel;

        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public string? InstanceKey => "OpenOrders";
        public bool RequireGetKey => false;

        public OpenOrdersView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            KeyBindings.Add(new Avalonia.Input.KeyBinding()
            {
                Command = new RelayCommand(() => _viewModel!.SaveLayout()),
                Gesture = KeyGesture.Parse("Ctrl+S")
            });
            KeyBindings.Add(new Avalonia.Input.KeyBinding()
            {
                Command = new RelayCommand(() => {
                    if (File.Exists("./test.json"))
                    {
                        _viewModel!.LoadLayout(File.ReadAllText("./test.json"));
                    }
                }),
                Gesture = KeyGesture.Parse("Ctrl+L")
            });
            if (_gridFilterView == null) throw new Exception("OpenOrdersView must have a GridFilterView as a child.");
            if (_gridFilterViewModel == null) throw new Exception("OpenOrdersView must have a GridFilterViewModel as a child.");
            if (_viewModel == null) throw new Exception("OpenOrdersView must have a OpenOrdersViewModel as its DataContext.");
            DataGrids.Add(dg_openOrdersDataGrid);
            _gridFilterViewModel.LoadFilterProperties(new DoyenOrder());
            OpenOrdersGridStackPanel.Children.Insert(0, _gridFilterView);
            _gridFilterViewModel.OnFilterChangedEvent += Gfvm_OnFilterChangedEvent;
            _viewModel.AvaloniaGridControl = this;
            _viewModel.OnExceptionThrown += OnExceptionThrown;
            _viewModel.InitializeLayout();
            ApplyDefaultSort();
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            base.OnUnloaded(e);
            Cleanup();
        }

        private void Gfvm_OnFilterChangedEvent(GridFilter filter)
        {
            if (_viewModel == null) throw new Exception("AccountView must have a AccountViewModel as its DataContext.");
            _viewModel.UpdateGridFilter(filter);
        }

        private void OnExceptionThrown(string message)
        {
            if (ConfigurationController.Instance.AppConfiguration.ErrorSoundEnabled)
            {
                AudioController.Instance.Play("Error");
            }
            AppController.Instance.ToastManager.CreateSimpleInfoToast()
                .WithTitle("Error")
                .WithContent(message)
                .Queue();
        }

        private void ApplyDefaultSort()
        {
            DataGridSortDescription? realSortDescriptionBid = dg_openOrdersDataGrid.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals("OrderTime"));
            realSortDescriptionBid = DataGridSortDescription.FromPath("OrderTime", System.ComponentModel.ListSortDirection.Descending);
            dg_openOrdersDataGrid.CollectionView.SortDescriptions.Add(realSortDescriptionBid);
        }

        private void Cleanup()
        {
            if (_gridFilterViewModel != null)
            {
                _gridFilterViewModel.OnFilterChangedEvent -= Gfvm_OnFilterChangedEvent;
            }
            
            if (_viewModel != null)
            {
                _viewModel.OnExceptionThrown -= OnExceptionThrown;
            }
            
            if (_gridFilterView != null)
            {
                _gridFilterView.Dispose();
            }
            
            DataGrids.Clear();
            OnDeletedEvent?.Invoke(this);
        }

        public string GetKey(ObservableObject viewModel)
        {
            return "OpenOrders";
        }
    }
}