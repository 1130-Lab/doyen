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
    internal partial class TradeHistoryView : GridFilterUserControl, IDoyenSingleInstanceView, IDisposable
    {
        private TradeHistoryViewModel? _viewModel => DataContext as TradeHistoryViewModel;

        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }
        public string? InstanceKey => "TradeHistory";
        public bool RequireGetKey => false;

        public TradeHistoryView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (_viewModel == null) throw new Exception("TradeHistoryView must have a TradeHistoryViewModel as its DataContext.");
            if (_gridFilterView == null) throw new Exception("TradeHistoryView must have a GridFilterView as a child.");
            if (_gridFilterViewModel == null) throw new Exception("TradeHistoryView must have a GridFilterViewModel as a child.");
            DataGrids.Add(dg_TradeHistory);
            _gridFilterViewModel.LoadFilterProperties(new DoyenTrade());
            TradeHistoryGridStackPanel.Children.Insert(0, _gridFilterView);
            _viewModel.OnExceptionThrown += OnExceptionThrown;
            _gridFilterViewModel.OnFilterChangedEvent += Gfvm_OnFilterChangedEvent;
            _viewModel.AvaloniaGridControl = this;
            _viewModel.InitializeLayout();
            ApplyDefaultSort();
        }

        private void OnExceptionThrown(string message)
        {
            NotificationController.Instance.Show($"Trade History", message, Avalonia.Controls.Notifications.NotificationType.Warning);
        }

        private void Gfvm_OnFilterChangedEvent(GridFilter filter)
        {
            if (_viewModel == null) throw new Exception("TradeHistoryView must have a TradeHistoryViewModel as its DataContext.");
            _viewModel.UpdateGridFilter(filter);
        }

        private void ApplyDefaultSort()
        {
            DataGridSortDescription? realSortDescriptionBid = dg_TradeHistory.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals("Timestamp"));
            realSortDescriptionBid = DataGridSortDescription.FromPath("Timestamp", System.ComponentModel.ListSortDirection.Descending);
            dg_TradeHistory.CollectionView.SortDescriptions.Add(realSortDescriptionBid);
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
            return "TradeHistory";
        }
    }
}