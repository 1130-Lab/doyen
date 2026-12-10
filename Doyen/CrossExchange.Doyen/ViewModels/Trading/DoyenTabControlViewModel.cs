/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Doyen.Views;
using SukiUI.Controls;

namespace CrossExchange.Doyen.ViewModels
{
    internal class DoyenSymbolTab
    {
        internal Guid Id { get; } = Guid.NewGuid();
        internal string? Symbol { get; set; }
        internal SukiWindow? Window { get; set; }
        internal DoyenTabHeaderView? TabHeaderView { get; set; }
        internal SymbolTraderViewModel? SymbolTrader { get; set; }
    }

    internal partial class DoyenTabControlViewModel : FontScalableViewModel, ISerializedLayout, IAsyncDisposable
    {
        private const double _nonSelectedTabOpacity = 0.80f;

        internal event OnTabDeleted? TabDeletedEvent;
        internal delegate void OnTabDeleted(DoyenSymbolTab tabHeaderView);
        internal event OnTabCreated? TabCreatedEvent;
        internal delegate void OnTabCreated(DoyenSymbolTab tabHeaderView);

        private Dictionary<DoyenTabHeaderView, DoyenSymbolTab> _tabs =
            new Dictionary<DoyenTabHeaderView, DoyenSymbolTab>();
        private Dictionary<Button, DoyenSymbolTab> _newWindowButtons = new Dictionary<Button, DoyenSymbolTab>();
        private Dictionary<Button, DoyenSymbolTab> _tabSelectionButtons = new Dictionary<Button, DoyenSymbolTab>();
        private Dictionary<Button, DoyenSymbolTab> _tabCloseButtons = new Dictionary<Button, DoyenSymbolTab>();

        private static SymbolTraderViewModel _defaultView = new SymbolTraderViewModel();
        private DoyenSymbolTab? _selectedTab;

        [ObservableProperty]
        private SymbolTraderViewModel? _currentContent = _defaultView;

        public DoyenLayout? CurrentLayout { get; set; }

        public DoyenTabControlViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            LayoutsController.Instance.AddControl(nameof(SymbolTabControlLayout), this);
            AccountsController.Instance.AccountUpdatedEvent += AccountsController_AccountUpdatedEvent;
        }

        private async void AccountsController_AccountUpdatedEvent()
        {
            List<DoyenSymbolTab> tabs = _tabCloseButtons.Values.ToList();
            for (int i = 0; i < tabs.Count; i++)
            {
                await RemoveByTabHeader(tabs[i]);
                if (!string.IsNullOrEmpty(tabs[i]?.Symbol))
                {
                    await AddTab(tabs[i].Symbol!, true);
                }
            }
        }

        internal async Task<DoyenSymbolTab> AddTab(string symbol, bool calledInternally = false)
        {
            if (!calledInternally)
            {
                await AppController.Instance.CommunityApi.AddSymbolSelectionAsync(symbol);
            }
            DoyenSymbolTab tab = new DoyenSymbolTab() { Symbol = symbol };
            DoyenTabHeaderView tabHeader = new DoyenTabHeaderView();
            tabHeader.TitleButton.Content = symbol;
            tabHeader.NewWindowButton.IsVisible = AppController.Instance.Platform == PlatformType.Desktop;
            tabHeader.NewWindowButton.Click += NewWindowButton_Click;
            tabHeader.TitleButton.Click += TitleButton_Click;
            tabHeader.CloseButton.Click += CloseButton_Click;
            tab.TabHeaderView = tabHeader;
            tab.SymbolTrader = new SymbolTraderViewModel();
            _tabs.Add(tabHeader, tab);
            _newWindowButtons.Add(tabHeader.NewWindowButton, tab);
            _tabSelectionButtons.Add(tabHeader.TitleButton, tab);
            _tabCloseButtons.Add(tabHeader.CloseButton, tab);
            tab.SymbolTrader.Symbol = symbol;
            tab.SymbolTrader.OnSymbolTraderCreatedEvent += ViewModel_DockCreatedEvent;
            if (CurrentLayout is SymbolTabControlLayout layout)
            {
                var tabLayout = layout.SymbolTraderLayouts?.FirstOrDefault(t => t.Symbol == symbol);
                if (
                    tabLayout != null
                    && tabLayout.SymbolTraderDockLayout != null
                    && tabLayout.SymbolTraderDockLayout.Json != null
                )
                {
                    tab.SymbolTrader.LoadLayout(tabLayout.SymbolTraderDockLayout.Json);
                }
            }
            else
            {
                layout = new SymbolTabControlLayout();
                CurrentLayout = layout;
            }
            tab.SymbolTrader.InitializeLayout();
            TabCreatedEvent?.Invoke(tab);
            int group = TabsController.Instance.AddTab(tab.SymbolTrader);
            tab.SymbolTrader.TabGroup = group;
            // Select new tab as the current tab.
            TitleButton_Click(tabHeader.TitleButton, new RoutedEventArgs());
            return tab;
        }

        private async void ViewModel_DockCreatedEvent(SymbolTraderViewModel viewModel, string symbol)
        {
            if (viewModel.HasSubscribed)
                return;
            if (CurrentLayout != null)
            {
                SymbolTraderLayout? tabLayout = (
                    CurrentLayout as SymbolTabControlLayout
                    ?? throw new InvalidOperationException(
                        $"{nameof(ViewModel_DockCreatedEvent)} CurrentLayout is not of type {nameof(SymbolTabControlLayout)}"
                    )
                ).SymbolTraderLayouts?.FirstOrDefault(t => t.Symbol == symbol);
                if (tabLayout != null)
                {
                    if (
                        tabLayout.ChartLayout != null
                        && tabLayout.ChartLayout.Json != null
                        && viewModel.DataChartViewModel != null
                    )
                    {
                        viewModel.DataChartViewModel.LoadLayout(tabLayout.ChartLayout.Json);
                    }
                    if (
                        tabLayout.DepthOfBookLayout != null
                        && tabLayout.DepthOfBookLayout.Json != null
                        && viewModel.DepthOfBookViewModel != null
                    )
                    {
                        viewModel.DepthOfBookViewModel.LoadLayout(tabLayout.DepthOfBookLayout.Json);
                    }
                    if (
                        tabLayout.OrderEntryLayout != null
                        && tabLayout.OrderEntryLayout.Json != null
                        && viewModel.OrderEntryViewModel != null
                    )
                    {
                        viewModel.OrderEntryViewModel.LoadLayout(tabLayout.OrderEntryLayout.Json);
                    }
                    if (
                        tabLayout.TimeAndSalesLayout != null
                        && tabLayout.TimeAndSalesLayout.Json != null
                        && viewModel.TimeAndSalesViewModel != null
                    )
                    {
                        viewModel.TimeAndSalesViewModel.LoadLayout(tabLayout.TimeAndSalesLayout.Json);
                    }
#if !FREE && !DEBUG_FREE
                    foreach (var additionalChartLayout in tabLayout.AdditionalChartLayouts)
                    {
                        if (
                            additionalChartLayout != null
                            && additionalChartLayout.Json != null
                            && viewModel.AdditionalChartViewModels != null
                            && viewModel.AdditionalChartViewModels.Find(t => additionalChartLayout.Id == t.Id)
                                is DoyenChartViewModel additionalChartViewModel
                        )
                        {
                            additionalChartViewModel.LoadLayout(additionalChartLayout.Json);
                        }
                    }
#endif
                }
            }
            await viewModel.Subscribe();
        }

        private void TitleButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (sender == null)
                throw new InvalidOperationException($"{nameof(TitleButton_Click)} sender is null.");
            if (sender is not Button)
                throw new InvalidOperationException(
                    $"{nameof(TitleButton_Click)} sender is not of type {nameof(Button)}."
                );
            Button button = (Button)sender;
            if (_tabSelectionButtons.TryGetValue(button, out DoyenSymbolTab? tabHeader))
            {
                if (tabHeader == null)
                    throw new InvalidOperationException($"{nameof(TitleButton_Click)} tabHeader is null.");
                if (tabHeader.SymbolTrader == null)
                    throw new InvalidOperationException(
                        $"{nameof(TitleButton_Click)} tabHeader SymbolTraderView is null."
                    );
                if (tabHeader.TabHeaderView == null)
                    throw new InvalidOperationException(
                        $"{nameof(TitleButton_Click)} tabHeader TabHeaderView is null."
                    );
                foreach (var otherHeader in _tabSelectionButtons)
                {
                    if (otherHeader.Value.Id != tabHeader.Id)
                    {
                        if (otherHeader.Value == null)
                            throw new InvalidOperationException($"{nameof(TitleButton_Click)} otherHeader is null.");
                        if (otherHeader.Value.TabHeaderView == null)
                            throw new InvalidOperationException(
                                $"{nameof(TitleButton_Click)} otherHeader TabHeaderView is null."
                            );
                        if (otherHeader.Value.SymbolTrader == null)
                            throw new InvalidOperationException(
                                $"{nameof(TitleButton_Click)} otherHeader SymbolTraderView is null."
                            );
                        otherHeader.Value.TabHeaderView.NewWindowButton.IsEnabled = true;
                        otherHeader.Value.TabHeaderView.NewWindowButton.Opacity = _nonSelectedTabOpacity;
                        otherHeader.Value.TabHeaderView.CloseButton.Opacity = _nonSelectedTabOpacity;
                        otherHeader.Value.TabHeaderView.TitleButton.Opacity = _nonSelectedTabOpacity;
                        otherHeader.Value.SymbolTrader.SetVisiblity(false);
                    }
                }
                if (tabHeader != _selectedTab)
                {
                    CurrentContent = tabHeader.SymbolTrader;
                    _selectedTab = tabHeader;
                    tabHeader.TabHeaderView.NewWindowButton.Opacity = 1.0f;
                    tabHeader.TabHeaderView.CloseButton.Opacity = 1.0f;
                    tabHeader.TabHeaderView.TitleButton.Opacity = 1.0f;
                    tabHeader.SymbolTrader.SetVisiblity(true);
                }
                else
                {
                    CurrentContent = _defaultView;
                    _selectedTab = null;
                }
            }
            else
            {
                throw new InvalidOperationException(
                    $"{nameof(TitleButton_Click)} button not found in _tabSelectionButtons."
                );
            }
        }

        private void NewWindowButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (sender == null)
                throw new InvalidOperationException($"{nameof(NewWindowButton_Click)} sender is null.");
            if (sender is not Button)
                throw new InvalidOperationException(
                    $"{nameof(NewWindowButton_Click)} sender is not of type {nameof(Button)}."
                );
            Button button = (Button)sender;
            if (_newWindowButtons.TryGetValue(button, out DoyenSymbolTab? tabHeader))
            {
                if (tabHeader == null)
                    throw new InvalidOperationException($"{nameof(NewWindowButton_Click)} tabHeader is null.");
                if (tabHeader.SymbolTrader == null)
                    throw new InvalidOperationException(
                        $"{nameof(NewWindowButton_Click)} tabHeader SymbolTraderView is null."
                    );
                if (tabHeader == _selectedTab)
                {
                    CurrentContent = _defaultView;
                    _selectedTab = null;
                }
                tabHeader.Window = AppController.Instance.CreateNewWindow(
                    tabHeader.SymbolTrader,
                    $"{tabHeader.Symbol}"
                );
                tabHeader.Window.Closed += async (s, e) =>
                {
                    AppController.Instance.DeleteWindow(tabHeader.Window);
                    await RemoveByTabHeader(tabHeader);
                };
                TabDeletedEvent?.Invoke(tabHeader);
            }
            else
            {
                throw new InvalidOperationException(
                    $"{nameof(NewWindowButton_Click)} button not found in _tabSelectionButtons."
                );
            }
        }

        private async void CloseButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (sender == null)
                throw new InvalidOperationException($"{nameof(CloseButton_Click)} sender is null.");
            if (sender is not Button)
                throw new InvalidOperationException(
                    $"{nameof(CloseButton_Click)} sender is not of type {nameof(Button)}."
                );
            Button button = (Button)sender;
            if (_tabCloseButtons.TryGetValue(button, out DoyenSymbolTab? tabHeader))
            {
                await RemoveByTabHeader(tabHeader);
            }
            else
            {
                throw new InvalidOperationException(
                    $"{nameof(CloseButton_Click)} button not found in _tabCloseButtons."
                );
            }
        }

        private async Task RemoveByTabHeader(DoyenSymbolTab tabHeader)
        {
            if (tabHeader == null)
                throw new InvalidOperationException($"{nameof(CloseButton_Click)} tabHeader is null.");
            if (tabHeader.TabHeaderView == null)
                throw new InvalidOperationException($"{nameof(CloseButton_Click)} tabHeader TabHeaderView is null.");
            if (tabHeader.SymbolTrader == null)
                throw new InvalidOperationException($"{nameof(CloseButton_Click)} tabHeader SymbolTraderView is null.");
            if (tabHeader.TabHeaderView == _selectedTab?.TabHeaderView)
            {
                _selectedTab = null;
                CurrentContent = _defaultView;
            }
            await tabHeader.SymbolTrader.DisposeAsync();
            _tabs.Remove(tabHeader.TabHeaderView);
            _tabSelectionButtons.Remove(tabHeader.TabHeaderView.TitleButton);
            _tabCloseButtons.Remove(tabHeader.TabHeaderView.CloseButton);
            tabHeader.TabHeaderView.CloseButton.Click -= CloseButton_Click;
            tabHeader.TabHeaderView.TitleButton.Click -= TitleButton_Click;
            tabHeader.TabHeaderView.NewWindowButton.Click -= NewWindowButton_Click;
            TabsController.Instance.RemoveTab(tabHeader.SymbolTrader);
            TabDeletedEvent?.Invoke(tabHeader);
        }

        public string SaveLayout()
        {
            SymbolTabControlLayout layout = new SymbolTabControlLayout()
            {
                SymbolTraderLayouts = new List<SymbolTraderLayout>(),
            };
            var existingLayout = CurrentLayout as SymbolTabControlLayout;
            foreach (var tab in _tabs)
            {
                SymbolTraderLayout tabLayout = new SymbolTraderLayout();
                tabLayout.Symbol = tab.Value.Symbol;
                if (tab.Value.SymbolTrader == null)
                    throw new InvalidOperationException($"{nameof(SaveLayout)} tab SymbolTraderView is null.");
                tab.Value.SymbolTrader.SaveLayout();
                tabLayout.SymbolTraderDockLayout =
                    tab.Value.SymbolTrader.CurrentLayout as SymbolTraderDockLayout
                    ?? throw new InvalidOperationException(
                        $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel SaveLayout returned null."
                    );

                if (tab.Value.SymbolTrader.DepthOfBookViewModel == null)
                    throw new InvalidOperationException(
                        $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel DepthOfBook is null."
                    );
                tab.Value.SymbolTrader.DepthOfBookViewModel.SaveLayout();
                DepthOfBookLayout? orderBookLayout =
                    tab.Value.SymbolTrader.DepthOfBookViewModel.CurrentLayout as DepthOfBookLayout;
                if (orderBookLayout != null)
                {
                    if (orderBookLayout == null)
                        throw new InvalidOperationException(
                            $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel DepthOfBook CurrentLayout is null."
                        );
                    tabLayout.DepthOfBookLayout = orderBookLayout;
                }

                if (tab.Value.SymbolTrader.DataChartViewModel == null)
                    throw new InvalidOperationException(
                        $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel DataChart is null."
                    );
                tab.Value.SymbolTrader.DataChartViewModel.SaveLayout();
                ChartLayout? chartLayout = tab.Value.SymbolTrader.DataChartViewModel.CurrentLayout as ChartLayout;
                if (chartLayout != null)
                {
                    if (chartLayout == null)
                        throw new InvalidOperationException(
                            $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel DataChart CurrentLayout is null."
                        );
                    tabLayout.ChartLayout = chartLayout;
                }
#if !FREE && !DEBUG_FREE
                foreach (DoyenChartViewModel additionalChart in tab.Value.SymbolTrader.AdditionalChartViewModels)
                {
                    additionalChart.SaveLayout();
                    ChartLayout? additionalChartLayout = additionalChart.CurrentLayout as ChartLayout;
                    if (additionalChartLayout != null)
                    {
                        if (additionalChartLayout == null)
                            throw new InvalidOperationException(
                                $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel Additional DataChart CurrentLayout is null."
                            );
                        tabLayout.AdditionalChartLayouts.Add(additionalChartLayout);
                    }
                }
#endif
                if (tab.Value.SymbolTrader.OrderEntryViewModel == null)
                    throw new InvalidOperationException(
                        $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel OrderEntry is null."
                    );
                tab.Value.SymbolTrader.OrderEntryViewModel.SaveLayout();
                OrderEntryLayout? orderEntryLayout =
                    tab.Value.SymbolTrader.OrderEntryViewModel.CurrentLayout as OrderEntryLayout;
                if (orderEntryLayout != null)
                {
                    if (orderEntryLayout == null)
                        throw new InvalidOperationException(
                            $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel OrderEntry CurrentLayout is null."
                        );
                    tabLayout.OrderEntryLayout = orderEntryLayout;
                }

                if (tab.Value.SymbolTrader.TimeAndSalesViewModel == null)
                    throw new InvalidOperationException(
                        $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel TimeAndSales is null."
                    );
                tab.Value.SymbolTrader.TimeAndSalesViewModel.SaveLayout();
                TimeAndSalesLayout? timeSalesLayout =
                    tab.Value.SymbolTrader.TimeAndSalesViewModel.CurrentLayout as TimeAndSalesLayout;
                if (timeSalesLayout != null)
                {
                    if (timeSalesLayout == null)
                        throw new InvalidOperationException(
                            $"{nameof(SaveLayout)} tab SymbolTraderView ViewModel TimeAndSales CurrentLayout is null."
                        );
                    tabLayout.TimeAndSalesLayout = timeSalesLayout;
                }
                layout.SymbolTraderLayouts.Add(tabLayout);
            }
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public async void LoadLayout(string json)
        {
            SymbolTabControlLayout? layout = JsonSerializer.Deserialize<SymbolTabControlLayout>(json);
            if (layout == null)
                throw new Exception("Layout is null. This should not happen.");
            if (layout.SymbolTraderLayouts == null)
                throw new Exception("Symbol trader layouts are null. This should not happen.");
            CurrentLayout = layout;
            foreach (var tabLayout in layout.SymbolTraderLayouts)
            {
                if (tabLayout == null)
                    throw new Exception("Tab layout is null. This should not happen.");
                if (tabLayout.Symbol == null)
                    throw new Exception("Tab layout symbol is null. This should not happen.");
                DoyenSymbolTab tab = await AddTab(tabLayout.Symbol, true);
            }
        }

        public async ValueTask DisposeAsync()
        {
            AccountsController.Instance.AccountUpdatedEvent -= AccountsController_AccountUpdatedEvent;
            foreach (var tab in _tabs.Values)
            {
                if (tab.SymbolTrader != null)
                {
                    if (tab.TabHeaderView != null)
                    {
                        tab.TabHeaderView.NewWindowButton.Click -= NewWindowButton_Click;
                        tab.TabHeaderView.TitleButton.Click -= TitleButton_Click;
                        tab.TabHeaderView.CloseButton.Click -= CloseButton_Click;
                    }
                    tab.SymbolTrader.OnSymbolTraderCreatedEvent -= ViewModel_DockCreatedEvent;
                    await tab.SymbolTrader.DisposeAsync();
                }
            }
            _tabs.Clear();
            _newWindowButtons.Clear();
            _tabSelectionButtons.Clear();
            _tabCloseButtons.Clear();
            CurrentLayout = null;
            CurrentContent = null;
            _selectedTab = null;
        }
    }
}
