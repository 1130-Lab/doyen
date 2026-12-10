/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Models;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.Controllers
{
    internal class AccountsController : IDisposable
    {
        private static AccountsController _instance = new Lazy<AccountsController>().Value;
        internal static AccountsController Instance => _instance ?? throw new InvalidOperationException("AccountsController instance is not initialized.");

        internal event OnAccountLoading? AccountLoadingEvent;
        internal delegate void OnAccountLoading(string accountName);

        internal event AccountUpdated? AccountUpdatedEvent;
        internal delegate void AccountUpdated();

        internal event MasterDepthOfBooksUpdated? MasterDepthOfBooksUpdatedEvent;
        internal delegate void MasterDepthOfBooksUpdated(Dictionary<string, DoyenMasterDepthOfBook?> masterDepthOfBooks);

        private SemaphoreSlim _masterOrderBooksLock = new SemaphoreSlim(1, 1);
        private SemaphoreSlim _masterCandlestickLock = new SemaphoreSlim(1, 1);

        internal Dictionary<string, DoyenAccount> Accounts = new Dictionary<string, DoyenAccount>();
        internal Dictionary<CEExchangeType, DoyenExchange> DoyenExchangesByType = new Dictionary<CEExchangeType, DoyenExchange>();
        internal Dictionary<string, DoyenExchange> DoyenExchangesByName = new Dictionary<string, DoyenExchange>();

        private List<DoyenAccount> _accountsToReconnect = new List<DoyenAccount>();

        internal Dictionary<string, DoyenMasterDepthOfBook?> MasterDepthOfBooks { get; private set; } = new Dictionary<string, DoyenMasterDepthOfBook?>();
        internal Dictionary<string, DoyenMasterCandlesticks?> MasterCandlesticks { get; private set; } = new Dictionary<string, DoyenMasterCandlesticks?>();

        /// <summary>
        /// Contains all global symbol pairs across all exchanges.
        /// </summary>
        internal HashSet<string> GlobalSymbols = new HashSet<string>();

        /// <summary>
        /// Contains all individual symbol names across all exchanges.
        /// </summary>
        internal HashSet<string> GlobalAssets = new HashSet<string>();

        internal void SaveAccounts()
        {
            foreach (var account in Accounts)
            {
                SaveAccount(account.Value);
            }
        }

        internal async Task LoadAccountsAsync()
        {
            string path = Paths.Exchanges;
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            List<string> files = Directory.GetFiles(path, "*.json").ToList();
            files.AddRange(Directory.GetFiles(path, "*.enc").ToList());

            DoyenAccount[] defaultExchangeConfigurations = new DoyenAccount[6] {
                    new DoyenAccount()
                    {
                        AccountName = "Doyen Sim",
                        Exchange = CEExchangeType.Simulated,
                        Enabled = true,
                        GetSymbols = true,
                        OrderBookEnabled = true,
                        TimeSalesEnabled = true,
                        ChartingEnabled = true,
                        TradingEnabled = true,
                        HelpUrl = ConfigurationController.Instance.RoutesConfiguration.Guide,
                        WebsiteUrl = ConfigurationController.Instance.RoutesConfiguration.BaseWebsiteUrl
                    },
                    new DoyenAccount()
                    {
                        AccountName = "BinanceUS",
                        Exchange = CEExchangeType.BinanceUS,
                        Enabled = true,
                        GetSymbols = true,
                        OrderBookEnabled = true,
                        TimeSalesEnabled = true,
                        ChartingEnabled = true,
                        TradingEnabled = true,
                        HelpUrl = ConfigurationController.Instance.RoutesConfiguration.Guide + "#binance",
                        WebsiteUrl = "https://www.binance.us/login"
                    },
                    new DoyenAccount()
                    {
                        AccountName = "Kraken",
                        Exchange = CEExchangeType.Kraken,
                        Enabled = true,
                        GetSymbols = true,
                        OrderBookEnabled = true,
                        TimeSalesEnabled = true,
                        ChartingEnabled = true,
                        TradingEnabled = true,
                        HelpUrl = ConfigurationController.Instance.RoutesConfiguration.Guide + "#kraken",
                        WebsiteUrl = "https://www.kraken.com/sign-in"
                    },
                    new DoyenAccount()
                    {
                        AccountName = "Gemini",
                        Exchange = CEExchangeType.Gemini,
                        Enabled = true,
                        OrderBookEnabled = true,
                        TimeSalesEnabled = true,
                        ChartingEnabled = true,
                        TradingEnabled = true,

                        GetSymbols = false,

                        HelpUrl = ConfigurationController.Instance.RoutesConfiguration.Guide + "#gemini",
                        WebsiteUrl = "https://exchange.gemini.com/signin"
                    },
                    new DoyenAccount()
                    {
                        AccountName = "Coinbase",
                        Exchange = CEExchangeType.Coinbase,
                        Enabled = false,
                        GetSymbols = false,
                        HelpUrl = ConfigurationController.Instance.RoutesConfiguration.Guide + "#coinbase",
                        WebsiteUrl = "https://login.coinbase.com/signin"
                    },
                    new DoyenAccount()
                    {
                        AccountName = "Crypto.com",
                        Exchange = CEExchangeType.CryptoCom,
                        Enabled = true,
                        OrderBookEnabled = true,
                        TimeSalesEnabled = true,
                        ChartingEnabled = true,
                        TradingEnabled = true,

                        GetSymbols = false,

                        HelpUrl = ConfigurationController.Instance.RoutesConfiguration.Guide + "#crypto-com",
                        WebsiteUrl = "https://web.crypto.com/login"
                    }
                };

            foreach (var file in files)
            {
                DoyenAccount? account = ConfigurationController.Instance.LoadFileWithOptionalEncryption<DoyenAccount>(
                    Path.Combine(Paths.Exchanges, Path.GetFileNameWithoutExtension(file)), 
                    true);
                if (account == null || account.AccountName == null)
                {
                    File.Delete(file);
                }
                else if (!Accounts.TryGetValue(account.AccountName, out DoyenAccount? existingAccount))
                {
                    Accounts.Add(account.AccountName, account);
                }
            }

            foreach (DoyenAccount defaultConfig in defaultExchangeConfigurations)
            {
                if (!Accounts.ContainsKey(defaultConfig.AccountName!))
                {
                    files.Add(SaveAccount(defaultConfig));
                    Accounts.Add(defaultConfig.AccountName!, defaultConfig);
                }
            }

            foreach (var config in Accounts.Values.ToList())
            {
                if(await CreateOrUpdateAccount(config) == false)
                {
                    NotificationController.Instance.Show("Account Error", $"Failed to initialize: {config.AccountName}. We will try to reconnect you automatically.", Avalonia.Controls.Notifications.NotificationType.Error);
                    _ = Task.Run(() => TryReconnectAccount(config));
                }
            }
            
            NotifyExchangeUpdates();
        }

        internal void ClearAccounts()
        {
            Accounts.Clear();
            DoyenExchangesByType.Clear();
            DoyenExchangesByName.Clear();
            MasterDepthOfBooks.Clear();
            MasterCandlesticks.Clear();
            GlobalAssets.Clear();
            GlobalSymbols.Clear();
        }

        private async Task TryReconnectAccount(DoyenAccount account)
        {
            while(true)
            {
                await Task.Delay(5000);
                if(account.PublicAPIKey == null || account.PrivateAPIKey == null)
                {
                    NotificationController.Instance.Show("Account Error", $"{account.AccountName} no longer has credentials. Reinitialization attempts will be stopped.", Avalonia.Controls.Notifications.NotificationType.Warning);
                }
                if (await CreateOrUpdateAccount(account) == false)
                {
                    NotificationController.Instance.Show("Account Error", $"Reinitialization failed for: {account.AccountName}.", Avalonia.Controls.Notifications.NotificationType.Error);
                }
                else break;
            }
        }

        private async void Exchange_CandlestickUpdateEvent(CECandlestick candle)
        {
            if(candle.Symbol == null) return;
            await _masterCandlestickLock.WaitAsync();
            try
            {
                if (DoyenExchangesByName.TryGetValue(candle.Exchange.ToString(), out DoyenExchange? exchange) && exchange != null)
                {
                    candle.Symbol = await exchange.GetGlobalSymbol(candle.Symbol);
                    if (candle.Symbol == null) throw new ArgumentNullException(nameof(candle.Symbol));
                    if (MasterCandlesticks.TryGetValue(DoyenMasterCandlesticks.GetHashKey(candle.Symbol, candle.Timeframe), out DoyenMasterCandlesticks? candles) && candles != null)
                    {
                        candles.Update(candle);
                    }
                    else
                    {
                        var newMasterCandlestick = new DoyenMasterCandlesticks(candle.Symbol, candle.Timeframe);
                        MasterCandlesticks.Add(newMasterCandlestick.HashKey, newMasterCandlestick);
                    }
                }
                else
                {

                    throw new InvalidOperationException($"Candlestick from unknown exchange.");
                }
            }
            finally
            {
                _masterCandlestickLock.Release();
            }
        }

        private async void Exchange_OrderBookUpdateEvent(CEBook book)
        {
            await _masterOrderBooksLock.WaitAsync();
            try
            {
                if (DoyenExchangesByName.TryGetValue(book.Exchange.ToString(), out DoyenExchange? exchange) && exchange != null)
                {
                    if (book.Symbol == null) throw new ArgumentNullException(nameof(book.Symbol));
                    if (MasterDepthOfBooks.TryGetValue(book.Symbol, out DoyenMasterDepthOfBook? dob) && dob != null)
                    {
                        dob.Update(book);
                    }
                    else
                    {
                        dob = new DoyenMasterDepthOfBook();
                        MasterDepthOfBooks.Add(book.Symbol, dob);
                        MasterDepthOfBooksUpdatedEvent?.Invoke(MasterDepthOfBooks);
                    }
                }
                else
                {

                    throw new InvalidOperationException($"Book Data from unknown exchange.");
                }
            }
            finally
            {
                _masterOrderBooksLock.Release();
            }
        }

        internal async Task<bool> ValidExchange(ICrossExchangeClient client)
        {
            try
            {
                decimal balance = await client.GetAvailableBalance("USDT");
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal void NotifyExchangeUpdates()
        {
            AccountUpdatedEvent?.Invoke();
        }

        internal List<string> LoadedAccounts()
        {
            return Accounts.Keys.ToList();
        }

        internal DoyenAccount? GetAccount(string accountName)
        {
            if (Accounts.TryGetValue(accountName, out DoyenAccount? account))
            {
                return account;
            }
            return null;
        }

        internal DoyenExchange? GetExchange(CEExchangeType exchangeType)
        {
            if (DoyenExchangesByType.TryGetValue(exchangeType, out DoyenExchange? client))
            {
                return client;
            }
            return null;
        }

        internal DoyenExchange? GetExchange(string exchangeName)
        {
            if (DoyenExchangesByName.TryGetValue(exchangeName, out DoyenExchange? client))
            {
                return client;
            }
            return null;
        }

        internal string SaveAccount(DoyenAccount configuration)
        {
            if (configuration.AccountName == null) throw new ArgumentException("AccountName cannot be null.");
            string path = Paths.Exchanges;
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            return ConfigurationController.Instance.SaveFileWithOptionalEncryption(
                Path.Combine(path, configuration.Exchange.ToString()),
                JsonSerializer.Serialize(configuration),
                true);
        }

        internal async Task<bool> CreateOrUpdateAccount(DoyenAccount config, bool notify = false)
        {
            AccountLoadingEvent?.Invoke(config.AccountName ?? "Unknown");
            DoyenExchange exchange = DoyenExchangesByType.FirstOrDefault(t => t.Key == config.Exchange).Value;
            if (exchange == null)
            {
                exchange = new DoyenExchange(config);
                config.ExchangeClient = exchange;
            }
            else
            {
                exchange.OrderBookUpdateEvent -= Exchange_OrderBookUpdateEvent;
                exchange.CandlestickUpdateEvent -= Exchange_CandlestickUpdateEvent;
            }
            if (!Accounts.TryGetValue(config.AccountName ?? "Unknown", out DoyenAccount? existingAccount))
            {
                Accounts.Add(config.AccountName ?? "Unknown", config);
            }
            else
            {
                existingAccount.Copy(config);
            }
            if (!DoyenExchangesByType.TryGetValue(config.Exchange, out var existingExchange))
            {
                DoyenExchangesByType.Add(config.Exchange, exchange);
                DoyenExchangesByName.Add(config.Exchange.ToString(), exchange);
            }
            else
            {
                existingExchange.Configuration.Copy(config);
            }
            if (config.Enabled)
            {
                if(await exchange.InitializeNew(config) == false)
                {
                    return false;
                }

                SaveAccount(config);

                if (config.OrderBookEnabled)
                {
                    exchange.OrderBookUpdateEvent += Exchange_OrderBookUpdateEvent;
                }
                if (config.ChartingEnabled)
                {
                    exchange.CandlestickUpdateEvent += Exchange_CandlestickUpdateEvent;
                }
                if (config.GetSymbols)
                {
                    foreach (var symbol in exchange.SymbolQuotesTable)
                    {
                        string[] assets = symbol.Key.Split('-');
                        foreach (var asset in assets)
                        {
                            if (!GlobalAssets.Contains(asset))
                            {
                                GlobalAssets.Add(asset);
                            }
                        }
                        if (!GlobalSymbols.Contains(symbol.Key))
                        {
                            GlobalSymbols.Add(symbol.Key);
                        }
                    }
                }
            }
            else
            {
                await exchange.Stop();
            }
            if (notify)
            {
                AccountUpdatedEvent?.Invoke();
            }
            return true;
        }

        public void Dispose()
        {
            foreach(var exchange in DoyenExchangesByType.Values)
            {
                exchange.OrderBookUpdateEvent -= Exchange_OrderBookUpdateEvent;
                exchange.CandlestickUpdateEvent -= Exchange_CandlestickUpdateEvent;
            }
        }
    }
}
