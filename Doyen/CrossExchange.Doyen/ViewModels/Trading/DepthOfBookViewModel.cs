/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Input;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Models.Utility;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using SequelFilter;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class DepthOfBookViewModel : GridFilterEnabledViewModel, ISerializedLayout, IHighFrequencyRenderable<CEExchangeType, CEBook>, IDisposableViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<DepthOfBookViewModel>();
        
        internal const int USER_INDEX_LEVEL = 500;

        internal event OnBookLevelClicked? BookLevelClickedEvent;
        internal delegate void OnBookLevelClicked(DoyenBookLevel level);

        internal event OnKeyBindingAdded? KeyBindingAddedEvent;
        internal delegate void OnKeyBindingAdded(KeyBinding keybinding);

        public DoyenLayout? CurrentLayout { get; set; }

        internal DoyenMasterDepthOfBook? _masterDepthOfBook;

        internal string? Symbol => _symbol;
        private string? _symbol;
        private bool _isInitialized = false;

        [ObservableProperty]
        private ObservableCollection<string> _condenseOptions = new ObservableCollection<string>()
        {
            "None",
            "Price Increment",
            "Asset Size",
            "Notional Amount"
        };

        [ObservableProperty]
        private string _editBookSettingsIconKind = "Lock";

        [ObservableProperty]
        private string _condenseBookStatusIconKind = "CheckboxBlankCircleOutline";
        
        [ObservableProperty]
        private bool _editModeEnabled = false;

        [ObservableProperty]
        private string _depth = "1";
        private int DepthValue => int.TryParse(Depth, out int depth) ? depth : 1;

        [ObservableProperty]
        private Color _condenseEntryColor = Color.FromArgb(128, 128, 0, 0);
        [ObservableProperty]
        private string? _condenseOptionSelected = "None";

        [ObservableProperty]
        private string? _condenseSize = "0.00";
        private decimal CondenseSizeValue => decimal.TryParse(CondenseSize, out decimal size) ? size : 1;

        [ObservableProperty]
        private bool _condenseToggle = false;

        private Dictionary<CEExchangeType, List<DoyenBookLevel>> _bidBookLevels = new Dictionary<CEExchangeType, List<DoyenBookLevel>>();
        private Dictionary<CEExchangeType, List<DoyenBookLevel>> _askBookLevels = new Dictionary<CEExchangeType, List<DoyenBookLevel>>();
        [ObservableProperty]
        private BatchObservableCollection<DoyenBookLevel> _bidBookGridData = new BatchObservableCollection<DoyenBookLevel>();
        [ObservableProperty]
        private BatchObservableCollection<DoyenBookLevel> _askBookGridData = new BatchObservableCollection<DoyenBookLevel>();

        private CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

        public ConcurrentDictionary<CEExchangeType, CEBook> DataTable { get; } = new ConcurrentDictionary<CEExchangeType, CEBook>();
        public ConcurrentDictionary<CEBook, bool> DataTableHasUpdatesTable { get; } = new ConcurrentDictionary<CEBook, bool>();

        public bool IsRealtime { get; private set; } = false;
        public int RenderFrequency { get; private set; } = 100;
        public Action? OnDisposedEvent { get; set; }

        private SymbolSettings? _symbolSettings;

        public DepthOfBookViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            _logger.Debug("DepthOfBookViewModel created");
        }

        internal void AddKeyBinding(KeyBinding keybinding)
        {
            KeyBindingAddedEvent?.Invoke(keybinding);
        }

        internal async Task SubscribeSymbolAsync(string symbol, int renderFrequency = 100)
        {
            _logger.Information("Subscribing to depth of book for symbol: {Symbol} with render frequency {RenderFrequency}ms", symbol, renderFrequency);
            
            RenderFrequency = renderFrequency;
            if (_cancellationTokenSource != null && !_cancellationTokenSource.IsCancellationRequested)
            {
                _cancellationTokenSource.Cancel();
                _cancellationTokenSource.Dispose();
            }
            _cancellationTokenSource = new CancellationTokenSource();
            
            if (!symbol.Contains('-'))
            {
                _logger.Error("Invalid symbol format: {Symbol}", symbol);
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} Symbol is not valid.");
            }
            
            _symbol = symbol;
            if (ConfigurationController.Instance.SymbolConfiguration == null)
            {
                _logger.Error("Cannot subscribe to depth of book: SymbolConfiguration is null");
                throw new InvalidOperationException("SymbolConfiguration is null.");
            }
            
            _symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(_symbol);
            if (_symbolSettings == null)
            {
                _logger.Error("Cannot find symbol settings for {Symbol}", _symbol);
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} SymbolSettings is null for symbol: {_symbol}.");
            }

            if (AccountsController.Instance.MasterDepthOfBooks.TryGetValue(_symbol, out DoyenMasterDepthOfBook? dob) && dob != null)
            {
                _masterDepthOfBook = dob;
                _logger.Debug("Found existing master depth of book for {Symbol}", _symbol);
            }
            else
            {
                AccountsController.Instance.MasterDepthOfBooksUpdatedEvent += AccountsController_MasterDepthOfBooksUpdatedEvent;
                _logger.Debug("Waiting for master depth of book to be available for {Symbol}", _symbol);
            }

            var validExchanges = AccountsController.Instance.DoyenExchangesByType
                .Where(t => t.Value.Configuration.OrderBookEnabled && (_symbolSettings.IncludedExchanges.Contains(CEExchangeType.All) || _symbolSettings.IncludedExchanges.Contains(t.Key)));

            _logger.Information("Found {ExchangeCount} valid exchanges for depth of book subscription", validExchanges.Count());

            foreach (var exchange in validExchanges)
            {
                exchange.Value.OrderBookUpdateEvent += ExchangeClient_OrderBookUpdateEvent;
                exchange.Value.UserOrderUpdatedEvent += ExchangeClient_UserOrderUpdatedEvent;
                if (exchange.Value.Orders != null)
                {
                    foreach (var order in exchange.Value.Orders.Where(o => o.Value.Symbol == _symbol))
                    {
                        ExchangeClient_UserOrderUpdatedEvent(order.Value);
                    }
                }
            }

            GridFilterUpdated += DepthOfBookViewModel_GridFilterUpdated;

            await Parallel.ForEachAsync(validExchanges, async (validExchange, cancellationToken) =>
            {
                _logger.Debug("Subscribing to order book for {Symbol} on {Exchange}", _symbol, validExchange.Value.Configuration.Exchange);
                await validExchange.Value.SubscribeOrderBookAsync(_symbol);
            });

            _ = Task.Run(async () =>
            {
                try
                {
                    await RenderOnIntervalTask(_cancellationTokenSource.Token);
                }
                catch (OperationCanceledException)
                {
                    _logger.Debug("Render task cancelled for symbol {Symbol}", _symbol);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Error in RenderOnIntervalTask for {Symbol}", _symbol);
                }
            }, _cancellationTokenSource.Token);

            _isInitialized = true;
            _logger.Information("Successfully subscribed to depth of book for symbol: {Symbol}", symbol);
        }

        private void DepthOfBookViewModel_GridFilterUpdated(GridFilterEnabledViewModel sender, Models.GridFilter newFilter)
        {
            if(newFilter == null && GridFilterExpression != null)
            {
                    Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
                    {
                        BidBookGridData.SuspendNotifications();
                        AskBookGridData.SuspendNotifications();
                        try
                        {
                            foreach (var exchange in _bidBookLevels)
                            {
                                foreach (var level in exchange.Value)
                                {
                                    AddOrUpdateGridDataLevel(CEBookLevelSide.Bid, level);
                                }
                            }
                            foreach (var exchange in _askBookLevels)
                            {
                                foreach (var level in exchange.Value)
                                {
                                    AddOrUpdateGridDataLevel(CEBookLevelSide.Ask, level);
                                }
                            }
                        }
                        finally
                        {
                            BidBookGridData.ResumeNotifications();
                            AskBookGridData.ResumeNotifications();
                        }
                    });
            }
        }

        private void SortGridData(CEBookLevelSide side)
        {
            switch (side)
            {
                case CEBookLevelSide.Bid:
                    CocktailSort(BidBookGridData, false);
                    break;
                case CEBookLevelSide.Ask:
                    CocktailSort(AskBookGridData, true);
                    break;
            }
        }

        private void AddOrUpdateGridDataLevel(CEBookLevelSide side, DoyenBookLevel level)
        {
            switch (side)
            {
                case CEBookLevelSide.Bid:
                    if (!BidBookGridData.Contains(level) && level.Notional > 0)
                    {
                        BidBookGridData.Add(level);
                    }
                    else if (level.Notional == 0)
                    {
                        BidBookGridData.Remove(level);
                    }
                    break;
                case CEBookLevelSide.Ask:
                    if (!AskBookGridData.Contains(level) && level.Notional > 0)
                    {
                        AskBookGridData.Add(level);
                    }
                    else if (level.Notional == 0)
                    {
                        AskBookGridData.Remove(level);
                    }
                    break;
            }
            SortGridData(side);
        }

        private void AccountsController_MasterDepthOfBooksUpdatedEvent(Dictionary<string, DoyenMasterDepthOfBook?> masterDepthOfBooks)
        {
            if(masterDepthOfBooks == null)
            {
                _logger.Error("Master depth of books updated event received with null data");
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} masterDepthOfBooks is null.");
            }
            if(_symbol == null)
            {
                _logger.Error("Cannot update master depth of books: Symbol is null");
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} Symbol is null.");
            }
            
            if (masterDepthOfBooks.TryGetValue(_symbol, out DoyenMasterDepthOfBook? dob) && dob != null)
            {
                _masterDepthOfBook = dob;
                AccountsController.Instance.MasterDepthOfBooksUpdatedEvent -= AccountsController_MasterDepthOfBooksUpdatedEvent;
                _logger.Debug("Master depth of book updated for symbol {Symbol}", _symbol);
            }
        }

        private void ExchangeClient_UserOrderUpdatedEvent(DoyenOrder order)
        {
            if(order.Symbol == _symbol)
            {
                if (order.Status == CEOrderStatus.Open || order.Status == CEOrderStatus.Opening || order.Status == CEOrderStatus.PartiallyFilled || 
                    order.Status == CEOrderStatus.Amended || order.Status == CEOrderStatus.Amended)
                {
                    Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
                    {
                        string detailsKey = DoyenBookLevel.GetDetailsKey(_symbol!, order.ExchangeType, order.Price, order.Size);
                        switch(order.Side)
                        {
                            case "Buy":
                                DoyenBookLevel? existingBidLevel = BidBookGridData.FirstOrDefault(t => t.DetailsKey == detailsKey);
                                if (existingBidLevel == null)
                                {
                                    BidBookGridData.Add(new DoyenBookLevel()
                                    {
                                        Symbol = _symbol,
                                        Exchange = order.ExchangeType,
                                        Index = USER_INDEX_LEVEL,
                                        UserLevel = true,
                                        Price = Math.Round(order.Price, _symbolSettings!.BasePrecision),
                                        Size = Math.Round(order.Size, _symbolSettings.QuotePrecision)
                                    });
                                }
                                else
                                {
                                    existingBidLevel.Price = order.Price;
                                    existingBidLevel.Size = order.Size;
                                }
                                break;
                            case "Sell":
                                DoyenBookLevel? existingAskLevel = AskBookGridData.FirstOrDefault(t => t.DetailsKey == detailsKey);
                                if (existingAskLevel == null)
                                {
                                    AskBookGridData.Add(new DoyenBookLevel()
                                    {
                                        Symbol = _symbol,
                                        Exchange = order.ExchangeType,
                                        Index = USER_INDEX_LEVEL,
                                        UserLevel = true,
                                        Price = Math.Round(order.Price, _symbolSettings!.BasePrecision),
                                        Size = Math.Round(order.Size, _symbolSettings.QuotePrecision)
                                    });
                                }
                                else
                                {
                                    existingAskLevel.Price = order.Price;
                                    existingAskLevel.Size = order.Size;
                                }
                                break;
                        }
                    });
                }
                else
                {
                    Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
                    {
                        switch (order.Side)
                        {
                            case "Buy":
                                foreach (var level in BidBookGridData)
                                {
                                    if (level.Index == USER_INDEX_LEVEL && level.Exchange == order.ExchangeType && level.Price == order.Price)
                                    {
                                        BidBookGridData.Remove(level);
                                        break;
                                    }
                                }
                                break;
                            case "Sell":
                                foreach (var level in AskBookGridData)
                                {
                                    if (level.Index == USER_INDEX_LEVEL && level.Exchange == order.ExchangeType && level.Price == order.Price)
                                    {
                                        AskBookGridData.Remove(level);
                                        break;
                                    }
                                }
                                break;
                        }
                    });
                }
            }
        }

        private void ExchangeClient_OrderBookUpdateEvent(CEBook book)
        {
            try
            {
                if (book.Symbol != _symbol || EditModeEnabled) return;
                if(DataTable.TryGetValue(book.Exchange, out CEBook? existingBook) && existingBook != null)
                {
                    DataTableHasUpdatesTable[book] = true;
                }
                else
                {
                    if(DataTable.TryAdd(book.Exchange, book))
                    {
                        DataTableHasUpdatesTable.TryAdd(book, true);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                _logger.Debug("Task was cancelled while processing order book update for symbol: {Symbol}", _symbol);
            }
        }

        public void Render(CEBook update)
        {
            if (!_bidBookLevels.ContainsKey(update.Exchange))
            {
                List<DoyenBookLevel> bidLevels = new List<DoyenBookLevel>();
                for (int i = 0; i < DepthValue; i++)
                {
                    DoyenBookLevel newBid = new DoyenBookLevel(i, _symbol!, update.Exchange);
                    bidLevels.Add(newBid);
                }
                _bidBookLevels.Add(update.Exchange, bidLevels);
            }
            if (!_askBookLevels.ContainsKey(update.Exchange))
            {
                List<DoyenBookLevel> askLevels = new List<DoyenBookLevel>();
                for (int i = 0; i < DepthValue; i++)
                {
                    DoyenBookLevel newAsk = new DoyenBookLevel(i, _symbol!, update.Exchange);
                    askLevels.Add(newAsk);
                }
                _askBookLevels.Add(update.Exchange, askLevels);
            }
            if (CondenseToggle && _masterDepthOfBook != null)
            {
                if (_masterDepthOfBook.BooksCondensedByExchangeTable.TryGetValue(update.Exchange, out CECondensedBook? condensed) && condensed != null)
                {
                    for (int i = 0; i < condensed.BidLevels.Count && i < DepthValue; i++)
                    {
                        if (_bidBookLevels.TryGetValue(update.Exchange, out List<DoyenBookLevel>? bidLevel) && bidLevel != null && bidLevel.Count > i && update.Bids.Count > i)
                        {
                            var level = bidLevel[i];
                            level.Copy(condensed.BidLevels[i]);
                            AddOrUpdateGridDataLevel(CEBookLevelSide.Bid, level);
                        }
                    }
                    for (int i = 0; i < condensed.AskLevels.Count && i < DepthValue; i++)
                    {
                        if (_askBookLevels.TryGetValue(update.Exchange, out List<DoyenBookLevel>? askLevel) && askLevel != null && askLevel.Count > i && update.Asks.Count > i)
                        {
                            var level = askLevel[i];
                            level.Copy(condensed.AskLevels[i]);
                            AddOrUpdateGridDataLevel(CEBookLevelSide.Ask, level);
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < DepthValue; i++)
                {
                    if (update.Bids.Count <= i || update.Asks.Count <= i) break;
                    else
                    {
                        if (_bidBookLevels.TryGetValue(update.Exchange, out List<DoyenBookLevel>? bidLevel) && bidLevel != null && bidLevel.Count > i && update.Bids.Count > i)
                        {
                            var level = bidLevel[i];
                            level.Copy(update.Bids[i]);
                            AddOrUpdateGridDataLevel(CEBookLevelSide.Bid, level);
                        }
                        if (_askBookLevels.TryGetValue(update.Exchange, out List<DoyenBookLevel>? askLevel) && askLevel != null && askLevel.Count > i && update.Asks.Count > i)
                        {
                            var level = askLevel[i];
                            level.Copy(update.Asks[i]);
                            AddOrUpdateGridDataLevel(CEBookLevelSide.Ask, level);
                        }
                    }
                }
            }
        }

        [RelayCommand]
        internal void EditBookSettings()
        {
            EditModeEnabled = !EditModeEnabled;
            if(!EditModeEnabled)
            {
                EditBookSettingsIconKind = "Lock";
                Clean();
                ApplyCondensedBookSettings();
                _logger.Debug("Book settings edit mode disabled and condensed settings applied for {Symbol}", _symbol);
            }
            else
            {
                EditBookSettingsIconKind = "LockOpenOutline";
                _logger.Debug("Book settings edit mode enabled for {Symbol}", _symbol);
            }
        }

        private void ApplyCondensedBookSettings()
        {
            if (_masterDepthOfBook == null)
            {
                _logger.Error("Cannot apply condensed book settings: MasterDepthOfBook is not initialized");
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} MasterDepthOfBook is not initialized.");
            }

            if(_symbol == null)
            {
                _logger.Error("Cannot apply condensed book settings: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} Symbol is not initialized.");
            }

            CondensedBookType condenseType = CondensedBookType.None;
            if (CondenseToggle)
            {
                switch (CondenseOptionSelected)
                {
                    case "Price Increment":
                        condenseType = CondensedBookType.PriceIncrement;
                        break;
                    case "Asset Size":
                        condenseType = CondensedBookType.Asset;
                        break;
                    case "Notional Amount":
                        condenseType = CondensedBookType.Notional;
                        break;
                }
                _masterDepthOfBook.SetCondenseParameters(condenseType, CondenseSizeValue, DepthValue);
                _logger.Information("Applied condensed book settings for {Symbol}: Type={CondenseType}, Size={CondenseSize}, Depth={Depth}", 
                    _symbol, condenseType, CondenseSizeValue, DepthValue);
            }
            else
            {
                _masterDepthOfBook.SetCondenseParameters(condenseType, 0, DepthValue);
                _logger.Debug("Disabled book condensing for {Symbol}", _symbol);
            }
            
            if (ConfigurationController.Instance.AppConfiguration.UsageDataCollection)
            {
                AppController.Instance.CommunityApi.AddOrderBookActionAsync(
                    new WebAPI.Shared.Models.Public.OrderBookActionRequest()
                    {
                        CondenseAmount = CondenseSizeValue,
                        Depth = DepthValue,
                        Condensed = CondenseToggle,
                        CondenseType = (int)condenseType,
                        Exchange = "All",
                        Symbol = _symbol
                    }
                );
            }
        }

        [RelayCommand]
        internal void CondenseEnabled()
        {
            CondenseOptionSelected = "None";
            CondenseSize = "0.00";
            CondenseToggle = false;
        }

        internal void CondenseOptionChanged()
        {
            CondenseToggle = CondenseSizeValue > 0m;
            UpdateCondenseStatus();
        }

        internal void CondenseSizeChanged()
        {
            CondenseToggle = CondenseOptionSelected != "None" && CondenseSizeValue > 0m;
            UpdateCondenseStatus();
        }

        private void UpdateCondenseStatus()
        {
            if (CondenseToggle)
            {
                CondenseEntryColor = Color.FromArgb(128, 0, 128, 0);
                CondenseBookStatusIconKind = "CheckCircleOutline";
            }
            else
            {
                CondenseEntryColor = Color.FromArgb(128, 128, 0, 0);
                CondenseBookStatusIconKind = "CheckboxBlankCircleOutline";
            }
        }

        internal void DepthSpin(object sender, SpinEventArgs args)
        {
            if (sender is NumericUpDown spinner)
            {
                if(args.Direction == SpinDirection.Increase)
                {
                    if(int.TryParse(Depth, out int depth))
                    {
                        if (depth + 1 <= 10)
                        {
                            Depth = (depth + 1).ToString();
                        }
                        else
                        {
                            NotificationController.Instance.Show("Depth Of Book", $"{depth + 1} exceeds maximum depth value of 10.", NotificationType.Warning);
                            spinner.Value = 10;
                        }
                    }
                    else
                    {
                        NotificationController.Instance.Show("Depth Of Book", "Invalid depth value. Please enter a valid number.", NotificationType.Error);
                    }
                }
                else
                {
                    if (int.TryParse(Depth, out int depth) && depth > 1)
                    {
                        Depth = (depth - 1).ToString();
                    }
                }
            }
        }

        internal void BookLevelClicked(DoyenBookLevel level)
        {
            _logger.Debug("Book level clicked: {Exchange} {Price} {Size} for symbol {Symbol}", 
                level.Exchange, level.Price, level.Size, level.Symbol);
            BookLevelClickedEvent?.Invoke(level);
        }

        internal async Task UnsubscribeSymbolAsync()
        {
            if (_symbol == null)
            {
                _logger.Error("Cannot unsubscribe: Symbol is not initialized");
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} Symbol is not initialized.");
            }
            if (!_isInitialized) return;
            
            _logger.Information("Unsubscribing from depth of book for symbol: {Symbol}", _symbol);
            
            if (_masterDepthOfBook != null)
            {
                foreach (var accountName in AccountsController.Instance.LoadedAccounts())
                {
                    var account = AccountsController.Instance.GetAccount(accountName);
                    if (account != null && account.ExchangeClient != null)
                    {
                        account.ExchangeClient.OrderBookUpdateEvent -= ExchangeClient_OrderBookUpdateEvent;
                        account.ExchangeClient.UserOrderUpdatedEvent -= ExchangeClient_UserOrderUpdatedEvent;
                        if (account.ExchangeClient.PublicWebSocket != null && account.ExchangeClient.PublicWebSocket.State == Websockets.CEWebSocketState.Connected)
                        {
                            await account.ExchangeClient.UnsubscribeOrderBookAsync(_symbol);
                            _logger.Debug("Unsubscribed from order book on {Exchange} for symbol {Symbol}", account.Exchange, _symbol);
                        }
                    }
                }
            }
            _masterDepthOfBook?.Clear();
        }

        private void Clean()
        {
            _bidBookLevels.Clear();
            _askBookLevels.Clear();
            BidBookGridData.Clear();
            AskBookGridData.Clear();
        }


        public override void ApplyGridFilter()
        {
            ApplyAskBookFilter();
            ApplyBidBookFilter();
        }

        private void ApplyAskBookFilter()
        {
            if (AskBookGridData == null)
            {
                _logger.Error("Cannot apply ask book filter: AskBookGridData is not initialized");
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} AskBookGridData is not initialized.");
            }
            if (GridFilterExpression != null)
            {
                foreach (var exchange in _askBookLevels)
                {
                    foreach (var level in exchange.Value)
                    {
                        if (GridFilterExpression.Matches(level))
                        {
                            if (!AskBookGridData.Contains(level) && level.Notional > 0)
                            {
                                AskBookGridData.Add(level);
                            }
                        }
                        else if (AskBookGridData.Contains(level))
                        {
                            AskBookGridData.Remove(level);
                        }
                    }
                }
            }
        }

        private void ApplyBidBookFilter()
        {
            if (BidBookGridData == null)
            {
                _logger.Error("Cannot apply bid book filter: BidBookGridData is not initialized");
                throw new InvalidOperationException($"{nameof(DepthOfBookViewModel)} BidBookGridData is not initialized.");
            }
            if (GridFilterExpression != null)
            {
                foreach (var exchange in _bidBookLevels)
                {
                    foreach (var level in exchange.Value)
                    {
                        if (level.Index == USER_INDEX_LEVEL || GridFilterExpression.Matches(level))
                        {
                            if (!BidBookGridData.Contains(level) && level.Notional > 0)
                            {
                                BidBookGridData.Add(level);
                            }
                        }
                        else if (BidBookGridData.Contains(level))
                        {
                            BidBookGridData.Remove(level);
                        }
                    }
                }
            }
        }

        public string SaveLayout()
        {
            DepthOfBookLayout layout = new DepthOfBookLayout();
            layout.BidGridLayout = new BaseGridFilterLayout();
            layout.AskGridLayout = new BaseGridFilterLayout();
            layout.SelectedDepth = int.TryParse(Depth, out int depth) ? depth : 1;
            layout.CondenseSize = decimal.TryParse(CondenseSize, out decimal condensed) ? condensed : 0m;
            layout.CondenseType = CondenseOptionSelected;
            if (AvaloniaGridControl == null) return CurrentLayout?.Json ?? string.Empty;
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                if (grid.Name == "dg_BidBook")
                {
                    AvaloniaGridControl.ApplyFilterGridLayout(grid, GridFilter, layout.BidGridLayout);
                }
                else if (grid.Name == "dg_AskBook")
                {
                    AvaloniaGridControl.ApplyFilterGridLayout(grid, GridFilter, layout.AskGridLayout);
                }
            }
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string json)
        {
            _logger.Debug("Loading depth of book layout");
            
            DepthOfBookLayout? layout = JsonSerializer.Deserialize<DepthOfBookLayout>(json);
            if (layout == null)
            {
                _logger.Error("Failed to deserialize depth of book layout");
                throw new Exception("Layout is null. This should not happen.");
            }
            if (layout.BidGridLayout == null)
            {
                _logger.Error("BidGridLayout is null in depth of book layout");
                throw new Exception("BidGridLayout is null. This should not happen.");
            }
            if (layout.AskGridLayout == null)
            {
                _logger.Error("AskGridLayout is null in depth of book layout");
                throw new Exception("AskGridLayout is null. This should not happen.");
            }
            
            Depth = layout.SelectedDepth.ToString();
            CondenseSize = layout.CondenseSize.ToString();
            CondenseOptionSelected = layout.CondenseType;
            CurrentLayout = layout;
            
            _logger.Information("Depth of book layout loaded: Depth={Depth}, CondenseSize={CondenseSize}, CondenseType={CondenseType}", 
                layout.SelectedDepth, layout.CondenseSize, layout.CondenseType);
        }

        internal void InitializeLayout()
        {
            if (CurrentLayout == null) return;
            if (AvaloniaGridControl == null)
            {
                _logger.Error("Cannot initialize layout: AvaloniaGridControl is not initialized");
                throw new Exception($"{nameof(OpenOrdersViewModel)} AvaloniaGridControl is not initialized.");
            }
            
            DepthOfBookLayout? layout = CurrentLayout as DepthOfBookLayout;
            if (layout == null)
            {
                _logger.Error("CurrentLayout is not a DepthOfBookLayout");
                throw new InvalidOperationException($"{nameof(DepthOfBookLayout)} CurrentLayout is not a OpenOrdersLayout.");
            }
            
            foreach (DataGrid grid in AvaloniaGridControl.DataGrids)
            {
                if (grid.Name == "dg_BidBook")
                {
                    if(layout.BidGridLayout == null)
                    {
                        _logger.Error("BidGridLayout is null during layout initialization");
                        throw new InvalidOperationException($"{nameof(DepthOfBookLayout)} BidGridLayout is null.");
                    }
                    AvaloniaGridControl.LoadFilterGridLayout(grid, layout.BidGridLayout);
                }
                else if (grid.Name == "dg_AskBook")
                {
                    if(layout.AskGridLayout == null)
                    {
                        _logger.Error("AskGridLayout is null during layout initialization");
                        throw new InvalidOperationException($"{nameof(DepthOfBookLayout)} AskGridLayout is null.");
                    }
                    AvaloniaGridControl.LoadFilterGridLayout(grid, layout.AskGridLayout);
                }
            }
        }

        public async Task RenderOnIntervalTask(CancellationToken cancelToken)
        {
            try
            {
                while (!cancelToken.IsCancellationRequested)
                {
                    Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
                    {
                        BidBookGridData.SuspendNotifications();
                        try
                        {
                            bool rendered = false;
                            foreach (var book in DataTable.Values)
                            {
                                book.AcquireLock();
                                try
                                {
                                    if (DataTableHasUpdatesTable[book])
                                    {
                                        Render(book);
                                        DataTableHasUpdatesTable[book] = false;
                                        rendered = true;
                                    }
                                }
                                finally
                                {
                                    book.ReleaseLock();
                                }
                            }
                            if (rendered)
                            {
                                ApplyGridFilter();
                            }
                        }
                        finally
                        {
                            BidBookGridData.ResumeNotifications();
                        }
                    });
                    await Task.Delay(RenderFrequency, cancelToken);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.Debug("RenderOnIntervalTask was cancelled for symbol: {Symbol}", _symbol);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error in RenderOnIntervalTask for symbol: {Symbol}", _symbol);
            }
        }

        internal void CocktailSort(ObservableCollection<DoyenBookLevel> collection, bool ascending = true)
        {
            bool swapped = true;
            int start = 0;
            int end = collection.Count - 1;

            while (swapped)
            {
                swapped = false;

                // Forward pass: Move the largest element to the end
                for (int i = start; i < end; i++)
                {
                    if (ascending
                        ? collection[i].Price > collection[i + 1].Price
                        : collection[i].Price < collection[i + 1].Price)
                    {
                        // Swap elements
                        (collection[i], collection[i + 1]) = (collection[i + 1], collection[i]);
                        swapped = true;
                    }
                }

                // If no elements were swapped, the collection is sorted
                if (!swapped)
                    break;

                // Reset the swapped flag for the backward pass
                swapped = false;

                // Decrease the end point because the last element is already sorted
                end--;

                // Backward pass: Move the smallest element to the start
                for (int i = end - 1; i >= start; i--)
                {
                    if (ascending
                        ? collection[i].Price > collection[i + 1].Price
                        : collection[i].Price < collection[i + 1].Price)
                    {
                        // Swap elements
                        (collection[i], collection[i + 1]) = (collection[i + 1], collection[i]);
                        swapped = true;
                    }
                }

                // Increase the start point because the first element is already sorted
                start++;
            }
        }

        public override void Dispose()
        {
            _logger.Debug("Disposing DepthOfBookViewModel for symbol: {Symbol}", _symbol);
            
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
            if (_masterDepthOfBook != null)
            {
                _masterDepthOfBook.Clear();
                _masterDepthOfBook = null;
            }
            foreach (var exchange in AccountsController.Instance.DoyenExchangesByType)
            {
                exchange.Value.OrderBookUpdateEvent -= ExchangeClient_OrderBookUpdateEvent;
                exchange.Value.UserOrderUpdatedEvent -= ExchangeClient_UserOrderUpdatedEvent;
            }
            GridFilterUpdated -= DepthOfBookViewModel_GridFilterUpdated;
            Clean();
            DataTable.Clear();
            DataTableHasUpdatesTable.Clear();
            OnDisposedEvent?.Invoke();
            base.Dispose();
        }
    }
}
