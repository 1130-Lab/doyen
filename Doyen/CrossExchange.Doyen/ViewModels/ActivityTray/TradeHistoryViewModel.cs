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
using CrossExchange.Doyen.Utilities;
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
    internal partial class TradeHistoryViewModel : GridFilterEnabledViewModel, ISerializedLayout, IDisposable
    {
        private const int PageSize = 100;

        public DoyenLayout? CurrentLayout { get; set; }

        private readonly ConcurrentDictionary<string, DoyenTrade> _tradesTable = new();

        [ObservableProperty]
        private ObservableCollection<DoyenTrade> _tradesData = new ObservableCollection<DoyenTrade>();

        [ObservableProperty]
        private string _tradesShowingText = "0/0 trades";

        [ObservableProperty]
        private bool _canLoadMore = false;

        private int _visibleCount = PageSize;

        public TradeHistoryViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            LayoutsController.Instance.AddControl(nameof(TradeHistoryLayout), this);
            AccountsController.Instance.AccountUpdatedEvent += AccountController_ExchangesUpdatedEvent;
            AccountController_ExchangesUpdatedEvent();
        }

        private void AccountController_ExchangesUpdatedEvent()
        {
            _tradesTable.Clear();
            _visibleCount = PageSize;

            Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
            {
                TradesData.Clear();
                TradesShowingText = "0/0 trades";
                CanLoadMore = false;
            });

            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.ExchangeClient != null)
                {
                    account.ExchangeClient.UserOrderUpdatedEvent += ExchangeClient_UserOrderUpdatedEvent;
                    account.ExchangeClient.UserTradeReceivedEvent += ExchangeClient_UserTradeReceivedEvent;

                    var snapshot = account.ExchangeClient.Trades.ToArray();
                    _ = Task.Run(() =>
                    {
                        foreach (var trade in snapshot)
                            AddToBackingStore(trade);

                        Avalonia.Threading.Dispatcher.UIThread.Invoke(ApplyGridFilter);
                    });
                }
            }
        }

        private void ExchangeClient_UserOrderUpdatedEvent(DoyenOrder order)
        {
            if (order.Status == CrossExchange.Models.Enums.CEOrderStatus.PartiallyFilled)
            {
                UpdateTradeHistory(new DoyenTrade()
                {
                    Exchange = order.Exchange,
                    Symbol = order.Symbol,
                    Price = order.Price,
                    Size = order.Filled,
                    Side = order.Side,
                    OrderId = order.OrderId,
                    Partial = true,
                    OrderSize = order.Size,
                    Timestamp = order.LastTradeTime
                });
            }
            else if (order.Status == CrossExchange.Models.Enums.CEOrderStatus.Filled)
            {
                UpdateTradeHistory(new DoyenTrade()
                {
                    Exchange = order.Exchange,
                    Symbol = order.Symbol,
                    Price = order.Price,
                    Size = order.Size - order.Filled,
                    Side = order.Side,
                    OrderId = order.OrderId,
                    Partial = false,
                    OrderSize = order.Size,
                    Timestamp = order.CompletedTime
                });
            }
        }

        private void ExchangeClient_UserTradeReceivedEvent(DoyenTrade trade)
        {
            UpdateTradeHistory(trade);
        }

        private void UpdateTradeHistory(DoyenTrade trade)
        {
            if (!AddToBackingStore(trade)) return;

            Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
            {
                if (GridFilterExpression == null || GridFilterExpression.Matches(trade))
                {
                    if (!TradesData.Contains(trade))
                    {
                        TradesData.Add(trade);
                        if (TradesData.Count > _visibleCount)
                            _visibleCount = TradesData.Count;
                    }
                }
                RefreshShowingText();
            });
        }

        private bool AddToBackingStore(DoyenTrade trade)
        {
            trade.Symbol = SymbolMappingHelper.GetValidatedSymbol(trade.Symbol!);
            return _tradesTable.TryAdd(trade.GetKey(), trade);
        }

        [RelayCommand]
        private void LoadMoreTrades()
        {
            _visibleCount += PageSize;
            ApplyGridFilter();
        }

        public string SaveLayout()
        {
            if (AvaloniaGridControl == null)
            {
                Trace.WriteLine($"[{nameof(TradeHistoryViewModel)}] was not initialized.");
                return string.Empty;
            }
            TradeHistoryLayout layout = new TradeHistoryLayout();
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.ApplyFilterGridLayout(grid, GridFilter, layout);
            }
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string layout)
        {
            TradeHistoryLayout? thLayout = JsonSerializer.Deserialize<TradeHistoryLayout>(layout);
            if (thLayout == null) throw new Exception("Layout is null. This should not happen.");
            CurrentLayout = thLayout;
        }

        internal void InitializeLayout()
        {
            if (CurrentLayout == null) return;
            if (AvaloniaGridControl == null) throw new InvalidOperationException($"{nameof(TradeHistoryViewModel)} AvaloniaGridControl is not initialized.");
            TradeHistoryLayout? layout = CurrentLayout as TradeHistoryLayout;
            if (layout == null) throw new InvalidOperationException($"{nameof(TradeHistoryLayout)} CurrentLayout is not a TradeHistoryLayout.");
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.LoadFilterGridLayout(grid, layout);
            }
        }

        public override void ApplyGridFilter()
        {
            // Snapshot values to avoid concurrent-modification issues during iteration.
            DoyenTrade[] allValues = _tradesTable.Values.ToArray();
            System.Array.Sort(allValues, static (a, b) => b.Timestamp.CompareTo(a.Timestamp));

            // Filter using a plain predicate to avoid the SequelFilter Where overload ambiguity.
            var filtered = new List<DoyenTrade>(allValues.Length);
            if (GridFilterExpression != null)
            {
                foreach (var t in allValues)
                {
                    if (GridFilterExpression.Matches(t))
                        filtered.Add(t);
                }
            }
            else
            {
                filtered.AddRange(allValues);
            }

            var page = filtered.Count <= _visibleCount ? filtered : filtered.GetRange(0, _visibleCount);
            var pageSet = new HashSet<DoyenTrade>(page);

            for (int i = TradesData.Count - 1; i >= 0; i--)
            {
                if (!pageSet.Contains(TradesData[i]))
                    TradesData.RemoveAt(i);
            }

            foreach (var trade in page)
            {
                if (!TradesData.Contains(trade))
                    TradesData.Add(trade);
            }

            CanLoadMore = _visibleCount < filtered.Count;
            TradesShowingText = $"{TradesData.Count}/{filtered.Count} trades";
        }

        private void RefreshShowingText()
        {
            int total = 0;
            if (GridFilterExpression != null)
            {
                foreach (var t in _tradesTable.Values)
                {
                    if (GridFilterExpression.Matches(t)) total++;
                }
            }
            else
            {
                total = _tradesTable.Count;
            }
            TradesShowingText = $"{TradesData.Count}/{total} trades";
        }

        public override void Dispose()
        {
            AccountsController.Instance.AccountUpdatedEvent -= AccountController_ExchangesUpdatedEvent;
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.ExchangeClient != null)
                {
                    account.ExchangeClient.UserTradeReceivedEvent -= ExchangeClient_UserTradeReceivedEvent;
                    account.ExchangeClient.UserOrderUpdatedEvent -= ExchangeClient_UserOrderUpdatedEvent;
                }
            }
            _tradesTable.Clear();
            TradesData.Clear();
            base.Dispose();
        }
    }
}
