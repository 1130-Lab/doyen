/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Models.Utility;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.Doyen.ViewModels.Utility;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace CrossExchange.Doyen.Views
{
    public partial class GridFilterUserControl : UserControl
    {
        private IFontScalable? _viewModel;

        internal ObservableCollection<DataGrid> DataGrids { get; } = new ObservableCollection<DataGrid>();

        internal GridFilterView? _gridFilterView;
        internal GridFilterViewModel? _gridFilterViewModel;

        protected override void OnInitialized()
        {
            base.OnInitialized();
            _viewModel = DataContext as IFontScalable;
            if(_viewModel == null)
            {
                _viewModel = DataContext as FontScalableViewModel;
            }
            _gridFilterView = new GridFilterView();
            _gridFilterViewModel = new GridFilterViewModel();
            _gridFilterView.DataContext = _gridFilterViewModel;
            _gridFilterView.Initialize(this.Bounds.Width);
            DataGrids.CollectionChanged += DataGrids_CollectionChanged;
        }

        private void DataGrids_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if(e.NewItems != null)
            {
                SetDataGridHeaderFontSize();
            }
        }

        private void SetDataGridHeaderFontSize()
        {
            if(_viewModel == null) throw new Exception("GridFilterUserControl must have a FontScalableTool as its DataContext.");
            foreach (var grid in DataGrids)
            {
                foreach (var col in grid.Columns)
                {
                    col.HeaderTemplate = new FuncDataTemplate<object>((value, namescope) =>
                    {
                        TextBlock textBlock = new TextBlock
                        {
                            Text = value?.ToString(),
                            FontWeight = Avalonia.Media.FontWeight.Bold,
                            Margin = new Avalonia.Thickness(0, 0, 0, 0),
                            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                            TextWrapping = Avalonia.Media.TextWrapping.Wrap
                        };
                        textBlock.Bind(TextBlock.FontSizeProperty, new Binding("NormalFontSize") { Source = _viewModel });
                        return textBlock;
                    }, true);
                    if(col is DataGridTextColumn textColumn)
                    {
                        textColumn.Bind(DataGridTextColumn.FontSizeProperty, new Binding("NormalFontSize") { Source = _viewModel });
                    }
                }
            }
        }

        /// <summary>
        /// Applies the current filter and layout settings to the given DataGrid and GridFilterLayout.
        /// </summary>
        /// <param name="datagrid"></param>
        /// <param name="filter"></param>
        /// <param name="layout"></param>
        /// <exception cref="Exception"></exception>
        internal void ApplyFilterGridLayout(DataGrid datagrid, GridFilter filter, BaseGridFilterLayout layout)
        {
            if (_gridFilterView == null) throw new Exception("GridFilterView should not be null.");
            if (datagrid.CollectionView != null && datagrid.CollectionView.SortDescriptions != null)
            {
                layout.DataGridSortDescriptions = datagrid.CollectionView.SortDescriptions.Select(t => new GridSortDescriptor()
                {
                    PropertyName = t.PropertyPath,
                    SortDirection = t.Direction
                }).ToList();
            }
            layout.GridColumnLayouts = new System.Collections.Generic.List<GridColumnLayoutDescriptor>();
            // We should serialize the GridFilter object and not its resultant string, so we can rebuild and display it upon loading.
            // This requires us to refactor the GridFilter object to be serializable. We can't use ToString to generate the filter string.
            layout.GridFilter = filter.ToString();
            foreach (var column in datagrid.Columns)
            {
                if (column == null) throw new Exception("Column in datagrid_AccountBalances is null. This should not happen.");
                if (column.Header == null) throw new Exception("Column in datagrid_AccountBalances has a null header. This should not happen.");
                string? name = column.Header.ToString();
                if (name == null) throw new Exception("Column in datagrid_AccountBalances has a null header. This should not happen.");
                double width = column.ActualWidth;
                double displayIndex = column.DisplayIndex;
                layout.GridColumnLayouts.Add(new GridColumnLayoutDescriptor() { Header = name, Index = displayIndex, Width = width });
            }
        }

        internal void LoadFilterGridLayout(DataGrid datagrid, BaseGridFilterLayout layout)
        {
            if (_gridFilterView == null) throw new Exception("GridFilterView should not be null.");
            if (_gridFilterViewModel == null) throw new Exception("GridFilterViewModel should not be null.");
            if (layout.DataGridSortDescriptions != null && layout.DataGridSortDescriptions.Any())
            {
                List<DataGridSortDescription?> sortDescriptions = new List<DataGridSortDescription?>();
                foreach (GridSortDescriptor sortDescriptor in layout.DataGridSortDescriptions)
                {
                    DataGridSortDescription? realSortDescription = datagrid.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals(sortDescriptor.PropertyName));
                    if (realSortDescription != null)
                    {
                        // Direction is readonly . . .
                        while (realSortDescription.Direction != sortDescriptor.SortDirection)
                        {
                            realSortDescription.SwitchSortDirection();
                        }
                    }
                    else
                    {
                        realSortDescription = DataGridSortDescription.FromPath(sortDescriptor.PropertyName, sortDescriptor.SortDirection);
                        sortDescriptions.Add(realSortDescription);
                    }
                }
                datagrid.CollectionView.SortDescriptions.AddRange(sortDescriptions);
            }

            if (layout.GridColumnLayouts != null)
            {
                foreach (var column in layout.GridColumnLayouts)
                {
                    DataGridColumn? realColumn = datagrid.Columns.FirstOrDefault(t => t.Header != null && t.Header != null && t.Header.ToString()!.Equals(column.Header));
                    if (realColumn != null)
                    {
                        realColumn.Width = new DataGridLength(column.Width);
                        realColumn.DisplayIndex = (int)column.Index;
                    }
                }
            }

            if (layout.GridFilter != null)
            {
                _gridFilterViewModel.BuildFilterSerializedValue(layout.GridFilter);
            }
        }
    }
}
