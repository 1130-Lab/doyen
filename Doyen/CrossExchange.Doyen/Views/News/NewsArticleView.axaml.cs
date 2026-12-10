/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{
    internal partial class NewsArticleView : UserControl
    {
        private NewsArticleViewModel? _viewModel;

        public NewsArticleView()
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
            _viewModel = DataContext as NewsArticleViewModel;
            if (_viewModel == null)
                throw new System.Exception("NewsArticleView must have a NewsArticleViewModel as its DataContext.");
        }
    }
}
