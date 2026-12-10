/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.WebAPI.Shared.Models.Public;
using System;
using System.Globalization;
using System.Linq;

namespace CrossExchange.Doyen.Views
{
    internal partial class DoyenNewsFeedView : UserControl, IDoyenSingleInstanceView, IDisposable
    {
        private DoyenNewsFeedViewModel? _viewModel => DataContext as DoyenNewsFeedViewModel;
        public string? InstanceKey { get; private set; }
        public bool RequireGetKey => true;
        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public DoyenNewsFeedView()
        {
            InitializeComponent();
            dg_NewsArticles.CellPointerPressed += DataGrid_CellPointerPressed;
        }

        protected override async void OnInitialized()
        {
            base.OnInitialized();
            if (_viewModel == null)
            {
                throw new InvalidOperationException("DoyenNewsFeedViewModel is not set as DataContext.");
            }

            if (!_viewModel.HasArticles)
            {
                await _viewModel.InitializeAsync();
            }
            if (_viewModel.RequiresReload)
            {
                _viewModel.Reload();
            }
            ApplyDefaultSort();
        }

        private void ApplyDefaultSort()
        {
            DataGridSortDescription? realSortDescriptionBid = dg_NewsArticles.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals("PublishDate"));
            realSortDescriptionBid = DataGridSortDescription.FromPath("PublishDate", System.ComponentModel.ListSortDirection.Descending);
            dg_NewsArticles.CollectionView.SortDescriptions.Add(realSortDescriptionBid);
        }


        private void DataGrid_CellPointerPressed(object? sender, DataGridCellPointerPressedEventArgs e)
        {
            if (_viewModel == null)
            {
                throw new InvalidOperationException("DoyenNewsFeedViewModel is not set as DataContext.");
            }
            if (e.Row.DataContext is News article)
            {
                _viewModel.SelectedArticle.LoadArticle(article);
            }
        }

        public string GetKey(ObservableObject viewModel)
        {
            if (viewModel is DoyenNewsFeedViewModel newsViewModel)
            {
                InstanceKey = $"{nameof(DoyenNewsFeedView)}_{newsViewModel.WindowKey}";
                return InstanceKey;
            }
            throw new InvalidOperationException("The provided view model is not of type DoyenNewsFeedViewModel.");
        }

        public void Dispose()
        {
            if (_viewModel != null)
            {
                _viewModel.Dispose();
            }
        }
    }

    internal sealed class SentimentToBrushConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            string? sentiment = value as string;
            if (string.Equals(sentiment, "Positive", StringComparison.OrdinalIgnoreCase))
            {
                return Brushes.Green;
            }

            if (string.Equals(sentiment, "Negative", StringComparison.OrdinalIgnoreCase))
            {
                return Brushes.Red;
            }

            return Brushes.White;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    internal sealed class SymbolToBrushConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            string? symbol = value as string;
            if (string.IsNullOrWhiteSpace(symbol))
            {
                return Brushes.White;
            }
            return SymbolMappingHelper.GetSymbolColor(symbol);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
