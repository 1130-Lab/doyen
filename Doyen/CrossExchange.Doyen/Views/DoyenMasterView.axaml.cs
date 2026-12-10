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
using Serilog;
using SukiUI.Controls;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Views;

internal partial class DoyenMasterView : UserControl, IAsyncDisposable
{
    internal static DoyenMasterView? Instance { get; set; }
    private DoyenMasterViewModel? _viewModel => DataContext as DoyenMasterViewModel;

    public DoyenMasterView()
    {
        InitializeComponent();
        Instance = this;
        HotkeysController.Instance.HotkeysUpdateEvent += Instance_HotkeysUpdateEvent;
    }

    private void Instance_HotkeysUpdateEvent()
    {
        LoadHotkeys();
    }

    protected override async void OnInitialized()
    {
        base.OnInitialized();
        if (_viewModel == null) throw new Exception("DoyenMasterView must have a DoyenMasterViewModel as its DataContext.");

        try
        {
            LayoutsController.Instance.LoadLayout(nameof(MainWindowLayout));
            await _viewModel.Initialize();
            LoadHotkeys();
            _viewModel.SwitchToTabEvent += _viewModel_SwitchToTabEvent;
            _viewModel.ResizedEvent += _viewModel_ResizedEvent;
            Bounds = Bounds.WithWidth(_viewModel.GetWidth()).WithHeight(_viewModel.GetHeight());
        }
        catch (Exception ex)
        {
            Log.ForContext<DoyenMasterView>().Fatal(ex, "Failed to initialize DoyenMasterView — UI will be blank");
            NotificationController.Instance.Show(
                "Startup Error",
                $"A critical error occurred during initialization: {ex.Message}",
                Avalonia.Controls.Notifications.NotificationType.Error);
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if(_viewModel == null) throw new Exception("DoyenMasterView must have a DoyenMasterViewModel as its DataContext.");
        _viewModel.Resized(e.NewSize.Width, e.NewSize.Height);
    }

    private void _viewModel_ResizedEvent(double width, double height)
    {
        Width = width;
        Height = height;
    }

    private void _viewModel_SwitchToTabEvent(string tabName)
    {
        MasterSidemenu.SelectedItem = MasterSidemenu.Items.FirstOrDefault(item => item is SukiSideMenuItem && ((SukiSideMenuItem)item).Header!.ToString() == tabName);
    }

    private void LoadHotkeys()
    {
        if (Avalonia.Controls.Design.IsDesignMode)
        {
            return;
        }
        if (_viewModel == null) throw new Exception("DoyenMasterView must have a DoyenMasterViewModel as its DataContext.");
        if (MainWindow.Instance == null) throw new Exception("MainWindow instance is not available.");
        MainWindow.Instance.KeyBindings.Clear();
        foreach (DoyenHotkey globalHotkey in ConfigurationController.Instance.HotkeyConfiguration.GlobalHotKeys)
        {
            MainWindow.Instance.KeyBindings.Add(new Avalonia.Input.KeyBinding()
            {
                Command = _viewModel.GetCommand(globalHotkey.GlobalHotkeyCommand),
                Gesture = new KeyGesture(globalHotkey.AvaloniaKey, globalHotkey.AvaloniaModifier)
            });
        }
    }

    private void GridSplitter_DoubleTapped(object? sender, Avalonia.Input.TappedEventArgs e)
    {
        if (ContentGrid.RowDefinitions[2].ActualHeight <= 15)
        {
            ContentGrid.RowDefinitions[2].Height = new GridLength(1, GridUnitType.Star);
            ContentGrid.RowDefinitions[1].Height = new GridLength(3, GridUnitType.Pixel);
            ContentGrid.RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
        }
        else
        {
            ContentGrid.RowDefinitions[2].Height = new GridLength(15, GridUnitType.Pixel);
            ContentGrid.RowDefinitions[1].Height = new GridLength(3, GridUnitType.Pixel);
            ContentGrid.RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
        }
    }

    public async ValueTask DisposeAsync()
    {
        HotkeysController.Instance.HotkeysUpdateEvent -= Instance_HotkeysUpdateEvent;
        if (_viewModel != null)
        {
            await _viewModel.DisposeAsync();
            Instance = null;
            DataContext = null;
        }
    }
}