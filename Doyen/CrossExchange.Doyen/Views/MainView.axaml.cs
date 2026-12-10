/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using Avalonia.Interactivity;
using CrossExchange.Doyen.Controllers;

namespace CrossExchange.Doyen.Views
{
    internal partial class MainView : UserControl
    {
        public MainView()
        {
            InitializeComponent();
        }

        protected override async void OnUnloaded(RoutedEventArgs e)
        {
            AppController.Instance.IsClosing = true;
            if (AppController.Instance.LoggedIn)
            {
                LayoutsController.Instance.Save();
                ConfigurationController.Instance.SaveConfiguration();
                AccountsController.Instance.SaveAccounts();
            }
            AppController.Instance.AppCancellationTokenSource.Cancel();
            base.OnUnloaded(e);
            if (ConfigurationController.Instance.AppConfiguration.UsageDataCollection)
            {
                await AppController.Instance.CommunityApi.EndUserSessionAsync(AppController.Instance.SessionId);
            }
        }
    }
}