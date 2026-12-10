/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;
using System;
using System.Linq;

namespace CrossExchange.Doyen.Views
{
    internal partial class DepthOfBookView : GridFilterUserControl, IDoyenSingleInstanceView
    {
        private DepthOfBookViewModel? _viewModel;

        public string? InstanceKey { get; private set; }
        public bool RequireGetKey => true;
        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public DepthOfBookView()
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

            _viewModel = DataContext as DepthOfBookViewModel;
            if (_gridFilterView == null) throw new Exception("DepthOfBookView must have a GridFilterView as a child.");
            if (_gridFilterViewModel == null) throw new Exception("DepthOfBookView must have a GridFilterViewModel as a child.");
            if (_viewModel == null) throw new Exception("DepthOfBookView must have a DepthOfBookViewModel as its DataContext.");
            dg_AskBook.PreparingCellForEdit += Dg_PreparingCellForEdit;
            dg_BidBook.PreparingCellForEdit += Dg_PreparingCellForEdit;
            DataGrids.Add(dg_AskBook);
            DataGrids.Add(dg_BidBook);
            _gridFilterViewModel.LoadFilterProperties(new DoyenBookLevel());
            DepthOfBookGridStackPanel.Children.Insert(0, _gridFilterView);
            _gridFilterViewModel.OnFilterChangedEvent += Gfvm_OnFilterChangedEvent;
            _viewModel.KeyBindingAddedEvent += _viewModel_KeyBindingAddedEvent;

            dg_AskBook.CellPointerPressed += Dg_AskBook_CellPointerPressed;
            dg_BidBook.CellPointerPressed += Dg_BidBook_CellPointerPressed;
            dg_BidBook.LoadingRow += Dg_LoadingRow;
            dg_AskBook.LoadingRow += Dg_LoadingRow;
            _viewModel.OnDisposedEvent += Cleanup;
            _viewModel.AvaloniaGridControl = this;
            _viewModel.InitializeLayout();
            ApplyDefaultSort();
        }

        protected override void OnUnloaded(RoutedEventArgs e)
        {
            base.OnUnloaded(e);
            Cleanup();
        }

        private void _viewModel_KeyBindingAddedEvent(Avalonia.Input.KeyBinding keybinding)
        {
            KeyBindings.Add(keybinding);
        }

        private void Dg_PreparingCellForEdit(object? sender, DataGridPreparingCellForEditEventArgs e)
        {
            e.EditingEventArgs.Handled = true;
        }

        private class TaggedRowStyle : Style
        {
            internal int Tag { get; private set; }
            internal TaggedRowStyle(int tag) : base(x => x.OfType<DataGridRow>())
            {
                Tag = tag;
            }
        }

        private void Dg_LoadingRow(object? sender, DataGridRowEventArgs e)
        {
            if (e.Row.DataContext is DoyenBookLevel item)
            {
                TaggedRowStyle? style = e.Row.Styles.FirstOrDefault() as TaggedRowStyle;
                if (item.UserLevel)
                {
                    if (style == null || style.Tag != 1)
                    {
                        e.Row.Foreground = Brushes.Green;
                    }
                }
                else if (style == null || style.Tag != 0)
                {
                    e.Row.Foreground = Brushes.White;
                }
            }
        }

        private void Dg_BidBook_CellPointerPressed(object? sender, DataGridCellPointerPressedEventArgs e)
        {
            DoyenBookLevel? bookLevel = e.Cell.DataContext as DoyenBookLevel ?? throw new InvalidOperationException("Cell data context must be a book level!");
            if (_viewModel == null) throw new Exception("DepthOfBookView must have a DepthOfBookViewModel as its DataContext.");
            _viewModel.BookLevelClicked(bookLevel);
        }

        private void Dg_AskBook_CellPointerPressed(object? sender, DataGridCellPointerPressedEventArgs e)
        {
            DoyenBookLevel? bookLevel = e.Cell.DataContext as DoyenBookLevel ?? throw new InvalidOperationException("Cell data context must be a book level!");
            if (_viewModel == null) throw new Exception("DepthOfBookView must have a DepthOfBookViewModel as its DataContext.");
            _viewModel.BookLevelClicked(bookLevel);
        }

        private void Gfvm_OnFilterChangedEvent(GridFilter filter)
        {
            if (_viewModel == null) throw new Exception("DepthOfBookView must have a DepthOfBookViewModel as its DataContext.");
            _viewModel.UpdateGridFilter(filter);
        }

        internal void combo_CondenseOptionChanged(object sender, SelectionChangedEventArgs args)
        {
            DepthOfBookViewModel? model = DataContext as DepthOfBookViewModel;
            if (model == null)
            {
                return;
            }
            model.CondenseOptionChanged();
        }

        internal void textbox_CondenseSizeChanged(object sender, TextChangedEventArgs args)
        {
            DepthOfBookViewModel? model = DataContext as DepthOfBookViewModel;
            if (model == null)
            {
                return;
            }
            model.CondenseSizeChanged();
        }

        private void ApplyDefaultSort()
        {
            DataGridSortDescription? realSortDescriptionBid = dg_BidBook.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals("Price"));
            realSortDescriptionBid = DataGridSortDescription.FromPath("Price", System.ComponentModel.ListSortDirection.Descending);
            dg_BidBook.CollectionView.SortDescriptions.Add(realSortDescriptionBid);

            DataGridSortDescription? realSortDescriptionAsk = dg_AskBook.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals("Price"));
            realSortDescriptionAsk = DataGridSortDescription.FromPath("Price", System.ComponentModel.ListSortDirection.Ascending);
            dg_AskBook.CollectionView.SortDescriptions.Add(realSortDescriptionAsk);
        }


        public string GetKey(ObservableObject viewModel)
        {
            if (viewModel is DepthOfBookViewModel dobViewModel)
            {
                InstanceKey = $"{nameof(DepthOfBookView)}_{dobViewModel.Symbol}";
                return InstanceKey;
            }
            throw new InvalidOperationException("The provided view model is not of type DepthOfBookViewModel.");
        }

        private void Cleanup()
        {
            if (_viewModel != null)
            {
                _viewModel.OnDisposedEvent -= Cleanup;
                _viewModel.KeyBindingAddedEvent -= _viewModel_KeyBindingAddedEvent;
            }
            
            if (_gridFilterViewModel != null)
            {
                _gridFilterViewModel.OnFilterChangedEvent -= Gfvm_OnFilterChangedEvent;
            }
            
            dg_AskBook.CellPointerPressed -= Dg_AskBook_CellPointerPressed;
            dg_BidBook.CellPointerPressed -= Dg_BidBook_CellPointerPressed;
            dg_BidBook.LoadingRow -= Dg_LoadingRow;
            dg_AskBook.LoadingRow -= Dg_LoadingRow;
            dg_AskBook.PreparingCellForEdit -= Dg_PreparingCellForEdit;
            dg_BidBook.PreparingCellForEdit -= Dg_PreparingCellForEdit;
            
            DataGrids.Clear();
            
            if (_gridFilterView != null)
            {
                DepthOfBookGridStackPanel.Children.Remove(_gridFilterView);
            }
            
            _gridFilterView = null;
            _gridFilterViewModel = null;
            OnDeletedEvent?.Invoke(this);
        }

        private void NumericUpDown_Spinned(object? sender, Avalonia.Controls.SpinEventArgs e)
        {
            if (_viewModel == null)
            {
                throw new InvalidOperationException($"{nameof(DepthOfBookView)} DataContext is not a {nameof(DepthOfBookViewModel)}.");
            }
            if (sender == null)
            {
                throw new ArgumentNullException(nameof(sender), "Sender cannot be null.");
            }
            _viewModel.DepthSpin(sender, e);
        }
    }
}