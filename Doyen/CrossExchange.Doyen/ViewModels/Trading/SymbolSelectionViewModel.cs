/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels.Utility;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class SymbolSelectionViewModel : FontScalableViewModel, IDisposable
    {
        internal event OnSymbolSelected? SymbolSelectedEvent;
        internal delegate void OnSymbolSelected(string symbol);

        [ObservableProperty]
        private string _symbol = string.Empty;

        [ObservableProperty]
        private List<string> _symbolsList = new List<string>();

        [ObservableProperty]
        private string _symbolCount = string.Empty;

        [ObservableProperty]
        private bool _symbolSelectionMinimized = false;

        [ObservableProperty]
        private bool _symbolSelectionMinimizedFalse = true;

        [ObservableProperty]
        private bool _isValidSymbol = false;

        private HashSet<string> _activeSymbols = new HashSet<string>();

        public SymbolSelectionViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            AccountsController.Instance.AccountUpdatedEvent += AccountsController_AccountUpdatedEvent;
            AccountsController_AccountUpdatedEvent();
        }

        private void AccountsController_AccountUpdatedEvent()
        {
            SymbolsList = AccountsController.Instance.GlobalSymbols.ToList();
            SymbolCount = $"{SymbolsList.Count} found";
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.PropertyName == nameof(Symbol))
            {
                IsValidSymbol = !_activeSymbols.Contains(Symbol) && !string.IsNullOrWhiteSpace(Symbol) && SymbolsList.Contains(Symbol);
            }
        }

        internal void SetSymbolActive(string symbol)
        {
            _activeSymbols.Add(symbol);
            SymbolsList.Remove(symbol);
            if (Symbol == symbol)
            {
                IsValidSymbol = false;
            }
        }

        internal void SetSymbolInactive(string symbol)
        {
            _activeSymbols.Remove(symbol);
            SymbolsList.Add(symbol);
            if (Symbol == symbol)
            {
                IsValidSymbol = true;
            }
        }

        [RelayCommand]
        internal void MinimizeSymbolSelection()
        {
            SymbolSelectionMinimized = !SymbolSelectionMinimized;
            SymbolSelectionMinimizedFalse = !SymbolSelectionMinimized;
        }

        [RelayCommand]
        internal void Select()
        {
            SymbolSelectedEvent?.Invoke(Symbol);
        }

        public new void Dispose()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            AccountsController.Instance.AccountUpdatedEvent -= AccountsController_AccountUpdatedEvent;
            SymbolSelectedEvent = null;
        }
    }
}
