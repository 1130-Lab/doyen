/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Utilities;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Core.Events;
using Dock.Serializer;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class SymbolTraderViewModel : ObservableValidator, ISerializedLayout, IAsyncDisposable
    {
        internal delegate void OnDockableAdded(object sender, DockableAddedEventArgs args);
        internal event OnDockableAdded? DockableAddedEvent;

        internal event OnSymbolTraderCreated? OnSymbolTraderCreatedEvent;
        internal delegate void OnSymbolTraderCreated(SymbolTraderViewModel viewModel, string symbol);

        internal event OnHotkeysUpdate? HotkeysUpdateEvent;
        internal delegate void OnHotkeysUpdate();

        internal event OnVisible? OnVisibleEvent;
        internal delegate void OnVisible(SymbolTraderViewModel viewModel);

        internal string? Symbol { get; set; }
        internal bool HasSubscribed { get; private set; } = false;
        internal int TabGroup { get; set; } = -1;

        private static SemaphoreSlim _subscriptionLock = new SemaphoreSlim(1, 1);
        private readonly IDockSerializer _serializer;
        private readonly DockFactorySymbolTrader _factory;

        [ObservableProperty]
        private IRootDock? _layout;

        private DepthOfBookViewModel? _depthOfBookViewModel => _factory.MainDepthOfBookViewModel;
        internal DepthOfBookViewModel? DepthOfBookViewModel => _depthOfBookViewModel;

        private OrderEntryViewModel? _orderEntryViewModel => _factory.MainOrderEntryViewModel;
        internal OrderEntryViewModel? OrderEntryViewModel => _orderEntryViewModel;

        private TimeAndSalesViewModel? _timeAndSalesViewModel => _factory.MainTimeAndSalesViewModel;
        internal TimeAndSalesViewModel? TimeAndSalesViewModel => _timeAndSalesViewModel;

        private DoyenChartViewModel? _dataChartViewModel => _factory.MainChartViewModel;
        internal DoyenChartViewModel? DataChartViewModel => _dataChartViewModel;

#if !FREE && !DEBUG_FREE
        internal List<DoyenChartViewModel> AdditionalChartViewModels => _factory.AdditionalChartViewModels;
#endif

        public DoyenLayout? CurrentLayout { get; set; }
        public Action<string>? OnCreatedEvent { get; set; }

        private bool _isVisisble = false;

        public SymbolTraderViewModel()
        {
            _serializer = new DockSerializer(typeof(AvaloniaList<>));
            _factory = new DockFactorySymbolTrader(this);
            _factory.DockableAdded += (sender, args) => DockableAddedEvent?.Invoke(sender!, args);
        }

        internal async Task Subscribe()
        {
            HasSubscribed = true;
            await _subscriptionLock.WaitAsync();
            try
            {
                if (Symbol == null)
                    throw new InvalidOperationException($"{nameof(Symbol)} is null.");
                if (_depthOfBookViewModel == null)
                    throw new InvalidOperationException($"{nameof(_depthOfBookViewModel)} is null.");
                if (_orderEntryViewModel == null)
                    throw new InvalidOperationException($"{nameof(_orderEntryViewModel)} is null.");
                if (_timeAndSalesViewModel == null)
                    throw new InvalidOperationException($"{nameof(_timeAndSalesViewModel)} is null.");
                if (_dataChartViewModel == null)
                    throw new InvalidOperationException($"{nameof(_dataChartViewModel)} is null.");
                _orderEntryViewModel.SubscribeSymbol(Symbol);
                await _dataChartViewModel.SubscribeSymbolAsync(Symbol);
                _dataChartViewModel.ParentTraderViewModel = this;
#if !FREE && !DEBUG_FREE
                foreach (DoyenChartViewModel chartViewModel in _factory.AdditionalChartViewModels)
                {
                    await chartViewModel.SubscribeSymbolAsync(Symbol, false);
                    chartViewModel.ParentTraderViewModel = this;
                }
#endif
                await _depthOfBookViewModel.SubscribeSymbolAsync(Symbol);
                await _timeAndSalesViewModel.SubscribeSymbolAsync(Symbol);
                _depthOfBookViewModel.BookLevelClickedEvent += _depthOfBookViewModel_BidBookLevelClickedEvent;
                HotkeysController.Instance.HotkeysUpdateEvent += Instance_HotkeysUpdateEvent;
            }
            finally
            {
                _subscriptionLock.Release();
            }
            OnCreatedEvent?.Invoke(Symbol);
        }

        private void Instance_HotkeysUpdateEvent()
        {
            HotkeysUpdateEvent?.Invoke();
        }

#if !FREE && !DEBUG_FREE
        internal async Task<DoyenChartViewModel> AddChartView(DoyenChartViewModel? chartViewModel = null)
        {
            if (Symbol == null)
                throw new InvalidOperationException($"{nameof(Symbol)} is null.");
            chartViewModel ??= new DoyenChartViewModel() { ParentTraderViewModel = this };
            _factory.AddChartViewModel(chartViewModel);
            await chartViewModel.SubscribeSymbolAsync(Symbol, false);
            return chartViewModel;
        }
#endif

        internal void CloseChartView(DoyenChartViewModel chartViewModel)
        {
            _factory.RemoveDockable(chartViewModel, true);
        }

        private void _depthOfBookViewModel_BidBookLevelClickedEvent(Models.DoyenBookLevel level)
        {
            _orderEntryViewModel?.BookLevelClicked(level);
        }

        internal void SetVisiblity(bool isVisible)
        {
            if (isVisible == _isVisisble)
                return;
            if (isVisible)
            {
                OnVisibleEvent?.Invoke(this);
            }
            _isVisisble = isVisible;
        }

        internal void AddKeyboardBinding(Avalonia.Input.KeyBinding keyBinding)
        {
            OrderEntryViewModel?.AddKeyBinding(keyBinding);
            DataChartViewModel?.AddKeyBinding(keyBinding);
            DepthOfBookViewModel?.AddKeyBinding(keyBinding);
            TimeAndSalesViewModel?.AddKeyBinding(keyBinding);
        }

        internal RelayCommand GetCommand(TraderHotkeyCommandType command)
        {
            return command switch
            {
                // event based as there is no access to the view.
                TraderHotkeyCommandType.IncrementPrice => new RelayCommand(() =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null)
                    {
                        Trace.WriteLine($"Increment price for {Symbol}.");
                        if (ConfigurationController.Instance.SymbolConfiguration == null)
                        {
                            throw new InvalidOperationException("SymbolConfiguration is null.");
                        }
                        var symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(
                            Symbol
                        );
                        if (decimal.TryParse(_orderEntryViewModel.OrderPrice, out decimal orderPrice))
                        {
                            orderPrice += symbolSettings.OrderPriceIncrement;
                        }
                        _orderEntryViewModel.OrderPrice = orderPrice.ToString();
                        decimal price = decimal.Parse(_orderEntryViewModel?.OrderPrice.ToString() ?? "0");
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),
                TraderHotkeyCommandType.DecrementPrice => new RelayCommand(() =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null)
                    {
                        Trace.WriteLine($"Increment price for {Symbol}.");
                        if (ConfigurationController.Instance.SymbolConfiguration == null)
                        {
                            throw new InvalidOperationException("SymbolConfiguration is null.");
                        }
                        var symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(
                            Symbol
                        );
                        if (decimal.TryParse(_orderEntryViewModel.OrderPrice, out decimal orderPrice))
                        {
                            orderPrice -= symbolSettings.OrderPriceIncrement;
                        }
                        _orderEntryViewModel.OrderPrice = orderPrice.ToString();
                        decimal price = decimal.Parse(_orderEntryViewModel?.OrderPrice.ToString() ?? "0");
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),

                // event based as there is no access to the view.
                TraderHotkeyCommandType.IncrementQuantity => new RelayCommand(() =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null)
                    {
                        Trace.WriteLine($"Increment quantity for {Symbol}.");
                        if (ConfigurationController.Instance.SymbolConfiguration == null)
                        {
                            throw new InvalidOperationException("SymbolConfiguration is null.");
                        }
                        var symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(
                            Symbol
                        );
                        if (decimal.TryParse(_orderEntryViewModel.OrderQuantity, out decimal orderSize))
                        {
                            orderSize += symbolSettings.OrderSizeIncrement;
                        }
                        _orderEntryViewModel.OrderQuantity = orderSize.ToString();
                        decimal price = decimal.Parse(_orderEntryViewModel?.OrderQuantity.ToString() ?? "0");
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),
                TraderHotkeyCommandType.DecrementQuantity => new RelayCommand(() =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null)
                    {
                        Trace.WriteLine($"Increment quantity for {Symbol}.");
                        if (ConfigurationController.Instance.SymbolConfiguration == null)
                        {
                            throw new InvalidOperationException("SymbolConfiguration is null.");
                        }
                        var symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(
                            Symbol
                        );
                        if (decimal.TryParse(_orderEntryViewModel.OrderQuantity, out decimal orderSize))
                        {
                            orderSize -= symbolSettings.OrderSizeIncrement;
                        }
                        _orderEntryViewModel.OrderQuantity = orderSize.ToString();
                        decimal price = decimal.Parse(_orderEntryViewModel?.OrderQuantity.ToString() ?? "0");
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),
                TraderHotkeyCommandType.SendBuyOrder => new RelayCommand(async () =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null)
                    {
                        Trace.WriteLine($"Send buy order for {Symbol}.");
                        await _orderEntryViewModel.BuyOrder();
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),
                TraderHotkeyCommandType.SendSellOrder => new RelayCommand(async () =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null)
                    {
                        Trace.WriteLine($"Send buy order for {Symbol}.");
                        await _orderEntryViewModel.SellOrder();
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),
                TraderHotkeyCommandType.NextExchange => new RelayCommand(() =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null && _orderEntryViewModel.Exchanges != null && _orderEntryViewModel.Exchanges.Count > 0)
                    {
                        Trace.WriteLine($"Selecting next exchange for {Symbol}.");
                        int index = _orderEntryViewModel.Exchanges!.IndexOf(_orderEntryViewModel.CurrentExchange);
                        if (index + 1 > _orderEntryViewModel.Exchanges.Count - 1)
                        {
                            index = 0;
                        }
                        else
                        {
                            index++;
                        }
                        _orderEntryViewModel.CurrentExchange = _orderEntryViewModel.Exchanges[index];
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),
                TraderHotkeyCommandType.PrevExchange => new RelayCommand(() =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null && _orderEntryViewModel.Exchanges != null && _orderEntryViewModel.Exchanges.Count > 0)
                    {
                        Trace.WriteLine($"Selecting prev exchange for {Symbol}.");
                        int index = _orderEntryViewModel.Exchanges!.IndexOf(_orderEntryViewModel.CurrentExchange);
                        if (index - 1 < 0)
                        {
                            index = _orderEntryViewModel.Exchanges.Count - 1;
                        }
                        else
                        {
                            index--;
                        }
                        _orderEntryViewModel.CurrentExchange = _orderEntryViewModel.Exchanges[index];
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),
                TraderHotkeyCommandType.CancelLastOrder => new RelayCommand(async () =>
                {
                    if (TabsController.Instance.CurrentTabGroup == TabGroup && _orderEntryViewModel != null)
                    {
                        Trace.WriteLine($"Cancel last order for {Symbol}.");
                        await _orderEntryViewModel.CancelLastOrder();
                    }
                    else
                    {
                        Trace.WriteLine("Wrong tab group");
                    }
                }),
                _ => new RelayCommand(() => Trace.WriteLine($"Command {command} not implemented.")),
                //_ => throw new ArgumentOutOfRangeException(nameof(command), command, null)
            };
        }

        public string SaveLayout()
        {
            SymbolTraderDockLayout layout = new SymbolTraderDockLayout();
            layout.SerializedDock = _serializer.Serialize(Layout);
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string layout)
        {
            SymbolTraderDockLayout? stLayout = JsonSerializer.Deserialize<SymbolTraderDockLayout>(layout);
            if (stLayout == null)
                throw new Exception("Layout is null. This should not happen.");
            if (stLayout.SerializedDock == null)
                throw new Exception("SerializedDock is null. This should not happen.");
            Layout = _serializer.Deserialize<IRootDock?>(stLayout.SerializedDock);
            CurrentLayout = stLayout;
        }

        private void CreateDock()
        {
            if (Symbol == null)
                return;
            bool preloaded = Layout != null;

            if (!preloaded)
            {
                Layout = _factory.CreateLayout();
            }

            _factory.InitLayout(Layout!);

            if (preloaded)
            {
                _factory.LoadLayout();
            }

            if (Layout is { } root)
            {
                root.Navigate.Execute("MainView");
            }

            if (_factory.MainChartViewModel != null)
            {
                _factory.MainChartViewModel.ParentTraderViewModel = this;
            }

            OnSymbolTraderCreatedEvent?.Invoke(this, Symbol);
        }

        internal void InitializeLayout()
        {
            CreateDock();
        }

        public async ValueTask DisposeAsync()
        {
            if (_depthOfBookViewModel != null)
            {
                await _depthOfBookViewModel.UnsubscribeSymbolAsync();
            }
            if (_timeAndSalesViewModel != null)
            {
                await _timeAndSalesViewModel.UnsubscribeSymbolAsync();
            }
            if (_dataChartViewModel != null)
            {
                await _dataChartViewModel.UnsubscribeSymbolAsync();
            }
            if (_orderEntryViewModel != null)
            {
                _orderEntryViewModel.UnsubscribeSymbol();
            }
            _depthOfBookViewModel?.Dispose();
            _timeAndSalesViewModel?.Dispose();
            _dataChartViewModel?.Dispose();
            _orderEntryViewModel?.Dispose();
            HotkeysController.Instance.HotkeysUpdateEvent -= Instance_HotkeysUpdateEvent;
            if (
                Symbol != null
                && AccountsController.Instance.MasterDepthOfBooks.TryGetValue(Symbol, out DoyenMasterDepthOfBook? value)
                && value != null
            )
            {
                value.Clear();
            }
        }
    }
}
