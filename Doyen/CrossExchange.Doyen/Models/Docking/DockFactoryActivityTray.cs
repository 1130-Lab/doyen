/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels;
using Dock.Avalonia.Controls;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Mvvm;
using Dock.Model.Mvvm.Controls;
using Serilog;

namespace CrossExchange.Doyen.Models
{
    internal class DockFactoryActivityTray(AccountActivityTrayViewModel context) : Factory
    {
        private static readonly ILogger _logger = Log.ForContext<DockFactoryActivityTray>();

        private readonly AccountActivityTrayViewModel _context = context;
        private IRootDock? _rootDock;

        internal IRootDock? RootDock
        {
            get
            {
                if (_rootDock == null)
                {
                    if (_context.Layout == null)
                    {
                        _logger.Error("Cannot access RootDock: Layout is not initialized, call LoadLayout() first");
                        throw new InvalidOperationException("RootDock is not initialized. Call LoadLayout() first.");
                    }
                    _rootDock = _context.Layout;
                }
                return _rootDock;
            }
        }

        internal OpenOrdersViewModel? OpenOrdersViewModel { get; private set; }
        internal OrderHistoryViewModel? OrderHistoryViewModel { get; private set; }
        internal TradeHistoryViewModel? TradeHistoryViewModel { get; private set; }
#if !(FREE || DEBUG_FREE)
        internal DoyenNewsFeedViewModel? NewsFeedViewModel { get; private set; }
#endif

        public void LoadLayout()
        {
            _logger.Debug("Loading dock factory layout for activity tray");

            Dock.Model.Mvvm.Core.DockBase? root = RootDock!.DefaultDockable as Dock.Model.Mvvm.Core.DockBase;
            if (root == null)
            {
                _logger.Error("Cannot load layout: Root dockable does not exist");
                throw new InvalidOperationException("Root dockable does not exist.");
            }

            if (root.VisibleDockables == null)
            {
                _logger.Error("Cannot load layout: Root dock does not have visible dockables");
                throw new InvalidOperationException("Root dock does not have visible dockables.");
            }

            OpenOrdersViewModel = DockHelper.GetMvvmDockable(root, "OpenOrders") as OpenOrdersViewModel;
            OrderHistoryViewModel = DockHelper.GetMvvmDockable(root, "OrderHistory") as OrderHistoryViewModel;
            TradeHistoryViewModel = DockHelper.GetMvvmDockable(root, "TradeHistory") as TradeHistoryViewModel;
#if !(FREE || DEBUG_FREE)
            if (ConfigurationController.Instance.NewsFeatureKey != null)
            {
                NewsFeedViewModel = DockHelper.GetMvvmDockable(root, "NewsFeed") as DoyenNewsFeedViewModel;
                if (NewsFeedViewModel == null)
                {
                    _logger.Warning("NewsFeedViewModel not found in dock layout");
                    NotificationController.Instance.Show(
                        "Layout",
                        "The News Feed view could not be loaded and is being recreated.",
                        Avalonia.Controls.Notifications.NotificationType.Warning
                    );
                    NewsFeedViewModel = new DoyenNewsFeedViewModel()
                    {
                        HomeKey = "ChatDock",
                        Title = "News Feed",
                        Id = "NewsFeed",
                        CanClose = false,
                        CanFloat = false,
                        CanPin = false,
                    };
                    var owner = (OpenOrdersViewModel!.Owner as ToolDock);
                    owner!.VisibleDockables!.Add(NewsFeedViewModel);
                    owner.GripMode = GripMode.AutoHide;
                    NewsFeedViewModel.HomeDock =
                        OpenOrdersViewModel.Owner as ToolDock
                        ?? throw new InvalidOperationException("News tool dock not found.");
                    NewsFeedViewModel.HomeKey =
                        NewsFeedViewModel.Owner?.Id ?? throw new InvalidOperationException("News tool dock not found.");
                }
                else
                {
                    NewsFeedViewModel.HomeKey =
                        NewsFeedViewModel.Owner?.Id ?? throw new InvalidOperationException("News tool dock not found.");
                    NewsFeedViewModel.HomeDock =
                        NewsFeedViewModel.Owner as ToolDock
                        ?? throw new InvalidOperationException("News tool dock not found.");
                    _logger.Information("News feed component loaded successfully in activity tray");
                }
            }
#endif
        }

        public override IRootDock CreateLayout()
        {
            _logger.Debug("Creating new dock layout for activity tray");

            OpenOrdersViewModel = new OpenOrdersViewModel()
            {
                Title = "Open Orders",
                Id = "OpenOrders",

                CanPin = false,
                CanClose = false,
            };

            OrderHistoryViewModel = new OrderHistoryViewModel()
            {
                Title = "Order History",
                Id = "OrderHistory",

                CanPin = false,
                CanClose = false,
            };

            TradeHistoryViewModel = new TradeHistoryViewModel()
            {
                Title = "Trade History",
                Id = "TradeHistory",

                CanPin = false,
                CanClose = false,
            };
            ToolDock leftPaneToolDock = new ToolDock()
            {
                Id = "TradeHistoryDock",
                ActiveDockable = OpenOrdersViewModel,
                VisibleDockables = CreateList<IDockable>(
                    OpenOrdersViewModel,
                    OrderHistoryViewModel,
                    TradeHistoryViewModel
                ),
            };

#if !(FREE || DEBUG_FREE)
            ToolDock newsToolDock = CreateNewsToolDock();
            if (newsToolDock.VisibleDockables == null)
            {
                newsToolDock.VisibleDockables = CreateList<IDockable>();
            }
            NewsFeedViewModel = new DoyenNewsFeedViewModel()
            {
                Title = "News Feed",
                HomeKey = newsToolDock.Id,
                HomeDock = newsToolDock,
                Id = "NewsFeed",

                CanPin = false,
                CanClose = false,
            };
            NewsFeedViewModel.SendMeHomeEvent += FloatableDock_SendMeHomeEvent;
            newsToolDock.VisibleDockables.Add(NewsFeedViewModel);
            _logger.Debug("News feed component added to dock layout");
            if (newsToolDock.VisibleDockables.Count > 0)
            {
                newsToolDock.ActiveDockable = NewsFeedViewModel;
            }
            else
            {
                newsToolDock.IsEmpty = true;
            }

            var leftPane = CreateNewsPane(newsToolDock);
#endif
            var middlePane = new ProportionalDock()
            {
                Proportion = 0.30,
                Orientation = Orientation.Horizontal,
                VisibleDockables = CreateList<IDockable>(leftPaneToolDock),
            };

            var primaryPane = new ProportionalDock()
            {
                Id = "PrimaryPane",
                Orientation = Orientation.Horizontal,
                VisibleDockables = CreateList<IDockable>(
#if !(FREE || DEBUG_FREE)
                    leftPane, new ProportionalDockSplitter(),
#endif
                    middlePane),
            };

            var mainView = new ProportionalDock()
            {
                Id = "TrayView",
                VisibleDockables = CreateList<IDockable>(primaryPane),
            };

            if (
                ConfigurationController.Instance.AppConfiguration.ShowDockableTitles != null
                && ConfigurationController.Instance.AppConfiguration.ShowDockableTitles == true
            )
            {
                leftPaneToolDock.GripMode = GripMode.Visible;
#if !(FREE || DEBUG_FREE)
                newsToolDock.GripMode = GripMode.Visible;
                NewsFeedViewModel!.Title = "News Feed";
#endif
            }
            else
            {
                leftPaneToolDock.GripMode = GripMode.Hidden;
            }

            var rootDock = CreateRootDock();

            rootDock.IsCollapsable = false;
            rootDock.ActiveDockable = mainView;
            rootDock.DefaultDockable = mainView;
            rootDock.VisibleDockables = CreateList<IDockable>(mainView);

            _rootDock = rootDock;
            _logger.Information("Activity tray dock layout created successfully");

            return rootDock;
        }

        private ProportionalDock CreateNewsPane(ToolDock newsToolDock)
        {
            return new ProportionalDock()
            {
                Id = "NewsPane",
                Proportion = 0.40,
                VisibleDockables = CreateList<IDockable>(newsToolDock),
            };
        }

        private ToolDock CreateNewsToolDock()
        {
            ToolDock newsToolDock = new ToolDock()
            {
                Id = "NewsDock",
                CanFloat = false,
                CanPin = false,
            };
            newsToolDock.VisibleDockables = CreateList<IDockable>();
            return newsToolDock;
        }

        private void FloatableDock_SendMeHomeEvent(FloatableDock dock)
        {
            _logger.Debug("Sending floatable dock {DockId} home", dock.Id);

            dock.WindowKey = dock.HomeKey;
            if (dock.HomeDock != null)
            {
                dock.HomeDock.VisibleDockables!.Add(dock);
            }
            else if (_rootDock != null)
            {
                TraverseTreeForToolDock(_rootDock).VisibleDockables!.Add(dock);
            }
            else
            {
                _logger.Error("Cannot send dock home: RootDock is not initialized");
                throw new InvalidOperationException("RootDock is not initialized. Call LoadLayout() first.");
            }
        }

        public override IDockWindow? CreateWindowFrom(IDockable dockable)
        {
            var window = base.CreateWindowFrom(dockable);

            if (dockable is FloatableDock floatableDock)
            {
                floatableDock.WindowKey = Guid.NewGuid().ToString();
                _logger.Debug(
                    "Created floating window for dock {DockId} with key {WindowKey}",
                    floatableDock.Id,
                    floatableDock.WindowKey
                );
            }

            if (window != null)
            {
                window.Title = "Dock Avalonia Demo";
            }

            return window;
        }

        public override void InitLayout(IDockable layout)
        {
            _logger.Debug("Initializing dock layout for {LayoutId}", layout.Id);

            ContextLocator = new Dictionary<string, Func<object?>> { ["TrayView"] = () => _context };

            DockableLocator = new Dictionary<string, Func<IDockable?>>() { ["TrayView"] = () => RootDock };

            HostWindowLocator = new Dictionary<string, Func<IHostWindow?>>
            {
                [nameof(IDockWindow)] = () => new HostWindow(),
            };

            base.InitLayout(layout);
        }

        public override void OnWindowClosed(IDockWindow? window)
        {
            _logger.Debug("Window closed for dock window: {WindowTitle}", window?.Title);

            base.OnWindowClosed(window);
            if (window != null && window.Host != null)
            {
                if (window.Layout is IRootDock root)
                {
                    TraverseTreeForFloatableDocks(root);
                }
            }
        }

        internal IToolDock? GetParentDock(Tool tool, IDock? parent = null)
        {
            if (RootDock == null)
            {
                _logger.Error("Cannot get parent dock: RootDock is not initialized");
                throw new InvalidOperationException("RootDock is not initialized. Call LoadLayout() first.");
            }
            if (parent == null)
            {
                parent = RootDock;
            }
            if (parent.VisibleDockables == null)
            {
                return null;
            }
            foreach (var dockable in parent.VisibleDockables)
            {
                if (
                    dockable is IToolDock toolDock
                    && toolDock.VisibleDockables != null
                    && toolDock.VisibleDockables.Contains(tool)
                )
                {
                    return toolDock;
                }
                if (dockable is IDock childDock)
                {
                    var foundDock = GetParentDock(tool, childDock);
                    if (foundDock != null)
                    {
                        return foundDock;
                    }
                }
            }
            return null;
        }

        private IToolDock TraverseTreeForToolDock(IDock parent)
        {
            if (parent.VisibleDockables == null)
            {
                _logger.Error("Cannot traverse tree: Parent dock does not have visible dockables");
                throw new InvalidOperationException("Parent dock does not have visible dockables.");
            }
            foreach (var dockable in parent.VisibleDockables)
            {
                if (dockable is IToolDock toolDock)
                {
                    return toolDock;
                }
                if (dockable is IDock childDock)
                {
                    var foundDock = TraverseTreeForToolDock(childDock);
                    if (foundDock != null)
                    {
                        return foundDock;
                    }
                }
            }
            return null!;
        }

        private void TraverseTreeForFloatableDocks(IDock parent)
        {
            if (parent.VisibleDockables == null)
            {
                _logger.Error("Cannot traverse tree for floatable docks: Parent dock does not have visible dockables");
                throw new InvalidOperationException("Parent dock does not have visible dockables.");
            }
            foreach (var dockable in parent.VisibleDockables)
            {
                if (dockable is FloatableDock floatableDock)
                {
                    FloatableDock_SendMeHomeEvent(floatableDock);
                }
                if (dockable is IDock childDock)
                {
                    TraverseTreeForFloatableDocks(childDock);
                }
            }
        }
    }
}
