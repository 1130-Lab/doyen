/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Styling;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.Doyen.Services;
using SukiUI;
using SukiUI.Controls;
using System;

namespace CrossExchange.Doyen.Views
{
    internal partial class MainWindow : SukiWindow
    {
        internal static MainWindow? Instance { get; private set; }
        internal MainWindowModel? ViewModel => Instance?.DataContext as MainWindowModel;
        internal MainViewModel? MainViewModel => Content as MainViewModel;

        public MainWindow()
        {
            InitializeComponent();
            Instance = this;
            DoyenWindow mainWindow = new DoyenWindow(0, DoyenUIContextType.Global, this);
            mainWindow.Title = $"{AppController.Instance.ApplicationName} Edition - v{AppController.Instance.ApplicationVersion}";
            SukiTheme.GetInstance().ChangeBaseTheme(ThemeVariant.Dark);
            AppController.Instance.MainWindow = this;
            if(MainViewModel == null) throw new InvalidOperationException("MainViewModel is not initialized.");
            WindowsController.Instance.AddWindow(0, mainWindow);
            
            HotkeyService.Instance.AttachToMainWindow(this);
            
            Closing += (s, e) =>
            {
                HotkeyService.Instance.Dispose();
            };
        }
    }
}