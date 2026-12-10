/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views;

internal partial class HotKeysEditorView : UserControl, IDisposable
{
    private HotKeysEditorViewModel? _viewModel => DataContext as HotKeysEditorViewModel;

    public HotKeysEditorView()
    {
        InitializeComponent();
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (_viewModel == null) throw new System.Exception("HotKeysEditorView must have a HotKeysEditorViewModel as its DataContext.");
        List<DoyenHotkey> hotkeys = _viewModel.GetHotkeys();
        foreach(var hotkey in hotkeys)
        {
            switch(hotkey.Context)
            {
                case Controllers.DoyenUIContextType.Account:
                    HotKeySettingControlView accountView = new HotKeySettingControlView();
                    if(accountView.ViewModel == null) throw new System.Exception("HotKeySettingControlView must have a HotKeySettingControlViewModel as its DataContext.");
                    accountView.ViewModel.LoadHotkey(hotkey);
                    stack_AccountHotkeys.Children.Add(accountView);
                    break;
                case Controllers.DoyenUIContextType.Trading:
                    HotKeySettingControlView traderView = new HotKeySettingControlView();
                    if (traderView.ViewModel == null) throw new System.Exception("HotKeySettingControlView must have a HotKeySettingControlViewModel as its DataContext.");
                    traderView.ViewModel.LoadHotkey(hotkey);
                    stack_TraderHotkeys.Children.Add(traderView);
                    break;
                case Controllers.DoyenUIContextType.Global:
                    HotKeySettingControlView globalView = new HotKeySettingControlView();
                    if (globalView.ViewModel == null) throw new System.Exception("HotKeySettingControlView must have a HotKeySettingControlViewModel as its DataContext.");
                    globalView.ViewModel.LoadHotkey(hotkey);
                    stack_GlobalHotkeys.Children.Add(globalView);
                    break;
            }
        }
    }

    public void Dispose()
    {
        if (_viewModel != null)
        {
            _viewModel.Dispose();
        }
        foreach (var child in stack_AccountHotkeys.Children)
        {
            if (child is HotKeySettingControlView accountView && accountView.ViewModel != null)
            {
                accountView.ViewModel.Dispose();
            }
        }
        foreach (var child in stack_TraderHotkeys.Children)
        {
            if (child is HotKeySettingControlView traderView && traderView.ViewModel != null)
            {
                traderView.ViewModel.Dispose();
            }
        }
        foreach (var child in stack_GlobalHotkeys.Children)
        {
            if (child is HotKeySettingControlView globalView && globalView.ViewModel != null)
            {
                globalView.ViewModel.Dispose();
            }
        }
    }
}