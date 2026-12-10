/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using Avalonia.Controls;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.Doyen.Controllers;

namespace CrossExchange.Doyen.Views
{
    internal partial class DoyenTabControlView : UserControl, IDisposable
    {
        private DoyenTabControlViewModel? _viewModel => DataContext as DoyenTabControlViewModel;

        public DoyenTabControlView()
        {
            InitializeComponent();
            if (_viewModel == null) throw new InvalidOperationException($"{nameof(_viewModel)} is null.");
            _viewModel.TabCreatedEvent += _viewModel_TabCreatedEvent;
            _viewModel.TabDeletedEvent += _viewModel_TabDeletedEvent;
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (_viewModel == null) throw new InvalidOperationException($"{nameof(_viewModel)} is null.");
            LayoutsController.Instance.LoadLayout(nameof(DoyenTabControlView));
        }

        private void _viewModel_TabDeletedEvent(DoyenSymbolTab tabHeaderView)
        {
            if (tabHeaderView == null) throw new InvalidOperationException($"{nameof(DoyenSymbolTab)} is null.");
            if (tabHeaderView.TabHeaderView == null) throw new InvalidOperationException($"{nameof(DoyenTabHeaderView)} is null.");
            TabControlContainer.Children.Remove(tabHeaderView.TabHeaderView);
        }

        private void _viewModel_TabCreatedEvent(DoyenSymbolTab tab)
        {
            if(tab == null) throw new InvalidOperationException($"{nameof(DoyenSymbolTab)} is null.");
            if (tab.TabHeaderView == null) throw new InvalidOperationException($"{nameof(DoyenTabHeaderView)} is null.");
            TabControlContainer.Children.Add(tab.TabHeaderView);
        }

        public void Dispose()
        {
            if (_viewModel != null)
            {
                _viewModel.TabCreatedEvent -= _viewModel_TabCreatedEvent;
                _viewModel.TabDeletedEvent -= _viewModel_TabDeletedEvent;
            }
            LayoutsController.Instance.SaveLayout(nameof(DoyenTabControlView));
            GC.SuppressFinalize(this);
        }
    }
}