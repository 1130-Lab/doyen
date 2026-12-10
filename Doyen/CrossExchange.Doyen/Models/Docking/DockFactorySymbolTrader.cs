/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels;
using Dock.Avalonia.Controls;
using Dock.Model.Avalonia;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Mvvm.Controls;
using Serilog;

namespace CrossExchange.Doyen.Models
{
    public enum SymbolTraderLayout
    {
        Advanced,
        Chartist,
    }

    internal class DockFactorySymbolTrader(SymbolTraderViewModel context) : Factory
    {
        private static readonly ILogger _logger = Log.ForContext<DockFactorySymbolTrader>();

        private readonly SymbolTraderViewModel _context = context;
        private IRootDock? _rootDock;

        internal IRootDock? RootDock
        {
            get
            {
                if (_rootDock == null)
                {
                    if (_context.Layout == null)
                        throw new InvalidOperationException("RootDock is not initialized. Call LoadLayout() first.");
                    _rootDock = _context.Layout;
                }
                return _rootDock;
            }
        }

        internal DoyenChartViewModel? MainChartViewModel { get; private set; }
        internal DepthOfBookViewModel? MainDepthOfBookViewModel { get; private set; }
        internal TimeAndSalesViewModel? MainTimeAndSalesViewModel { get; private set; }
        internal OrderEntryViewModel? MainOrderEntryViewModel { get; private set; }

#if !FREE && !DEBUG_FREE
        internal List<DoyenChartViewModel> AdditionalChartViewModels { get; private set; } =
            new List<DoyenChartViewModel>();
#endif

        public void LoadLayout()
        {
            Dock.Model.Mvvm.Core.DockBase? root = RootDock!.DefaultDockable as Dock.Model.Mvvm.Core.DockBase;
            if (root == null)
                throw new InvalidOperationException("Root dockable does not exist.");
            MainChartViewModel = DockHelper.GetMvvmDockable(root, "ChartView") as DoyenChartViewModel;
            MainDepthOfBookViewModel = DockHelper.GetMvvmDockable(root, "OrderBook") as DepthOfBookViewModel;
            MainTimeAndSalesViewModel = DockHelper.GetMvvmDockable(root, "TimeAndSales") as TimeAndSalesViewModel;
            MainOrderEntryViewModel = DockHelper.GetMvvmDockable(root, "OrderEntry") as OrderEntryViewModel;
#if !FREE && !DEBUG_FREE
            AdditionalChartViewModels = GetAllChartViewModels(root);
#endif
        }

        public override IRootDock CreateLayout()
        {
            MainChartViewModel = new DoyenChartViewModel()
            {
                ParentTraderViewModel = _context,
                Title = "Main Chart",
                Id = "ChartView",
                CanClose = false,
                CanFloat = false,
                CanPin = false,
            };

            MainDepthOfBookViewModel = new DepthOfBookViewModel()
            {
                Title = "Order Book",
                Id = "OrderBook",
                CanClose = false,
                CanFloat = false,
                CanPin = false,
            };

            MainTimeAndSalesViewModel = new TimeAndSalesViewModel()
            {
                Title = "Time & Sales",
                Id = "TimeAndSales",
                CanClose = false,
                CanFloat = false,
                CanPin = false,
            };

            MainOrderEntryViewModel = new OrderEntryViewModel()
            {
                Title = "Order Entry",
                Id = "OrderEntry",
                CanClose = false,
                CanFloat = false,
                CanPin = false,
            };

            ToolDock chartToolDock = new ToolDock()
            {
                Id = "ChartDock",
                ActiveDockable = MainChartViewModel,
                VisibleDockables = CreateList<IDockable>(MainChartViewModel),
                CanClose = false,
                CanFloat = false,
                CanPin = false,
            };
            ToolDock depthOfBookToolDock = new ToolDock()
            {
                Id = "DepthOfBookDock",
                ActiveDockable = MainDepthOfBookViewModel,
                VisibleDockables = CreateList<IDockable>(MainDepthOfBookViewModel),
                CanClose = false,
                CanFloat = false,
                CanPin = false,
            };
            ToolDock timeAndSalesToolDock = new ToolDock()
            {
                Id = "TimeAndSalesDock",
                ActiveDockable = MainTimeAndSalesViewModel,
                VisibleDockables = CreateList<IDockable>(MainTimeAndSalesViewModel),
                CanClose = false,
                CanFloat = false,
                CanPin = false,
            };
            ToolDock orderEntryToolDock = new ToolDock()
            {
                Id = "OrderEntryDock",
                ActiveDockable = MainOrderEntryViewModel,
                VisibleDockables = CreateList<IDockable>(MainOrderEntryViewModel),
                CanClose = false,
                CanFloat = false,
                CanPin = false,
            };

            ProportionalDock mainView;
            if (
                ConfigurationController.Instance.AppConfiguration.Layout1x3 != null
                && ConfigurationController.Instance.AppConfiguration.Layout1x3 == true
            )
            {
                mainView = Create3x1Layout(
                    chartToolDock,
                    depthOfBookToolDock,
                    timeAndSalesToolDock,
                    orderEntryToolDock
                );
            }
            else
            {
                mainView = Create2x2Layout(
                    chartToolDock,
                    depthOfBookToolDock,
                    timeAndSalesToolDock,
                    orderEntryToolDock
                );
            }
#if !FREE && !DEBUG_FREE
            if (
                ConfigurationController.Instance.AppConfiguration.ShowDockableTitles != null
                && ConfigurationController.Instance.AppConfiguration.ShowDockableTitles == true
            )
            {
                chartToolDock.GripMode = GripMode.Visible;
                depthOfBookToolDock.GripMode = GripMode.Visible;
                timeAndSalesToolDock.GripMode = GripMode.Visible;
                orderEntryToolDock.GripMode = GripMode.Visible;
            }
            else
            {
                chartToolDock.GripMode = GripMode.Hidden;
                depthOfBookToolDock.GripMode = GripMode.Hidden;
                timeAndSalesToolDock.GripMode = GripMode.Hidden;
                orderEntryToolDock.GripMode = GripMode.Hidden;
            }
#endif
            var rootDock = CreateRootDock();

            rootDock.IsCollapsable = false;
            rootDock.ActiveDockable = mainView;
            rootDock.DefaultDockable = mainView;
            rootDock.VisibleDockables = CreateList<IDockable>(mainView);

            _rootDock = rootDock;

            return rootDock;
        }

        private ProportionalDock Create3x1Layout(
            ToolDock chartToolDock,
            ToolDock depthOfBookToolDock,
            ToolDock timeAndSalesToolDock,
            ToolDock orderEntryToolDock
        )
        {
            var middlePane = new ProportionalDock()
            {
                Id = "MiddlePane",
                Proportion = 0.30,
                Orientation = Orientation.Horizontal,
                VisibleDockables = CreateList<IDockable>(
                    depthOfBookToolDock,
                    new ProportionalDockSplitter(),
                    timeAndSalesToolDock,
                    new ProportionalDockSplitter(),
                    orderEntryToolDock
                ),
            };

            var topPane = new ProportionalDock()
            {
                Id = "TopPane",
                Proportion = 0.40,
                VisibleDockables = CreateList<IDockable>(chartToolDock),
            };

            var primaryPane = new ProportionalDock()
            {
                Id = "PrimaryPane",
                Orientation = Orientation.Vertical,
                VisibleDockables = CreateList<IDockable>(topPane, new ProportionalDockSplitter(), middlePane),
            };

            return new ProportionalDock() { Id = "MainView", VisibleDockables = CreateList<IDockable>(primaryPane) };
        }

        private ProportionalDock Create2x2Layout(
            ToolDock chartToolDock,
            ToolDock depthOfBookToolDock,
            ToolDock timeAndSalesToolDock,
            ToolDock orderEntryToolDock
        )
        {
            if (
                MainChartViewModel == null
                || MainDepthOfBookViewModel == null
                || MainTimeAndSalesViewModel == null
                || MainOrderEntryViewModel == null
            )
            {
                throw new InvalidOperationException("One or more ViewModels are not initialized.");
            }

            timeAndSalesToolDock.Proportion = 0.60;

            var leftPane = new ProportionalDock()
            {
                Id = "LeftPane",
                Proportion = 0.50,
                Orientation = Orientation.Vertical,
                VisibleDockables = CreateList<IDockable>(
                    timeAndSalesToolDock,
                    new ProportionalDockSplitter(),
                    depthOfBookToolDock
                ),
            };

            chartToolDock.Proportion = 0.70;

            var rightPane = new ProportionalDock()
            {
                Id = "RightPane",
                Proportion = 0.50,
                Orientation = Orientation.Vertical,
                VisibleDockables = CreateList<IDockable>(
                    chartToolDock,
                    new ProportionalDockSplitter(),
                    orderEntryToolDock
                ),
            };

            var primaryPane = new ProportionalDock()
            {
                Id = "PrimaryPane",
                Orientation = Orientation.Horizontal,
                VisibleDockables = CreateList<IDockable>(leftPane, new ProportionalDockSplitter(), rightPane),
            };

            return new ProportionalDock() { Id = "MainView", VisibleDockables = CreateList<IDockable>(primaryPane) };
        }

        public override IDockWindow? CreateWindowFrom(IDockable dockable)
        {
            var window = base.CreateWindowFrom(dockable);

            if (window != null)
            {
                window.Title = "Dock Avalonia Demo";
            }

            return window;
        }

        public override void InitLayout(IDockable layout)
        {
            ContextLocator = new Dictionary<string, Func<object?>> { ["MainView"] = () => _context };

            DockableLocator = new Dictionary<string, Func<IDockable?>>() { ["MainView"] = () => RootDock };

            HostWindowLocator = new Dictionary<string, Func<IHostWindow?>>
            {
                [nameof(IDockWindow)] = () => new HostWindow(),
            };

            base.InitLayout(layout);
        }

#if !FREE && !DEBUG_FREE
        public void AddChartViewModel(DoyenChartViewModel chartViewModel)
        {
            Dock.Model.Mvvm.Core.DockBase? root = RootDock!.DefaultDockable as Dock.Model.Mvvm.Core.DockBase;
            if (root == null)
                throw new InvalidOperationException("Root dockable does not exist.");
            var chartDock = DockHelper.GetDockable(root, "ChartDock") as ToolDock;
            if (chartDock == null || chartDock.VisibleDockables == null)
            {
                return;
            }
            int id = AdditionalChartViewModels.Count + 1;
            chartViewModel.Title = $"Chart {id}";
            chartViewModel.Id = $"ChartView{id}";
            chartViewModel.CanClose = false;
            chartViewModel.CanFloat = false;
            chartViewModel.CanPin = false;
            chartDock.VisibleDockables.Add(chartViewModel);
            chartDock.ActiveDockable = chartViewModel;
            AdditionalChartViewModels.Add(chartViewModel);
        }
#endif

        private List<DoyenChartViewModel> GetAllChartViewModels(Dock.Model.Mvvm.Core.DockBase root)
        {
            var chartViewModels = new List<DoyenChartViewModel>();
            for (int i = 1; i < ConfigurationController.Instance.AppConfiguration.MaximumChartWindows; i++)
            {
                string id = $"ChartView{i}";
                var chartViewModel = DockHelper.GetMvvmDockable(root, id) as DoyenChartViewModel;
                if (chartViewModel != null)
                {
                    chartViewModel.Id = id;
                    chartViewModels.Add(chartViewModel);
                }
            }
            return chartViewModels;
        }
    }
}
