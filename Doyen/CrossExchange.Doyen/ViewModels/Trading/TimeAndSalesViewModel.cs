/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Models.Utility;
using CrossExchange.Models.Enums;
using SequelFilter;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class TimeAndSalesViewModel : GridFilterEnabledViewModel, ISerializedLayout, IDisposableViewModel
    {
        internal string? Symbol => _symbol;
        private string? _symbol = null;

        internal event OnKeyBindingAdded? KeyBindingAddedEvent;
        internal delegate void OnKeyBindingAdded(KeyBinding keybinding);

        private Dictionary<string, DoyenTrade> _timeAndSalesTable = new Dictionary<string, DoyenTrade>();
        [ObservableProperty]
        private BatchObservableCollection<DoyenTrade> _timeAndSalesData = new BatchObservableCollection<DoyenTrade>();
        public DoyenLayout? CurrentLayout { get; set; }
        public Action? OnDisposedEvent { get; set; }

        private SymbolSettings? _symbolSettings;
        private bool _hasEventSubscriptions = false;
        private bool _isInitialized = false;
        private SemaphoreSlim _updateLock = new SemaphoreSlim(1, 1);

        public TimeAndSalesViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
        }

        internal void AddKeyBinding(KeyBinding keybinding)
        {
            KeyBindingAddedEvent?.Invoke(keybinding);
        }

        internal async Task SubscribeSymbolAsync(string symbol)
        {
            if (!symbol.Contains('-'))
            {
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} Symbol is not valid.");
            }

            _symbol = symbol;
            if (ConfigurationController.Instance.SymbolConfiguration == null)
            {
                throw new InvalidOperationException("SymbolConfiguration is null.");
            }
            _symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(_symbol);
            if (_symbolSettings == null)
            {
                throw new InvalidOperationException($"{nameof(DoyenChartViewModel)} SymbolSettings is null for symbol: {_symbol}.");
            }

            if (_symbolSettings.IncludedExchanges == null || _symbolSettings.IncludedExchanges.Count == 0)
            {
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} IncludedExchanges is null or empty for symbol: {_symbol}.");
            }

            bool anyExchange = _symbolSettings.IncludedExchanges.Contains(CEExchangeType.All);
            var validExchanges = AccountsController.Instance.DoyenExchangesByType
                .Where(t => t.Value.Configuration.TradingEnabled && (_symbolSettings.IncludedExchanges.Contains(CEExchangeType.All) || _symbolSettings.IncludedExchanges.Contains(t.Key)));

            SubscribeEvents(validExchanges.Select(t => t.Value).ToList());

            await Parallel.ForEachAsync(validExchanges, async (validExchange, cancellationToken) =>
            {
                await validExchange.Value.GetHistoricalTrades(symbol);
                await validExchange.Value.SubscribeTradesAsync(symbol);
            });

            GridFilterUpdated += TimeAndSalesViewModel_GridFilterUpdated;
            _isInitialized = true;
        }

        private void TimeAndSalesViewModel_GridFilterUpdated(GridFilterEnabledViewModel sender, GridFilter newFilter)
        {
            if (newFilter == null && GridFilter != null)
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() => 
                { 
                    TimeAndSalesData.SuspendNotifications();
                    try
                    {
                        foreach (var trade in _timeAndSalesTable)
                        {
                            if (!TimeAndSalesData.Contains(trade.Value))
                            {
                                RenderTradeEvent(trade.Value);
                            }
                        }
                    }
                    finally
                    {
                        TimeAndSalesData.ResumeNotifications();
                    }
                });
            }
        }

        public void SubscribeEvents(List<DoyenExchange> exchanges)
        {
            if (_hasEventSubscriptions) return;
            _hasEventSubscriptions = true;
            foreach (var exchange in exchanges)
            {
                exchange.TradeUpdateEvent += ExchangeClient_TradeUpdateEvent;
            }
        }

        public void UnsubscribeEvents(List<DoyenExchange> exchanges)
        {
            if (!_hasEventSubscriptions) return;

            foreach (var exchange in exchanges)
            {
                exchange.TradeUpdateEvent -= ExchangeClient_TradeUpdateEvent;
            }

            _hasEventSubscriptions = false;
        }

        internal async Task UnsubscribeSymbolAsync()
        {
            if (AccountsController.Instance == null) throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} AccountsController is not initialized.");
            if (_symbol == null) throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} Symbol is not initialized.");
            if (!_isInitialized) return;
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.ExchangeClient != null)
                {
                    if (account.ExchangeClient.PublicWebSocket != null && account.ExchangeClient.PublicWebSocket.State == Websockets.CEWebSocketState.Connected)
                    {
                        await account.ExchangeClient.UnsubscribeTradesAsync(_symbol);
                    }
                }
            }
        }

        private void ExchangeClient_TradeUpdateEvent(DoyenTrade trade)
        {
            try
            {
                _updateLock.Wait();
                if (trade.Symbol != _symbol)
                {
                    return;
                }
                string key = trade.GetKey();
                if (!_timeAndSalesTable.TryGetValue(key, out DoyenTrade? existingTrade))
                {
                    _timeAndSalesTable.Add(key, trade);
                    if (RenderTrade(trade))
                    {
                        RenderTradeEvent(trade);
                    }
                }
                else
                {
                    existingTrade.Timestamp = trade.Timestamp;
                    existingTrade.Exchange = trade.Exchange;
                    existingTrade.Side = trade.Side;
                    existingTrade.Partial = trade.Partial;
                    existingTrade.OrderSize = trade.OrderSize;
                    existingTrade.OrderId = trade.OrderId;
                    existingTrade.Size = trade.Size;
                    existingTrade.Price = trade.Price;
                    if (RenderTrade(trade))
                    {
                        RenderTradeEvent(trade, false);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                Log.Information($"Task was cancelled while processing order book update for symbol: {_symbol}");
            }
            finally
            {
                _updateLock.Release();
            }
        }

        private bool RenderTrade(DoyenTrade trade) => GridFilterExpression == null || (GridFilterExpression != null && GridFilterExpression.Matches(trade));

        private void RenderTradeEvent(DoyenTrade trade, bool add = true)
        {
            if(!Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() => RenderTradeEvent(trade, add));
            }
            else
            {
                if (add)
                {
                    TimeAndSalesData.Add(trade);
                }
                else
                {
                    TimeAndSalesData.Remove(trade);
                }
            }
        }

        public override void ApplyGridFilter()
        {
            if (!Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            {
                Avalonia.Threading.Dispatcher.UIThread.Invoke(() => ApplyGridFilter());
            }
            else if (GridFilterExpression != null)
            {
                TimeAndSalesData.SuspendNotifications();
                try
                {
                    foreach (var item in _timeAndSalesTable)
                    {
                        DoyenTrade trade = item.Value;
                        bool tradeDisplayed = TimeAndSalesData.Contains(trade);

                        if (GridFilterExpression.Matches(trade))
                        {
                            if (!tradeDisplayed)
                            {
                                RenderTradeEvent(trade);
                            }
                        }
                        else if (tradeDisplayed)
                        {
                            RenderTradeEvent(trade, false);
                        }
                    }
                }
                finally
                {
                    TimeAndSalesData.ResumeNotifications();
                }
            }
        }

        public string SaveLayout()
        {
            TimeAndSalesLayout layout = new TimeAndSalesLayout();
            if (AvaloniaGridControl == null) return CurrentLayout?.Json ?? string.Empty;
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.ApplyFilterGridLayout(grid, GridFilter, layout);
            }
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string layout)
        {
            TimeAndSalesLayout? tsLayout = JsonSerializer.Deserialize<TimeAndSalesLayout>(layout);
            if (tsLayout == null) throw new Exception("Layout is null. This should not happen.");
            CurrentLayout = tsLayout;
        }

        internal void InitializeLayout()
        {
            if (CurrentLayout == null) return;
            if (AvaloniaGridControl == null) throw new InvalidOperationException($"{nameof(TimeAndSalesViewModel)} AvaloniaGridControl is not initialized.");
            TimeAndSalesLayout? layout = CurrentLayout as TimeAndSalesLayout;
            if (layout == null) throw new InvalidOperationException($"{nameof(TimeAndSalesViewModel)} CurrentLayout is not a TimeAndSalesLayout.");
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.LoadFilterGridLayout(grid, layout);
            }
        }

        public override void Dispose()
        {
            if (_hasEventSubscriptions)
            {
                UnsubscribeEvents(AccountsController.Instance.DoyenExchangesByType.Values.ToList());
                _hasEventSubscriptions = false;
            }
            GridFilterUpdated -= TimeAndSalesViewModel_GridFilterUpdated;
            if (_symbol != null)
            {
                _timeAndSalesTable.Clear();
                TimeAndSalesData.Clear();
                _symbol = null;
            }
            _isInitialized = false;
            OnDisposedEvent?.Invoke();
            base.Dispose();
        }
    }
}
