/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Websockets;
using SequelFilter;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class AccountViewModel : GridFilterEnabledViewModel, ISerializedLayout, IDisposable
    {
        public DoyenLayout? CurrentLayout { get; set; }

        [ObservableProperty]
        private string _visibleBalance = "";

        [ObservableProperty]
        private string _selectedAccount = string.Empty;

        [ObservableProperty]
        private List<string> _accountsList = new List<string>();

        private Dictionary<string, DoyenBalance> _currentPositionsTable = new Dictionary<string, DoyenBalance>();
        private DoyenBalance _totalBalanceItem = new DoyenBalance() { Account = "*", Exchange = "*", Symbol = "*" };
        private Dictionary<string, HashSet<string>> _invalidSymbolsByAccountName = new Dictionary<string, HashSet<string>>();

        [ObservableProperty]
        private ObservableCollection<DoyenBalance> _currentPositionsData = new ObservableCollection<DoyenBalance>();

        private SemaphoreSlim _refreshLock = new SemaphoreSlim(1, 1);

        public AccountViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }

            AccountsController.Instance.AccountUpdatedEvent += AccountController_ExchangesUpdatedEvent;
            AccountController_ExchangesUpdatedEvent();
            LayoutsController.Instance.AddControl(nameof(AccountBalanceLayout), this);
            Task.Factory.StartNew(async () => await RefreshOnIntervalAsync(3000, AppController.Instance.AppCancellationTokenSource.Token));
        }

        public string SaveLayout()
        {
            AccountBalanceLayout layout = new AccountBalanceLayout();
            if (AvaloniaGridControl == null) return CurrentLayout?.Json ?? string.Empty;
            // This needs to be replaced with an interface or abstract class to align with MVVM.
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.ApplyFilterGridLayout(grid, GridFilter, layout);
            }
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string layout)
        {
            AccountBalanceLayout? accountBalanceLayout = JsonSerializer.Deserialize<AccountBalanceLayout>(layout);
            if (accountBalanceLayout == null) throw new Exception("Layout is null. This should not happen.");
            if (AvaloniaGridControl == null) return;
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                AvaloniaGridControl.LoadFilterGridLayout(grid, accountBalanceLayout);
            }
            CurrentLayout = accountBalanceLayout;
        }

        private void AccountController_ExchangesUpdatedEvent()
        {
            _currentPositionsTable.Clear();
            AccountsList.Clear();
            CurrentPositionsData.Clear();
            _invalidSymbolsByAccountName.Clear();
            bool didFindBalances = false;
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null)
                {
                    if (account.ExchangeClient == null) throw new Exception("ExchangeClient should not be null");
                    account.ExchangeClient.AccountBalancesUpdatedEvent += Client_AccountBalancesUpdatedEvent;
                    foreach (var balance in account.ExchangeClient.Balances)
                    {
                        UpdateCurrentPositions(balance.Value);
                        didFindBalances = true;
                    }
                }
            }
            if (!didFindBalances)
            {
                ApplyGridFilter();
            }
        }

        private async Task RefreshOnIntervalAsync(int intervalMs, CancellationToken cancelToken)
        {
            while (!cancelToken.IsCancellationRequested)
            {
                await _refreshLock.WaitAsync();
                try
                {
                    await Task.Delay(intervalMs, cancelToken);
                    if (cancelToken.IsCancellationRequested) break;
                    if(WindowsController.Instance.CurrentWindowContext == DoyenUIContextType.Account)
                    {
                        await Refresh();
                    }
                }
                catch (Exception ex)
                {
                    Trace.WriteLine($"Error during refresh: {ex.Message}");
                }
                finally
                {
                    _refreshLock.Release();
                }
            }
        }

        internal async Task Refresh()
        {
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.PrivateAPIKey != null && account.PublicAPIKey != null && account.ExchangeClient != null)
                {
                    if (account.ExchangeClient.AuthenticatedWebsocketState == CEWebSocketState.Connected)
                    {
                        if(!_invalidSymbolsByAccountName.TryGetValue(accountName, out HashSet<string>? invalidSymbols))
                        {
                            invalidSymbols = new HashSet<string>();
                            _invalidSymbolsByAccountName.Add(accountName, invalidSymbols);
                        }
                        foreach (var balance in account.ExchangeClient.Balances)
                        {
                            if (balance.Value.ExchangeRatePair != null && !_invalidSymbolsByAccountName[accountName].Contains(balance.Value.ExchangeRatePair))
                            {
                                try
                                {
                                    balance.Value.ExchangeRate = await account.ExchangeClient.GetSymbolQuote(balance.Value.ExchangeRatePair);
                                }
                                catch (Exception ex)
                                {
                                    Log.Logger.Warning(ex, "Failed to fetch exchange rate for {pair} on account {account}", balance.Value.ExchangeRatePair, accountName);
                                    balance.Value.ExchangeRate = null; // Set to null if fetching fails
                                    invalidSymbols.Add(balance.Value.ExchangeRatePair);
                                }
                            }
                        }
                    }
                    else
                    {
                        return;
                    }
                }
            }
            foreach (var balance in CurrentPositionsData)
            {
                UpdateCurrentPositions(balance);
            }
        }

        private void Client_AccountBalancesUpdatedEvent(DoyenBalance balance)
        {
            UpdateCurrentPositions(balance);
        }

        private void UpdateCurrentPositions(DoyenBalance balance)
        {
            Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
            {
                string key = GetPositionKey(balance);
                if (!_currentPositionsTable.TryGetValue(key, out DoyenBalance? existingBalance))
                {
                    _currentPositionsTable.Add(key, balance);
                    CurrentPositionsData.Add(balance);
                }
                else
                {
                    _currentPositionsTable[key].Locked = balance.Locked;
                    _currentPositionsTable[key].Available = balance.Available;
                    _currentPositionsTable[key].ExchangeRate = balance.ExchangeRate;
                    OnCurrentPositionsDataChanged(CurrentPositionsData);
                }
                ApplyGridFilter();
            });
        }

        private string GetPositionKey(DoyenBalance balance)
        {
            if (balance == null)
            {
                throw new ArgumentNullException(nameof(balance), "Balance cannot be null.");
            }
            else if (balance.Exchange == null)
            {
                throw new ArgumentNullException(nameof(balance.Exchange), "Balance Exchange cannot be null.");
            }
            return $"{balance.Exchange.ToString()}-{balance.Symbol}";
        }

        public override void ApplyGridFilter()
        {
            if (GridFilterExpression != null)
            {
                foreach (var item in _currentPositionsTable)
                {
                    DoyenBalance balance = item.Value;

                    if (GridFilterExpression.Matches(balance))
                    {
                        if (!CurrentPositionsData.Contains(balance))
                        {
                            CurrentPositionsData.Add(balance);
                        }
                    }
                    else if (CurrentPositionsData.Contains(balance))
                    {
                        CurrentPositionsData.Remove(balance);
                    }
                }
            }
            else
            {
                foreach (var balance in _currentPositionsTable)
                {
                    if (!CurrentPositionsData.Contains(balance.Value))
                    {
                        CurrentPositionsData.Add(balance.Value);
                    }
                }
            }
            _totalBalanceItem.Available = CurrentPositionsData.Sum(t => t.Available);
            _totalBalanceItem.Locked = CurrentPositionsData.Sum(t => t.Locked);
            decimal totalBalance = _currentPositionsTable.Values.Sum(t => t.Total);
            string percentage = totalBalance > 0m ? (_totalBalanceItem.Total / totalBalance).ToString("0.00%") : "0.00%";
            VisibleBalance = $"Visible Balance: {_totalBalanceItem.Total} / {totalBalance} ({percentage})";
        }

        internal RelayCommand GetCommand(AccountHotkeyCommandType command)
        {
            return command switch
            {
                AccountHotkeyCommandType.Refresh => new RelayCommand(async () =>
                {
                    Trace.WriteLine("Refreshing"); 
                    await Refresh();
                }),
                _ => new RelayCommand(() => Trace.WriteLine($"Command {command} not implemented.")),
                //_ => throw new ArgumentOutOfRangeException(nameof(command), command, null)
            };
        }

        public override void Dispose()
        {
            _currentPositionsTable.Clear();
            _invalidSymbolsByAccountName.Clear();
            AccountsController.Instance.AccountUpdatedEvent -= AccountController_ExchangesUpdatedEvent;
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account != null && account.ExchangeClient != null)
                {
                    account.ExchangeClient.AccountBalancesUpdatedEvent -= Client_AccountBalancesUpdatedEvent;
                }
            }
            _refreshLock.Dispose();
            _invalidSymbolsByAccountName.Clear();
            _currentPositionsTable.Clear();
            CurrentPositionsData.Clear();
            AccountsList.Clear();
            base.Dispose();
        }
    }
}