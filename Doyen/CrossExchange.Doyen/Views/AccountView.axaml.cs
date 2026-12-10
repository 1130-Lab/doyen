/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.ViewModels;
using System;

namespace CrossExchange.Doyen.Views;

internal partial class AccountView : GridFilterUserControl
{
    private AccountViewModel? _viewModel => DataContext as AccountViewModel;
    private const string HotkeyContext = "Account";

    public AccountView()
    {
        InitializeComponent();
    }

    private void Instance_HotkeysUpdateEvent()
    {
        LoadHotkeys();
    }

    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        WindowsController.Instance.UpdateFocus(DoyenUIContextType.Account);
    }

    private void OnExceptionThrown(string message)
    {
        NotificationController.Instance.Show($"Account", message, Avalonia.Controls.Notifications.NotificationType.Warning);
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (_gridFilterViewModel == null) throw new Exception("AccountView must have a GridFilterViewModel as a child.");
        if (_gridFilterView == null) throw new Exception("GridFilterView should not be null.");
        if (_viewModel == null) throw new Exception("AccountView must have a AccountViewModel as its DataContext.");
        DataGrids.Add(datagrid_AccountBalances);
        _gridFilterViewModel.LoadFilterProperties(new DoyenBalance());
        _gridFilterViewModel.OnFilterChangedEvent += Gfvm_OnFilterChangedEvent;
        _viewModel.AvaloniaGridControl = this;
        _viewModel.OnExceptionThrown += OnExceptionThrown;
        AccountBalanceStackPanel.Children.Insert(0, _gridFilterView);
        LayoutsController.Instance.LoadLayout(nameof(AccountBalanceLayout));
        HotkeysController.Instance.HotkeysUpdateEvent += Instance_HotkeysUpdateEvent;
        LoadHotkeys();
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        Cleanup();
    }

    private void Gfvm_OnFilterChangedEvent(GridFilter filter)
    {
        if (_viewModel == null) throw new Exception("AccountView must have a AccountViewModel as its DataContext.");
        _viewModel.UpdateGridFilter(filter);
    }

    private void LoadHotkeys()
    {
        if (Avalonia.Controls.Design.IsDesignMode)
        {
            return;
        }

        if (_viewModel == null) throw new Exception("AccountView must have a AccountViewModel as its DataContext.");
        
        // Unregister old hotkeys for this context
        HotkeysController.Instance.HotkeyService.UnregisterAllInContext(HotkeyContext);
        
        // Register hotkeys using the centralized service
        foreach (DoyenHotkey accountHotkey in ConfigurationController.Instance.HotkeyConfiguration.AccountHotKeys)
        {
            var command = _viewModel.GetCommand(accountHotkey.AccountHotkeyCommand);
            if (command != null)
            {
                HotkeysController.Instance.HotkeyService.RegisterHotkey(
                    accountHotkey.AvaloniaKey,
                    accountHotkey.AvaloniaModifier,
                    command,
                    HotkeyContext
                );
            }
        }
    }

    private void Cleanup()
    {
        // Unregister all hotkeys for this view
        HotkeysController.Instance.HotkeyService.UnregisterAllInContext(HotkeyContext);
        
        // Unsubscribe from events
        HotkeysController.Instance.HotkeysUpdateEvent -= Instance_HotkeysUpdateEvent;
        
        if (_gridFilterViewModel != null)
        {
            _gridFilterViewModel.OnFilterChangedEvent -= Gfvm_OnFilterChangedEvent;
        }
        
        if (_viewModel != null)
        {
            _viewModel.OnExceptionThrown -= OnExceptionThrown;
        }
    }
}