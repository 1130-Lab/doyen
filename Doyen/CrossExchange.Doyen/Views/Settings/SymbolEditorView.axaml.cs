/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{

    internal partial class SymbolEditorView : UserControl
    {
        private SymbolEditorViewModel? _viewModel => DataContext as SymbolEditorViewModel;

        public SymbolEditorView()
        {
            InitializeComponent();
        }
    }

}