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
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class OpenOrdersViewModel : GridFilterEnabledViewModel, ISerializedLayout, IDisposable
    {
        public DoyenLayout? CurrentLayout { get; set; }

        private Dictionary<string, DoyenOrder> _openOrdersTable = new Dictionary<string, DoyenOrder>();
        [ObservableProperty]
        private ObservableCollection<DoyenOrder> _openOrdersData = new ObservableCollection<DoyenOrder>();
        [ObservableProperty]
        private string _ordersShowingText = "0/0 orders";

        public OpenOrdersViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            LayoutsController.Instance.AddControl(nameof(OpenOrdersLayout), this);
            AccountsController.Instance.AccountUpdatedEvent += AccountController_ExchangesUpdatedEvent;
            AccountController_ExchangesUpdatedEvent();
        }

        public string SaveLayout()
        {
            if (AvaloniaGridControl == null)
            {
                Trace.WriteLine($"[{nameof(OpenOrdersViewModel)}] was not initialized.");
                return string.Empty;
            }
            OpenOrdersLayout layout = new OpenOrdersLayout();
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.ApplyFilterGridLayout(grid, GridFilter, layout);
            }
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string layout)
        {
            OpenOrdersLayout? accountBalanceLayout = JsonSerializer.Deserialize<OpenOrdersLayout>(layout);
            if (accountBalanceLayout == null) throw new Exception("Layout is null. This should not happen.");
            CurrentLayout = accountBalanceLayout;
        }

        internal void InitializeLayout()
        {
            if (CurrentLayout == null) return;
            if (AvaloniaGridControl == null) throw new InvalidOperationException($"{nameof(OpenOrdersViewModel)} AvaloniaGridControl is not initialized.");
            OpenOrdersLayout? layout = CurrentLayout as OpenOrdersLayout;
            if (layout == null) throw new InvalidOperationException($"{nameof(OpenOrdersLayout)} CurrentLayout is not a OpenOrdersLayout.");
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.LoadFilterGridLayout(grid, layout);
            }
        }

        private void AccountController_ExchangesUpdatedEvent()
        {
            _openOrdersTable.Clear();
            OpenOrdersData.Clear();
            OrdersShowingText = "0/0 orders";
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.ExchangeClient != null)
                {
                    account.ExchangeClient.UserOrderUpdatedEvent += ExchangeClient_UserOrderUpdatedEvent;
                    foreach (var order in account.ExchangeClient.Orders)
                    {
                        if (order.Value.Status == CrossExchange.Models.Enums.CEOrderStatus.Open || order.Value.Status == CrossExchange.Models.Enums.CEOrderStatus.PartiallyFilled)
                        {
                            UpdateOpenOrders(order.Value);
                        }
                    }
                }
            }
        }

        private void ExchangeClient_UserOrderUpdatedEvent(DoyenOrder order)
        {
            UpdateOpenOrders(order);
        }

        private void UpdateOpenOrders(DoyenOrder order)
        {
            if (!order.TerminalStatus)
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
                {
                    string key = order.GetKey();
                    if (!_openOrdersTable.TryGetValue(key, out DoyenOrder? existingOrder))
                    {
                        _openOrdersTable.Add(key, order);
                        OpenOrdersData.Add(order);
                    }
                    else
                    {
                        if (order.TerminalStatus && _openOrdersTable.TryGetValue(key, out DoyenOrder? existingOrderToRemove))
                        {
                            _openOrdersTable.Remove(key);
                            OpenOrdersData.Remove(existingOrderToRemove);
                        }
                        OnOpenOrdersDataChanged(OpenOrdersData);
                    }
                    ApplyGridFilter();
                });
            }
        }

        [RelayCommand]
        private async Task CancelAllOrders()
        {
            foreach(var ordersByExchange in OpenOrdersData.GroupBy(t => t.ExchangeType))
            {
                DoyenOrder order = ordersByExchange.First();
                if(order == null) throw new Exception("Order should not be null");
                DoyenExchange? client = AccountsController.Instance.GetExchange(order.ExchangeType);
                if (client == null) throw new Exception("Client should not be null");
                await client.CancelOrders(ordersByExchange.ToList());
            }
        }

        [RelayCommand]
        private async Task CancelOrder(DoyenOrder order)
        {
            if (order == null) throw new Exception("Order should not be null");
            DoyenExchange? client = AccountsController.Instance.GetExchange(order.ExchangeType);
            if (client == null) throw new Exception("Client should not be null");
            await client.CancelOrder(order);
        }

        public override void ApplyGridFilter()
        {
            if (GridFilterExpression != null)
            {
                foreach (var item in _openOrdersTable)
                {
                    DoyenOrder balance = item.Value;

                    if (GridFilterExpression.Matches(balance))
                    {
                        if (!OpenOrdersData.Contains(balance))
                        {
                            OpenOrdersData.Add(balance);
                        }
                    }
                    else if (OpenOrdersData.Contains(balance))
                    {
                        OpenOrdersData.Remove(balance);
                    }
                }
            }
            else
            {
                foreach (var balance in _openOrdersTable)
                {
                    if (!OpenOrdersData.Contains(balance.Value))
                    {
                        OpenOrdersData.Add(balance.Value);
                    }
                }
            }
            OrdersShowingText = $"{OpenOrdersData.Count}/{_openOrdersTable.Count} orders";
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
            _openOrdersTable.Clear();
            OpenOrdersData.Clear();
            OrdersShowingText = "0/0 orders";
            base.Dispose();
        }
    }
}
