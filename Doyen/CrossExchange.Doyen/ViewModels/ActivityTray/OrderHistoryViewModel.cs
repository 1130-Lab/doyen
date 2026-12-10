/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using SequelFilter;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class OrderHistoryViewModel : GridFilterEnabledViewModel, ISerializedLayout, IDisposable
    {
        private const int PageSize = 100;

        public DoyenLayout? CurrentLayout { get; set; }

        private readonly ConcurrentDictionary<string, DoyenOrder> _historicalOrdersTable = new();

        [ObservableProperty]
        private ObservableCollection<DoyenOrder> _historicalOrdersData = new ObservableCollection<DoyenOrder>();

        [ObservableProperty]
        private string _ordersShowingText = "0/0 orders";

        [ObservableProperty]
        private bool _canLoadMore = false;

        private int _visibleCount = PageSize;

        public OrderHistoryViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            LayoutsController.Instance.AddControl(nameof(OrderHistoryLayout), this);
            AccountsController.Instance.AccountUpdatedEvent += AccountController_ExchangesUpdatedEvent;
            AccountController_ExchangesUpdatedEvent();
        }

        private void AccountController_ExchangesUpdatedEvent()
        {
            _historicalOrdersTable.Clear();
            _visibleCount = PageSize;

            Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
            {
                HistoricalOrdersData.Clear();
                OrdersShowingText = "0/0 orders";
                CanLoadMore = false;
            });

            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.ExchangeClient != null)
                {
                    account.ExchangeClient.UserOrderUpdatedEvent += ExchangeClient_UserOrderUpdatedEvent;

                    var snapshot = account.ExchangeClient.Orders.Values.ToArray();
                    _ = Task.Run(() =>
                    {
                        foreach (var order in snapshot)
                            AddToBackingStore(order);

                        Avalonia.Threading.Dispatcher.UIThread.Invoke(ApplyGridFilter);
                    });
                }
            }
        }

        private void ExchangeClient_UserOrderUpdatedEvent(DoyenOrder order)
        {
            UpdateOrderHistory(order);
        }

        private void UpdateOrderHistory(DoyenOrder order)
        {
            if (!order.TerminalStatus) return;
            if (!AddToBackingStore(order)) return;

            Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
            {
                if (GridFilterExpression == null || GridFilterExpression.Matches(order))
                {
                    if (!HistoricalOrdersData.Contains(order))
                    {
                        HistoricalOrdersData.Add(order);
                        if (HistoricalOrdersData.Count > _visibleCount)
                            _visibleCount = HistoricalOrdersData.Count;
                    }
                }
                RefreshShowingText();
            });
        }

        // Inserts a terminal order into the thread-safe backing store.
        // Returns true if the order was new, false if it was already present.
        private bool AddToBackingStore(DoyenOrder order)
        {
            if (!order.TerminalStatus) return false;
            return _historicalOrdersTable.TryAdd(order.GetKey(), order);
        }

        [RelayCommand]
        private void LoadMoreOrders()
        {
            _visibleCount += PageSize;
            ApplyGridFilter();
        }

        public string SaveLayout()
        {
            if (AvaloniaGridControl == null)
            {
                Trace.WriteLine($"[{nameof(OrderHistoryViewModel)}] was not initialized.");
                return string.Empty;
            }
            OrderHistoryLayout layout = new OrderHistoryLayout();
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.ApplyFilterGridLayout(grid, GridFilter, layout);
            }
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string layout)
        {
            OrderHistoryLayout? ohLayout = JsonSerializer.Deserialize<OrderHistoryLayout>(layout);
            if (ohLayout == null) throw new InvalidOperationException($"{nameof(OrderHistoryViewModel)} Layout is null.");
            CurrentLayout = ohLayout;
        }

        internal void InitializeLayout()
        {
            if (CurrentLayout == null) return;
            if (AvaloniaGridControl == null) throw new InvalidOperationException($"{nameof(OrderHistoryViewModel)} AvaloniaGridControl is not initialized.");
            OrderHistoryLayout? layout = CurrentLayout as OrderHistoryLayout;
            if (layout == null) throw new InvalidOperationException($"{nameof(OrderHistoryLayout)} CurrentLayout is not a OrderHistoryLayout.");
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.LoadFilterGridLayout(grid, layout);
            }
        }

        public override void ApplyGridFilter()
        {
            DoyenOrder[] allValues = _historicalOrdersTable.Values.ToArray();
            System.Array.Sort(allValues, static (a, b) => b.OrderTime.CompareTo(a.OrderTime));

            var filtered = new List<DoyenOrder>(allValues.Length);
            if (GridFilterExpression != null)
            {
                foreach (var o in allValues)
                {
                    if (GridFilterExpression.Matches(o))
                        filtered.Add(o);
                }
            }
            else
            {
                filtered.AddRange(allValues);
            }

            var page = filtered.Count <= _visibleCount ? filtered : filtered.GetRange(0, _visibleCount);
            var pageSet = new HashSet<DoyenOrder>(page);

            for (int i = HistoricalOrdersData.Count - 1; i >= 0; i--)
            {
                if (!pageSet.Contains(HistoricalOrdersData[i]))
                    HistoricalOrdersData.RemoveAt(i);
            }

            foreach (var order in page)
            {
                if (!HistoricalOrdersData.Contains(order))
                    HistoricalOrdersData.Add(order);
            }

            CanLoadMore = _visibleCount < filtered.Count;
            OrdersShowingText = $"{HistoricalOrdersData.Count}/{filtered.Count} orders";
        }

        private void RefreshShowingText()
        {
            int total = 0;
            if (GridFilterExpression != null)
            {
                foreach (var o in _historicalOrdersTable.Values)
                {
                    if (GridFilterExpression.Matches(o)) total++;
                }
            }
            else
            {
                total = _historicalOrdersTable.Count;
            }
            OrdersShowingText = $"{HistoricalOrdersData.Count}/{total} orders";
        }

        public override void Dispose()
        {
            AccountsController.Instance.AccountUpdatedEvent -= AccountController_ExchangesUpdatedEvent;
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.ExchangeClient != null)
                {
                    account.ExchangeClient.UserOrderUpdatedEvent -= ExchangeClient_UserOrderUpdatedEvent;
                }
            }
            _historicalOrdersTable.Clear();
            HistoricalOrdersData.Clear();
            base.Dispose();
        }
    }
}
