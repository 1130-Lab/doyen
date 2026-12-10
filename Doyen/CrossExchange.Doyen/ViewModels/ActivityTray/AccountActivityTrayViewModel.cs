/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.ComponentModel;
using System.Text.Json;
using Avalonia.Collections;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Doyen.Views;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Core.Events;
using Dock.Model.Mvvm.Controls;
using Dock.Serializer;

namespace CrossExchange.Doyen.ViewModels
{
    public partial class AccountActivityTrayViewModel : FontScalableTool, ISerializedLayout, IDisposable
    {
        public delegate void OnDockableAdded(object sender, DockableAddedEventArgs args);
        public event OnDockableAdded? DockableAddedEvent;

        private readonly IDockSerializer _serializer;
        private readonly DockFactoryActivityTray _factory;

        [ObservableProperty]
        private IRootDock? _layout;

        public DoyenLayout? CurrentLayout { get; set; }

        [ObservableProperty]
        private string _selectedTab = "Chat";

        public AccountActivityTrayViewModel()
        {
            _serializer = new DockSerializer(typeof(AvaloniaList<>));
            _factory = new DockFactoryActivityTray(this);
            _factory.DockableAdded += (sender, args) => DockableAddedEvent?.Invoke(sender!, args);

            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            LayoutsController.Instance.AddControl(nameof(AccountActivityTrayLayout), this);
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            switch (e.PropertyName)
            {
                case nameof(SelectedTab):
                    if (SelectedTab == "OpenOrders")
                    {
                        SwitchToOpenOrdersTab();
                    }
                    else if (SelectedTab == "OrderHistory")
                    {
                        SwitchToOrderHistoryTab();
                    }
                    else if (SelectedTab == "TradeHistory")
                    {
                        SwitchToTradeHistoryTab();
                    }
#if !(FREE || DEBUG_FREE)
                    else if (SelectedTab == "News")
                    {
                        SwitchToNewsTab();
                    }
#endif
                    break;
            }
        }

        public void LoadLayout(string layout)
        {
            AccountActivityTrayLayout? trayLayout = JsonSerializer.Deserialize<AccountActivityTrayLayout>(layout);
            if (trayLayout == null)
                throw new Exception("Layout is null. This should not happen.");
            if (DoyenMasterView.Instance == null)
                throw new Exception("DoyenMasterView cannot be null.");
            if (trayLayout.SerializedDock == null)
                throw new Exception("SerializedDock is null. This should not happen.");
            DoyenMasterView.Instance.ContentGrid.RowDefinitions[2].Height = new GridLength(trayLayout.TrayBounds);
            Layout = _serializer.Deserialize<IRootDock?>(trayLayout.SerializedDock);
            LayoutsController.Instance.LoadLayout(nameof(OpenOrdersLayout));
            LayoutsController.Instance.LoadLayout(nameof(OrderHistoryLayout));
            LayoutsController.Instance.LoadLayout(nameof(TradeHistoryLayout));
            CurrentLayout = trayLayout;
            InitializeLayout();
        }

        public string SaveLayout()
        {
            AccountActivityTrayLayout layout = new AccountActivityTrayLayout();
            if (DoyenMasterView.Instance == null)
                throw new Exception("DoyenMasterView cannot be null.");
            layout.TrayBounds = DoyenMasterView.Instance.ContentGrid.RowDefinitions[2].ActualHeight;
            layout.SerializedDock = _serializer.Serialize(Layout);
            LayoutsController.Instance.SaveLayout(nameof(OpenOrdersLayout));
            LayoutsController.Instance.SaveLayout(nameof(OrderHistoryLayout));
            LayoutsController.Instance.SaveLayout(nameof(TradeHistoryLayout));
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

#if !(FREE || DEBUG_FREE)
        internal void SwitchToNewsTab()
        {
            if (_factory.NewsFeedViewModel == null)
            {
                return;
            }
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.ActivityTray);
            var parent = _factory.GetParentDock(_factory.NewsFeedViewModel);
            if (parent != null)
            {
                parent.ActiveDockable = _factory.NewsFeedViewModel;
            }
        }
#endif

        internal void SwitchToOpenOrdersTab()
        {
            if (_factory.OpenOrdersViewModel == null)
            {
                return;
            }
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.ActivityTray);
            var parent = _factory.GetParentDock(_factory.OpenOrdersViewModel);
            if (parent != null)
            {
                parent.ActiveDockable = _factory.OpenOrdersViewModel;
            }
        }

        internal void SwitchToOrderHistoryTab()
        {
            if (_factory.OrderHistoryViewModel == null)
            {
                return;
            }
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.ActivityTray);
            var parent = _factory.GetParentDock(_factory.OrderHistoryViewModel);
            if (parent != null)
            {
                parent.ActiveDockable = _factory.OrderHistoryViewModel;
            }
        }

        internal void SwitchToTradeHistoryTab()
        {
            if (_factory.TradeHistoryViewModel == null)
            {
                return;
            }
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.ActivityTray);
            var parent = _factory.GetParentDock(_factory.TradeHistoryViewModel);
            if (parent != null)
            {
                parent.ActiveDockable = _factory.TradeHistoryViewModel;
            }
        }

        private void CreateDock()
        {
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
                root.Navigate.Execute("TrayView");
            }
        }

        internal void InitializeLayout()
        {
            CreateDock();
        }
    }
}
