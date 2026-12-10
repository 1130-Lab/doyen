/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{
    internal partial class DoyenChartView : UserControl, IDoyenSingleInstanceView, IAsyncDisposable
    {
        private DoyenChartViewModel? _viewModel => DataContext as DoyenChartViewModel;

        public string? InstanceKey { get; private set; }
        public bool RequireGetKey => true;
        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }
        private bool _contextMenuInitialized = false;

        public DoyenChartView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            if (_viewModel == null)
                throw new Exception("DoyenChartView must have a DoyenChartViewModel as its DataContext.");
            _viewModel.ChartView = this;
            _viewModel.KeyBindingAddedEvent += _viewModel_KeyBindingAddedEvent;
            _viewModel.OnDisposedEvent += OnDisposed;
            _viewModel.IndicatorAddedEvent += _viewModel_IndicatorAddedEvent;
            _viewModel.IndicatorRemovedEvent += _viewModel_IndicatorRemovedEvent;
            foreach (var indicator in _viewModel.Indicators)
            {
                var addIndicatorMenuItem = new MenuItem() { Header = indicator, Tag = "Add_" + indicator };
                addIndicatorMenuItem.Click += MenuItem_Click;
                AddIndicatorContextMenu.Items.Add(addIndicatorMenuItem);
            }
            foreach (var indicator in _viewModel.GetActiveIndicatorTable())
            {
                var removeIndicatorMenuItem = new MenuItem()
                {
                    Header = indicator.Value,
                    Tag = "Remove_" + indicator.Key,
                };
                removeIndicatorMenuItem.Click += MenuItem_Click;
                RemoveIndicatorContextMenu.Items.Add(removeIndicatorMenuItem);
            }
            SetContextMenu(this, cxt_ChartMenu);
            CopyContextMenuToChart();
            _contextMenuInitialized = true;
#if FREE || DEBUG_FREE
            for (int i = cxt_ChartMenu.Items.Count - 1; i >= 0; i--)
            {
                var item = cxt_ChartMenu.Items[i];
                if (item is MenuItem menuItem)
                {
                    switch (menuItem.Header.ToString())
                    {
                        case "Remove":
                        case "Add":
                            var chartItem = menuItem.Items.FirstOrDefault(t => (t is MenuItem menuItem) && (menuItem.Header is string menuItemHeader) && menuItemHeader == "Chart");
                            menuItem.Items.Remove(chartItem);
                            break; 
                    }
                }
            }
#endif
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
        }

        private void SetContextMenu(Control parent, ContextMenu menu)
        {
            if (_contextMenuInitialized) return;
            foreach (var child in parent.GetVisualChildren())
            {
                child.SetValue(ContextMenu.ContextMenuProperty, menu);
                if (child.GetVisualChildren() != null)
                {
                    SetContextMenu((Control)child, menu);
                }
            }
        }

        private void CopyContextMenuToChart()
        {
            if (_contextMenuInitialized) return;
            if (chart_AvaPlot.Content is ScottPlot.Avalonia.AvaPlot plot)
            {
                plot.Menu?.Clear();
                plot.PointerPressed += (s, e) =>
                {
                    try
                    {
                        if (e.GetCurrentPoint(plot).Properties.IsRightButtonPressed)
                        {
                            cxt_ChartMenu.Open();
                        }
                        else if (e.GetCurrentPoint(plot).Properties.IsLeftButtonPressed && cxt_ChartMenu.IsOpen)
                        {
                            cxt_ChartMenu.Close();
                        }
                    }
                    catch
                    {
                    }
                };
            }
        }

        private void _viewModel_IndicatorAddedEvent(string indicatorName, string id)
        {
            var removeIndicatorMenuItem = new MenuItem() { Header = indicatorName, Tag = "Remove_" + indicatorName };
            removeIndicatorMenuItem.Click += MenuItem_Click;
            RemoveIndicatorContextMenu.Items.Add(removeIndicatorMenuItem);
        }

        private void _viewModel_IndicatorRemovedEvent(string id)
        {
            foreach (var item in RemoveIndicatorContextMenu.Items)
            {
                if (item is MenuItem menuItem && menuItem.Tag != null && menuItem.Tag.ToString() == "Remove_" + id)
                {
                    RemoveIndicatorContextMenu.Items.Remove(item);
                    break;
                }
            }
        }

        private void _viewModel_KeyBindingAddedEvent(Avalonia.Input.KeyBinding keybinding)
        {
            KeyBindings.Add(keybinding);
        }

        public string GetKey(ObservableObject viewModel)
        {
            if (viewModel is DoyenChartViewModel chartViewModel)
            {
                InstanceKey = $"{nameof(DoyenChartView)}_{chartViewModel.Symbol}{chartViewModel.Id}";
                return InstanceKey;
            }
            throw new InvalidOperationException("The provided view model is not of type DoyenChartViewModel.");
        }

        private async void OnDisposed()
        {
            await DisposeAsync();
        }

        public ValueTask DisposeAsync()
        {
            if (_viewModel != null)
            {
                _viewModel.OnDisposedEvent -= OnDisposed;
                _viewModel.KeyBindingAddedEvent -= _viewModel_KeyBindingAddedEvent;
            }
            OnDeletedEvent?.Invoke(this);
            return ValueTask.CompletedTask;
        }

        private void MenuItem_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
            {
                switch (item.Tag)
                {
#if !FREE && !DEBUG_FREE
                    case "AddChart":
                        _viewModel?.Add();
                        break;
                    case "RemoveChart":
                        _viewModel?.Close();
                        break;
#endif
                    case "Close":
                        cxt_ChartMenu.Close();
                        break;
                    case "Rename":
                        _viewModel?.Rename();
                        break;
                    case "ResetView":
                        _viewModel?.ResetView();
                        break;
                }
                if (item.Tag != null && _viewModel != null)
                {
                    string? tagString = item.Tag.ToString();
                    if (tagString != null)
                    {
                        if (tagString.StartsWith("Add_"))
                        {
                            var indicatorName = tagString.Substring("Add_".Length);
                            _viewModel.SelectedIndicator = indicatorName;
                            _viewModel.AddIndicatorCommand.Execute(null);
                            return;
                        }
                        if (tagString.StartsWith("Remove_"))
                        {
                            var indicatorName = tagString.Substring("Remove_".Length);
                            _viewModel.RemoveIndicatorByName(indicatorName);
                            return;
                        }
                    }
                }
            }
        }
    }
}
