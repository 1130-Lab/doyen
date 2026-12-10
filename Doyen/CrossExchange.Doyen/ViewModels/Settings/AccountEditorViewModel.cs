/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Models.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class AccountEditorViewModel : FontScalableViewModel, IDisposable
    {
        [ObservableProperty]
        private string _accountName = string.Empty;

        [ObservableProperty]
        private CEExchangeType _selectedExchange = CEExchangeType.Unknown;

        [ObservableProperty]
        private string _selectedExchangeLogin = "Login to Exchange";

        [ObservableProperty]
        private List<CEExchangeType> _exchanges = new List<CEExchangeType>()
        {
            CEExchangeType.BinanceUS,
            CEExchangeType.Kraken,
            CEExchangeType.CryptoCom,
            CEExchangeType.Gemini,
            CEExchangeType.Coinbase,
        };

        [ObservableProperty]
        private List<string> _accountList = new List<string>();

        [ObservableProperty]
        private string _selectedAccount = string.Empty;

        [ObservableProperty]
        private string _publicKey = string.Empty;

        [ObservableProperty]
        private string _secretKey = string.Empty;

        [ObservableProperty]
        private bool _showPublicKey = false;

        [ObservableProperty]
        private bool _showPrivateKey = false;

        [ObservableProperty]
        private bool _isExchangeEnabled = true;

        [ObservableProperty]
        private bool _loadExchangeSymbols = true;

        [ObservableProperty]
        private bool _isOrderBookEnabled = true;

        [ObservableProperty]
        private bool _isTimeSalesEnabled = true;

        [ObservableProperty]
        private bool _isTradingEnabled = true;

        [ObservableProperty]
        private bool _isChartingEnabled = true;

        [ObservableProperty]
        private bool _settingsChanged = false;

        [ObservableProperty]
        private string _accountHelpUrl = "https://doyentrading.com/guide";

        [ObservableProperty]
        private string _accountWebsiteUrl = "https://doyentrading.com/guide";

        public AccountEditorViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            InitializeSettings();
            PropertyChanged += AccountEditorViewModel_PropertyChanged;
        }

        private void AccountEditorViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case "SelectedAccount":
                    LoadAccountSettings();
                    break;
                default:
                    if (e.PropertyName != "SettingsChanged")
                    {
                        SettingsChanged = true;
                    }
                    break;
            }
        }

        private void LoadAccountSettings()
        {
            if (AccountsController.Instance.Accounts.TryGetValue(SelectedAccount, out DoyenAccount? account) && account != null)
            {
                LoadDoyenAccount(account);
            }
            SettingsChanged = false;
        }

        private void InitializeSettings()
        {
            foreach (var account in AccountsController.Instance.Accounts)
            {
                AccountList.Add(account.Key);
            }
        }

        [RelayCommand]
        private async Task SaveAccount()
        {
            var account = CreateDoyenAccount();
            SettingsChanged = false;
            _ = Task.Factory.StartNew(async () =>
            {
                await AccountsController.Instance.CreateOrUpdateAccount(account, true);
            });
        }

        [RelayCommand]
        private void RemoveAccount()
        {

        }


        [RelayCommand]
        private void CreateAccount()
        {

        }

        [RelayCommand]
        private void RevealPublicKey()
        {
            ShowPublicKey = !ShowPublicKey;
        }

        [RelayCommand]
        private void RevealPrivateKey()
        {
            ShowPrivateKey = !ShowPrivateKey;
        }

        internal DoyenAccount CreateDoyenAccount()
        {
            return new DoyenAccount
            {
                AccountName = AccountName,
                Exchange = SelectedExchange,
                PublicAPIKey = PublicKey.Replace("\\n", "\n"),
                PrivateAPIKey = SecretKey.Replace("\\n", "\n"),
                Enabled = IsExchangeEnabled,
                GetSymbols = LoadExchangeSymbols,
                OrderBookEnabled = IsOrderBookEnabled,
                TimeSalesEnabled = IsTimeSalesEnabled,
                TradingEnabled = IsTradingEnabled,
                ChartingEnabled = IsChartingEnabled,
                WebsiteUrl = AccountWebsiteUrl,
                HelpUrl = AccountHelpUrl
            };
        }

        internal void LoadDoyenAccount(DoyenAccount account)
        {
            if (account == null) throw new ArgumentNullException(nameof(account));
            AccountName = account.AccountName ?? string.Empty;
            AccountHelpUrl = account.HelpUrl ?? "https://doyentrading.com/guide";
            AccountWebsiteUrl = account.WebsiteUrl ?? "https://doyentrading.com/guide";
            SelectedExchange = account.Exchange;
            PublicKey = account.PublicAPIKey ?? string.Empty;
            SecretKey = account.PrivateAPIKey ?? string.Empty;
            IsExchangeEnabled = account.Enabled;
            LoadExchangeSymbols = account.GetSymbols;
            IsOrderBookEnabled = account.OrderBookEnabled;
            IsTimeSalesEnabled = account.TimeSalesEnabled;
            IsTradingEnabled = account.TradingEnabled;
            IsChartingEnabled = account.ChartingEnabled;

            SelectedExchangeLogin = $"{SelectedExchange.ToString()} Login";
        }

        partial void OnIsExchangeEnabledChanged(bool value)
        {
            if (!value)
            {
                LoadExchangeSymbols = false;
                IsOrderBookEnabled = false;
                IsTimeSalesEnabled = false;
                IsTradingEnabled = false;
                IsChartingEnabled = false;
            }
        }

        public new void Dispose()
        {
            PropertyChanged -= AccountEditorViewModel_PropertyChanged;
            AccountList.Clear();
            AccountName = string.Empty;
            SelectedExchange = CEExchangeType.Unknown;
            SelectedExchangeLogin = "Login to Exchange";
            PublicKey = string.Empty;
            SecretKey = string.Empty;
            ShowPublicKey = false;
            ShowPrivateKey = false;
            IsExchangeEnabled = true;
            LoadExchangeSymbols = true;
            IsOrderBookEnabled = true;
            IsTimeSalesEnabled = true;
            IsTradingEnabled = true;
            IsChartingEnabled = true;
        }
    }
}
