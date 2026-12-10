/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Scripting.Indicators.Services;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Doyen.gRPC.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;

namespace CrossExchange.Doyen.Scripting.Indicators
{
    internal partial class DoyenIndicatorManager : ObservableValidator, IDisposable
    {
        private Dictionary<string, string> _indicatorPathToFileTable = new Dictionary<string, string>();
        private FileSystemWatcher? _indicatorDirectoryWatcher;
        private SemaphoreSlim _indicatorLock = new SemaphoreSlim(1, 1);
        private List<string> _ignoreList = new List<string>();
        private readonly Dictionary<CEExchangeType, DoyenExchange> _exchangeTableCexToIndicator = new Dictionary<CEExchangeType, DoyenExchange>()
        {
            { CEExchangeType.Unknown, DoyenExchange.ExchangeUnknown },
            { CEExchangeType.BinanceUS, DoyenExchange.ExchangeBinanceus },
            { CEExchangeType.Kraken, DoyenExchange.ExchangeKraken },
            { CEExchangeType.Coinbase, DoyenExchange.ExchangeCoinbase },
            { CEExchangeType.Gemini, DoyenExchange.ExchangeGemini },
            { CEExchangeType.CryptoCom, DoyenExchange.ExchangeCryptocom },
            {CEExchangeType.All, DoyenExchange.ExchangeUnknown }
        };

        internal ChartsClientService? IndicatorClient;

        [ObservableProperty]
        private ObservableCollection<string> _indicators = new ObservableCollection<string>();

        public void Initialize(string address, List<string> ignoreList)
        {
            _ignoreList = ignoreList;
            _indicatorDirectoryWatcher = new FileSystemWatcher(Paths.Indicators);
            _indicatorDirectoryWatcher.EnableRaisingEvents = true;
            _indicatorDirectoryWatcher.IncludeSubdirectories = true;
            _indicatorDirectoryWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
            _indicatorDirectoryWatcher.Changed += _indicatorDirectoryWatcher_Changed;
            _indicatorDirectoryWatcher.Created += _indicatorDirectoryWatcher_Created;
            _indicatorDirectoryWatcher.Deleted += _indicatorDirectoryWatcher_Deleted;
            _indicatorDirectoryWatcher.Renamed += _indicatorDirectoryWatcher_Renamed;
            IndicatorClient = new ChartsClientService(address);
            GetAllIndicators();
        }

        public DoyenExchange GetExchangeFromCex(CEExchangeType exchangeType)
        {
            if (_exchangeTableCexToIndicator.TryGetValue(exchangeType, out DoyenExchange exchange))
            {
                return exchange;
            }
            return DoyenExchange.ExchangeUnknown;
        }

        public Timeframe GetTimeframeFromCex(CECandlestickTimeFrame timeframe)
        {
            return timeframe switch
            {
                CECandlestickTimeFrame.OneMinute => Timeframe.OneMinute,
                CECandlestickTimeFrame.FiveMinutes => Timeframe.FiveMinutes,
                CECandlestickTimeFrame.FifteenMinutes => Timeframe.FifteenMinutes,
                CECandlestickTimeFrame.OneHour => Timeframe.OneHour,
                CECandlestickTimeFrame.FourHours => Timeframe.FourHour,
                CECandlestickTimeFrame.OneDay => Timeframe.OneDay,
                _ => Timeframe.Unknown
            };
        }

        private void GetAllIndicators()
        {
            _indicatorLock.Wait();
            string[] files = Directory.GetFiles(Paths.Indicators);
            foreach(var file in files)
            {
                FileInfo fileInfo = new FileInfo(file);
                if (_ignoreList.Contains(fileInfo.Name))
                {
                    continue;
                }
                string name = fileInfo.Name.Replace(fileInfo.Extension, "");
                _indicatorPathToFileTable.Add(file, name);
                Indicators.Add(name);
            }
            _indicatorLock.Release();
        }

        private void _indicatorDirectoryWatcher_Renamed(object sender, RenamedEventArgs e)
        {
            _indicatorLock.Wait();
            try
            {
                if(e.Name == null || e.OldName == null || e.FullPath == null || e.OldFullPath == null)
                {
                    return; // Ignore invalid events
                }
                if (_indicatorPathToFileTable.ContainsKey(e.OldFullPath))
                {
                    _indicatorPathToFileTable.Remove(e.OldFullPath);
                    Indicators.Remove(e.OldName);
                    Indicators.Add(e.Name);
                }
                _indicatorPathToFileTable[e.FullPath] = e.Name;
                NotificationController.Instance.Show("Indicator Renamed", $"Indicator '{e.OldName}' has been renamed to '{e.Name}'.", Avalonia.Controls.Notifications.NotificationType.Information);
            }
            finally
            {
                _indicatorLock.Release();
            }
        }

        private void _indicatorDirectoryWatcher_Deleted(object sender, FileSystemEventArgs e)
        {
            _indicatorLock.Wait();
            try
            {
                if (e.Name == null || e.FullPath == null)
                {
                    return; // Ignore invalid events
                }
                if (_indicatorPathToFileTable.ContainsKey(e.FullPath))
                {
                    _indicatorPathToFileTable.Remove(e.FullPath);
                    Indicators.Remove(e.Name);
                }
                NotificationController.Instance.Show("Indicator Deleted", $"Indicator '{e.Name}' has been deleted.", Avalonia.Controls.Notifications.NotificationType.Warning);
            }
            finally
            {
                _indicatorLock.Release();
            }
        }

        private void _indicatorDirectoryWatcher_Created(object sender, FileSystemEventArgs e)
        {
            _indicatorLock.Wait();
            try
            {
                if (e.Name == null || e.FullPath == null)
                {
                    return; // Ignore invalid events
                }
                if (!_indicatorPathToFileTable.ContainsKey(e.FullPath))
                {
                    _indicatorPathToFileTable.Add(e.FullPath, e.Name);
                    Indicators.Add(e.Name);
                }
                NotificationController.Instance.Show("Indicator Added", $"Indicator '{e.Name}' has been added.", Avalonia.Controls.Notifications.NotificationType.Success);
            }
            finally
            {
                _indicatorLock.Release();
            }
        }

        private void _indicatorDirectoryWatcher_Changed(object sender, FileSystemEventArgs e)
        {
            _indicatorLock.Wait();
            try
            {
                if(e.Name == null || e.FullPath == null)
                {
                    return; // Ignore invalid events
                }
                if (_indicatorPathToFileTable.ContainsKey(e.FullPath))
                {
                    _indicatorPathToFileTable[e.FullPath] = e.Name;
                }
                NotificationController.Instance.Show("Indicator Changed", $"Indicator '{e.Name}' has been modified.", Avalonia.Controls.Notifications.NotificationType.Information);
            }
            finally
            {
                _indicatorLock.Release();
            }
        }

        public void Dispose()
        {
            if (_indicatorDirectoryWatcher != null)
            {
                _indicatorDirectoryWatcher.Changed -= _indicatorDirectoryWatcher_Changed;
                _indicatorDirectoryWatcher.Created -= _indicatorDirectoryWatcher_Created;
                _indicatorDirectoryWatcher.Deleted -= _indicatorDirectoryWatcher_Deleted;
                _indicatorDirectoryWatcher.Renamed -= _indicatorDirectoryWatcher_Renamed;
                _indicatorDirectoryWatcher.Dispose();
            }
            _indicatorPathToFileTable.Clear();
            _indicatorLock.Dispose();
        }
    }
}
