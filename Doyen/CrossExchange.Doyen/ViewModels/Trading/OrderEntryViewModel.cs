/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Models.Utility;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using Dock.Model.Mvvm.Controls;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class OrderEntryViewModel : Tool, ISerializedLayout, IDisposableViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<OrderEntryViewModel>();
        
        private Dictionary<CEExchangeType, DoyenExchange>? _exchangeClients;

        internal event OnKeyBindingAdded? KeyBindingAddedEvent;
        internal delegate void OnKeyBindingAdded(KeyBinding keybinding);

        // Font scaling properties
        [ObservableProperty]
        private double _largeFontSize = AppController.Instance.LargeFontSize;

        [ObservableProperty]
        private double _normalFontSize = AppController.Instance.NormalFontSize;

        [ObservableProperty]
        private double _smallFontSize = AppController.Instance.SmallFontSize;

        [ObservableProperty]
        private string? _orderQuantity;

        [ObservableProperty]
        private string? _orderPrice;

        [ObservableProperty]
        private string? _orderNotional;

        [ObservableProperty]
        private List<string> _orderTypes = new List<string>()
        {
            "Limit",
            //"Stop",
            //"Stop Limit"
        };

        [ObservableProperty]
        private string _currentOrderType = "Limit";

        [ObservableProperty]
        private string _markPrice = "0.00";

        [ObservableProperty]
        private List<CEExchangeType>? _exchanges;

        [ObservableProperty]
        private CEExchangeType _currentExchange;

        [ObservableProperty]
        private string? _currentBaseBalance;

        [ObservableProperty]
        private string? _currentQuoteBalance;

        [ObservableProperty]
        private string? _baseSymbol = ". . .";

        [ObservableProperty]
        private string? _quoteSymbol = ". . .";

        [ObservableProperty]
        private bool _loading = true;

        [ObservableProperty]
        private bool _canSendOrder = false;


        private DoyenBalance _doyenBaseBalance = new DoyenBalance()
        {
            Account = "*",
            Exchange = "*",
            Symbol = "*"
        };

        private DoyenBalance _doyenQuoteBalance = new DoyenBalance()
        {
            Account = "*",
            Exchange = "*",
            Symbol = "*"
        };

        private Dictionary<string, List<DoyenOrder>> _ordersByDetailsTable = new Dictionary<string, List<DoyenOrder>>();

        private string? _currentSymbol = null;
        internal string? CurrentSymbol
        {
            get
            {
                return _currentSymbol;
            }
            set
            {
                _currentSymbol = value;
                if (value != null)
                {
                    string[] symbols = value.Split('-');
                    if (symbols.Length == 2)
                    {
                        BaseSymbol = symbols[0];
                        QuoteSymbol = symbols[1];
                    }
                    else
                    {
                        _logger.Error("Invalid symbol format: {Symbol} is not in the format of 'BASE-QUOTE'", value);
                        throw new InvalidOperationException($"{nameof(CurrentSymbol)} is not in the format of 'BASE-QUOTE'.");
                    }
                }
            }
        }

        public DoyenLayout? CurrentLayout { get; set; }
        public Action? OnDisposedEvent { get; set; }

        private volatile bool _hasSubscribedToMasterDepthOfBook = false;
        private bool _fontScalingInitialized = false;

        private SymbolSettings? _symbolSettings;

        public OrderEntryViewModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            _logger.Debug("Initializing OrderEntryViewModel");
            InitializeFontScaling();
            AccountsController.Instance.AccountUpdatedEvent += AccountsController_AccountUpdatedEvent;
            AccountsController_AccountUpdatedEvent();
            PropertyChanged += OrderEntryViewModel_PropertyChanged;
        }

        private void InitializeFontScaling()
        {
            if (!_fontScalingInitialized)
            {
                AppController.Instance.OnFontsResize += Instance_OnFontsResize;
                Instance_OnFontsResize(); // Initialize current font sizes
                _fontScalingInitialized = true;
            }
        }

        private void Instance_OnFontsResize()
        {
            LargeFontSize = AppController.Instance.LargeFontSize;
            NormalFontSize = AppController.Instance.NormalFontSize;
            SmallFontSize = AppController.Instance.SmallFontSize;
        }

        internal void AddKeyBinding(KeyBinding keybinding)
        {
            KeyBindingAddedEvent?.Invoke(keybinding);
        }

        internal void SubscribeSymbol(string symbol)
        {
            if (symbol == null)
            {
                _logger.Error("Cannot subscribe to symbol: symbol is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentSymbol is null.");
            }
            
            _logger.Information("Subscribing to symbol: {Symbol}", symbol);
            CurrentSymbol = symbol;
            
            if (ConfigurationController.Instance.SymbolConfiguration == null)
            {
                _logger.Error("Cannot subscribe to symbol {Symbol}: SymbolConfiguration is null", symbol);
                throw new InvalidOperationException("SymbolConfiguration is null.");
            }
            
            _symbolSettings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(CurrentSymbol);
            if (_symbolSettings == null)
            {
                _logger.Error("Cannot find symbol settings for {Symbol}", CurrentSymbol);
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} SymbolSettings is null for symbol: {CurrentSymbol}.");
            }
            
            _symbolSettings.SymbolSettingsChanged += _symbolSettings_SymbolSettingsChanged;
            
            if (AccountsController.Instance.MasterDepthOfBooks.TryGetValue(CurrentSymbol, out DoyenMasterDepthOfBook? masterBook) && masterBook != null)
            {
                masterBook.MarkPriceChangedEvent += MasterBook_MarkPriceChangedEvent;
                _hasSubscribedToMasterDepthOfBook = true;
                _logger.Debug("Subscribed to master depth of book for {Symbol}", CurrentSymbol);
            }
            else
            {
                AccountsController.Instance.MasterDepthOfBooksUpdatedEvent += AccountsController_MasterDepthOfBooksUpdatedEvent;
                _logger.Debug("Waiting for master depth of book to be available for {Symbol}", CurrentSymbol);
            }
            Loading = false;
            CanSendOrder = true;
        }

        private void _symbolSettings_SymbolSettingsChanged(SymbolSettings settings)
        {
            _logger.Debug("Symbol settings changed for {Symbol}", settings.Symbol);
            // Might be useful later for handling symbol settings changes
        }

        private void AccountsController_MasterDepthOfBooksUpdatedEvent(Dictionary<string, DoyenMasterDepthOfBook?> masterDepthOfBooks)
        {
            if (CurrentSymbol == null)
            {
                _logger.Error("Cannot update master depth of books: CurrentSymbol is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentSymbol is null.");
            }
            
            if (masterDepthOfBooks.TryGetValue(CurrentSymbol, out DoyenMasterDepthOfBook? masterBook) && masterBook != null)
            {
                if(_hasSubscribedToMasterDepthOfBook)
                {
                    masterBook.MarkPriceChangedEvent -= MasterBook_MarkPriceChangedEvent;
                }
                masterBook.MarkPriceChangedEvent += MasterBook_MarkPriceChangedEvent;
                _hasSubscribedToMasterDepthOfBook = true;
                _logger.Debug("Updated subscription to master depth of book for {Symbol}", CurrentSymbol);
            }
            else
            {
                _logger.Error("Master depth of book not found for {Symbol}", CurrentSymbol);
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentBook is null.");
            }
        }

        internal void UnsubscribeSymbol()
        {
            if (Loading) return;
            
            _logger.Debug("Unsubscribing from symbol: {Symbol}", CurrentSymbol);
            AccountsController.Instance.AccountUpdatedEvent -= AccountsController_AccountUpdatedEvent;
            
            if (CurrentSymbol == null)
            {
                _logger.Error("Cannot unsubscribe: CurrentSymbol is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentSymbol is null.");
            }
            
            if (AccountsController.Instance.MasterDepthOfBooks.TryGetValue(CurrentSymbol, out DoyenMasterDepthOfBook? masterBook) && masterBook != null)
            {
                masterBook.MarkPriceChangedEvent -= MasterBook_MarkPriceChangedEvent;
            }
        }

        private void OrderEntryViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch(e.PropertyName)
            {
                case "CurrentExchange":
                case "QuoteSymbol":
                    UpdateBalance();
                    break;
                case "OrderQuantity":
                case "OrderPrice":
                    if (OrderQuantity != null && OrderPrice != null)
                    {
                        if (decimal.TryParse(OrderQuantity, out decimal quantity))
                        {
                            if(decimal.TryParse(OrderPrice, out decimal price))
                            {
                                OrderNotional = (quantity * price).ToString();
                            }
                            else
                            {
                                OrderNotional = string.Empty;
                            }   
                        }
                    }
                    else
                    {
                        OrderNotional = null;
                    }
                    break;
            }
        }

        private void AccountsController_AccountUpdatedEvent()
        {
            _logger.Debug("Account updated event triggered");
            Exchanges = new List<CEExchangeType>();
            _exchangeClients = new Dictionary<CEExchangeType, DoyenExchange>();
            
            foreach (var accountName in AccountsController.Instance.LoadedAccounts())
            {
                var account = AccountsController.Instance.GetAccount(accountName);
                if (account == null)
                {
                    _logger.Error("Account {AccountName} is null", accountName);
                    throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} Account is null.");
                }
                if (account.TradingEnabled == false) continue;
                if (account.ExchangeClient != null)
                {
                    if (account.ExchangeClient.AuthenticatedWebSocket != null && account.ExchangeClient.AuthenticatedWebSocket.State == Websockets.CEWebSocketState.Connected)
                    {
                        Exchanges.Add(account.ExchangeClient.Configuration.Exchange);
                    }
                    _exchangeClients.Add(account.ExchangeClient.Configuration.Exchange, account.ExchangeClient);
                    account.ExchangeClient.UserOrderUpdatedEvent += ExchangeClient_UserOrderUpdatedEvent;
                }
            }
            
            if (_exchangeClients == null)
            {
                _logger.Error("ExchangeClients is null after account update");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} ExchangeClients is null.");
            }
            if (_exchangeClients.Count == 0)
            {
                _logger.Warning("No exchange clients available after account update");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} ExchangeClients is empty.");
            }
            
            var validExchanges = _exchangeClients.Where(t => t.Value.AuthenticatedWebSocket != null);
            if (validExchanges == null || validExchanges.Count() == 0)
            {
                CurrentExchange = default;
                return;
            }
            ICrossExchangeClient? firstExchange = validExchanges.First().Value.Client;
            if(firstExchange == null)
            {
                _logger.Error("First exchange client is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} FirstExchange is null.");
            }
            CurrentExchange = firstExchange.Exchange;
            _logger.Information("Set current exchange to {Exchange}", CurrentExchange);
        }

        private void ExchangeClient_UserOrderUpdatedEvent(DoyenOrder order)
        {
            string key = GetDetailsKey(order);
            if (_ordersByDetailsTable.TryGetValue(key, out var orders))
            {
                if (order.TerminalStatus)
                {
                    _ordersByDetailsTable.Remove(key);
                    _logger.Debug("Removed terminal order {OrderId} from tracking", order.OrderId);
                }
                else
                {
                    var existingOrder = orders.FirstOrDefault(o => o.OrderId == order.OrderId);
                    if (existingOrder != null)
                    {
                        existingOrder.Copy(order);
                    }
                    else
                    {
                        orders.Add(order);
                    }
                }
            }
            else
            {
                _ordersByDetailsTable.Add(key, new List<DoyenOrder> { order });
                _logger.Debug("Added new order {OrderId} to tracking", order.OrderId);
            }
        }

        internal async Task BookLevelClicked(DoyenBookLevel bookLevel)
        {
            if (bookLevel == null)
            {
                _logger.Error("Cannot process book level click: BookLevel is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} BookLevel is null.");
            }
            if (_symbolSettings == null)
            {
                _logger.Error("Cannot process book level click: SymbolSettings is null");
                throw new Exception($"{nameof(OrderEntryViewModel)} BookLevel symbol is null.");
            }
            
            _logger.Debug("Book level clicked: {Symbol} {Exchange} {Price} {Size}", 
                bookLevel.Symbol, bookLevel.Exchange, bookLevel.Price, bookLevel.Size);
                
            if (_symbolSettings.DepthOfBookCancelOrders && bookLevel.Index == DepthOfBookViewModel.USER_INDEX_LEVEL)
            {
                if(_ordersByDetailsTable.TryGetValue(GetDetailsKey(bookLevel.Symbol ?? throw new Exception($"{nameof(OrderEntryViewModel)} BookLevel symbol is null."), 
                    bookLevel.Exchange, bookLevel.Price, bookLevel.Size), out List<DoyenOrder>? orders) && orders != null)
                {
                    _logger.Information("Cancelling {OrderCount} orders at level {Price}", orders.Count, bookLevel.Price);
                    foreach(var order in orders)
                    {
                        await CancelOrder(order);
                    }
                }
            }
            else
            {
                if (_symbolSettings.DepthOfBookCopyPrice)
                {
                    SetOrderPrice(bookLevel.Price);
                }
                if (_symbolSettings.DepthOfBookCopySize)
                {
                    SetOrderQuantity(bookLevel.Size);
                }
            }
        }

        internal void SetOrderPrice(decimal price)
        {
            OrderPrice = price.ToString();
        }

        internal void SetOrderQuantity(decimal quantity)
        {
            OrderQuantity = quantity.ToString();
        }

        internal void SetOrderQuantityFromNotional(decimal notional)
        {
            if (_symbolSettings == null)
            {
                _logger.Error("Cannot set order quantity from notional: SymbolSettings is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} SymbolSettings is null.");
            }
            if (OrderPrice == null)
            {
                decimal price = decimal.Parse(MarkPrice);
                OrderPrice = Math.Round(price, _symbolSettings.QuotePrecision).ToString();
                OrderQuantity = Math.Round((notional / price), _symbolSettings.BasePrecision).ToString();
            }
            else if (decimal.TryParse(OrderPrice, out decimal price))
            {
                OrderPrice = Math.Round(price, _symbolSettings.QuotePrecision).ToString();
                OrderQuantity = Math.Round((notional / price), _symbolSettings.BasePrecision).ToString();
            }
        }

        internal async Task CancelLastOrder()
        {
            var lastOrder = _ordersByDetailsTable.Values.SelectMany(t => t.Where(o => o.Status == CEOrderStatus.Open)).MaxBy(o => o.OrderTime);
            if(lastOrder != null)
            {
                _logger.Information("Cancelling last order: {OrderId}", lastOrder.OrderId);
                await CancelOrder(lastOrder);
            }
            else
            {
                _logger.Debug("No open orders found to cancel");
            }
        }

        private async Task CancelOrder(DoyenOrder order)
        {
            try 
            { 
                DoyenExchange? client = AccountsController.Instance.GetExchange(order.ExchangeType);
                if (client == null)
                {
                    _logger.Error("Cannot cancel order {OrderId}: Exchange client not found for {Exchange}", order.OrderId, order.ExchangeType);
                    throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} Client is null.");
                }
                
                _logger.Information("Cancelling order {OrderId} on {Exchange}", order.OrderId, order.ExchangeType);
                await client.CancelOrder(order);
                NotificationController.Instance.Show($"{_currentSymbol} Order", $"Cancelled order: {order.OrderId}", Avalonia.Controls.Notifications.NotificationType.Information);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to cancel order {OrderId}: {ErrorMessage}", order.OrderId, ex.Message);
                NotificationController.Instance.Show($"{_currentSymbol} Order", $"Error cancelling last order: {ex.Message}", Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }

        private void MasterBook_MarkPriceChangedEvent(decimal price)
        {
            if (ConfigurationController.Instance.SymbolConfiguration == null)
            {
                _logger.Error("Cannot update mark price: SymbolConfiguration is null");
                throw new InvalidOperationException("SymbolConfiguration is null.");
            }
            var settings = ConfigurationController.Instance.SymbolConfiguration.GetSymbolSettings(CurrentSymbol);
            MarkPrice = Math.Round(price, settings.QuotePrecision).ToString();
        }
        
        private CEExchangeType _lastExchange = CEExchangeType.Unknown;

        private void UpdateBalance()
        {
            if (CurrentExchange == _lastExchange)
            {
                return;
            }
            _lastExchange = CurrentExchange;

            _logger.Debug("Updating balance for exchange {Exchange}", CurrentExchange);

            DoyenExchange? exchange = AccountsController.Instance.GetExchange(CurrentExchange);
            if (exchange == null)
            {
                _logger.Warning("No exchange found for {Exchange}", CurrentExchange);
                NotificationController.Instance.Show("Order Entry", $"No exchange found for {CurrentExchange}. Please check your account settings.", Avalonia.Controls.Notifications.NotificationType.Warning);
                CurrentExchange = _lastExchange;
                return;
            }
            else if(exchange.Account == null)
            {
                _logger.Warning("No account found for exchange {Exchange}", CurrentExchange);
                NotificationController.Instance.Show("Order Entry", $"No account found for {CurrentExchange}. Please check your account settings.", Avalonia.Controls.Notifications.NotificationType.Warning);
                CurrentExchange = _lastExchange;
                return;
            }
            else if(BaseSymbol == null)
            {
                _logger.Warning("No base symbol found for {Symbol}", CurrentSymbol);
                NotificationController.Instance.Show("Order Entry", $"No base symbol found for {CurrentSymbol}. Please check your symbol settings.", Avalonia.Controls.Notifications.NotificationType.Warning);
                CurrentExchange = _lastExchange;
                return;
            }
            else if(QuoteSymbol == null)
            {
                _logger.Warning("No quote symbol found for {Symbol}", CurrentSymbol);
                NotificationController.Instance.Show("Order Entry", $"No quote symbol found for {CurrentSymbol}. Please check your symbol settings.", Avalonia.Controls.Notifications.NotificationType.Warning);
                CurrentExchange = _lastExchange;
                return;
            }
            if (_doyenBaseBalance.Account != "*")
            {
                _doyenBaseBalance.PropertyChanged -= _doyenBaseBalance_PropertyChanged;
            }
            if (_doyenQuoteBalance.Account != "*")
            {
                _doyenQuoteBalance.PropertyChanged -= _doyenQuoteBalance_PropertyChanged;
            }
            if (!exchange.Balances.TryGetValue(BaseSymbol, out DoyenBalance? baseBalance) || baseBalance == null)
            {
                baseBalance = new DoyenBalance()
                {
                    Account = exchange.Account,
                    Exchange = CurrentExchange.ToString(),
                    Symbol = BaseSymbol,
                    Available = 0,
                    Locked = 0
                };
                exchange.Balances[BaseSymbol] = baseBalance;
                _logger.Debug("Created new base balance for {Symbol}", BaseSymbol);
            }
            _doyenBaseBalance = baseBalance;

            if(!exchange.Balances.TryGetValue(QuoteSymbol, out DoyenBalance? quoteBalance) || quoteBalance == null)
            {
                quoteBalance = new DoyenBalance()
                {
                    Account = exchange.Account,
                    Exchange = CurrentExchange.ToString(),
                    Symbol = QuoteSymbol,
                    Available = 0,
                    Locked = 0
                };
                exchange.Balances[QuoteSymbol] = quoteBalance;
                _logger.Debug("Created new quote balance for {Symbol}", QuoteSymbol);
            }
            _doyenQuoteBalance = quoteBalance;
            
            if(BaseSymbol == null)
            {
                _logger.Error("BaseSymbol is null after balance update");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} BaseSymbol is null.");
            }
            _doyenBaseBalance.PropertyChanged += _doyenBaseBalance_PropertyChanged;
            CurrentBaseBalance = GetBalanceAndSubscribe(exchange, exchange.Account, BaseSymbol).Available.ToString();
            
            if (QuoteSymbol == null)
            {
                _logger.Error("QuoteSymbol is null after balance update");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} QuoteSymbol is null.");
            }
            _doyenQuoteBalance.PropertyChanged += _doyenQuoteBalance_PropertyChanged;
            CurrentQuoteBalance = GetBalanceAndSubscribe(exchange, exchange.Account, QuoteSymbol).Available.ToString();
        }

        private void _doyenBaseBalance_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Available" || e.PropertyName == "Locked")
            {
                CurrentBaseBalance = _doyenBaseBalance.Available.ToString();
            }
        }

        private void _doyenQuoteBalance_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Available" || e.PropertyName == "Locked")
            {
                CurrentQuoteBalance = _doyenQuoteBalance.Available.ToString();
            }
        }

        private DoyenBalance GetBalanceAndSubscribe(DoyenExchange exchange, string accountName, string symbol)
        {
            if (exchange  == null)
            {
                _logger.Error("Cannot get balance: ExchangeClient is null for symbol {Symbol}", symbol);
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} ExchangeClient is null.");
            }
            if (exchange.Balances.TryGetValue(symbol, out DoyenBalance? balance))
            {
                return balance;
            }
            else
            {
                return new DoyenBalance()
                {
                    Account = accountName,
                    Exchange = exchange.ToString(),
                    Symbol = symbol,
                    Available = 0,
                    Locked = 0
                };
            }
        }

        [RelayCommand]
        internal async Task BuyOrder()
        {
            if (CurrentSymbol == null)
            {
                _logger.Error("Cannot place buy order: CurrentSymbol is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentSymbol is null.");
            }
            if (CurrentOrderType == null)
            {
                _logger.Error("Cannot place buy order: CurrentOrderType is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentOrderType is null.");
            }
            if (OrderQuantity == null)
            {
                _logger.Error("Cannot place buy order: OrderQuantity is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} OrderQuantity is null.");
            }
            if (OrderPrice == null)
            {
                _logger.Error("Cannot place buy order: OrderPrice is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} OrderPrice is null.");
            }
            if (_exchangeClients == null)
            {
                _logger.Error("Cannot place buy order: ExchangeClients is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} ExchangeClients is null.");
            }
            
            if (_exchangeClients != null && _exchangeClients.TryGetValue(CurrentExchange, out DoyenExchange? exchangeClient))
            {
                if (exchangeClient == null)
                {
                    _logger.Debug("Cannot place buy order: ExchangeClient is null for {Exchange}", CurrentExchange);
                    throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} ExchangeClient is null.");
                }
                
                DoyenOrder order = new DoyenOrder()
                {
                    Symbol = CurrentSymbol,
                    OrderType = CurrentOrderType,
                    Price = decimal.Parse(OrderPrice),
                    Size = decimal.Parse(OrderQuantity),
                    Side = "Buy",
                    ExchangeType = CurrentExchange
                };
                
                _logger.Information("Placing buy order: {Symbol} {Quantity} @ {Price} on {Exchange}", 
                    CurrentSymbol, OrderQuantity, OrderPrice, CurrentExchange);
                    
                try
                {
                    CEOrder result = await exchangeClient.SendOrder(order);
                    order.OrderId = result.OrderId ?? throw new InvalidOperationException($"{nameof(CEOrder)} ClientOrderId is null.");
                    _logger.Information("Buy order placed successfully: {OrderId}", order.OrderId);
                    NotificationController.Instance.Show($"{_currentSymbol} Order", $"Opened new order: {order.OrderId}", Avalonia.Controls.Notifications.NotificationType.Information);
                }
                catch(Exception ex)
                {
                    _logger.Error(ex, "Failed to place buy order: {ErrorMessage}", ex.Message);
                    NotificationController.Instance.Show($"{_currentSymbol} Order", $"Failed to send order: {ex.Message}", Avalonia.Controls.Notifications.NotificationType.Error);
                }
            }
            else
            {
                _logger.Debug("Cannot place buy order: ExchangeClient is null for {Exchange}", CurrentExchange);
                NotificationController.Instance.Show("Order Entry", $"Invalid exchange: {CurrentExchange}. Please check your account settings.", Avalonia.Controls.Notifications.NotificationType.Warning);
            }
        }

        internal void CurrentBaseBalanceClicked()
        {
            if (CurrentBaseBalance == null)
            {
                _logger.Error("Cannot set order quantity: CurrentBaseBalance is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentBaseBalance is null.");
            }
            OrderQuantity = CurrentBaseBalance;
            _logger.Debug("Set order quantity to current base balance: {Quantity}", CurrentBaseBalance);
        }

        [RelayCommand]
        internal async Task SellOrder()
        {
            if (CurrentSymbol == null)
            {
                _logger.Error("Cannot place sell order: CurrentSymbol is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentSymbol is null.");
            }
            if (CurrentOrderType == null)
            {
                _logger.Error("Cannot place sell order: CurrentOrderType is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentOrderType is null.");
            }
            if (OrderQuantity == null)
            {
                _logger.Error("Cannot place sell order: OrderQuantity is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} OrderQuantity is null.");
            }
            if (OrderPrice == null)
            {
                _logger.Error("Cannot place sell order: OrderPrice is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} OrderPrice is null.");
            }
            if (_exchangeClients == null)
            {
                _logger.Error("Cannot place sell order: ExchangeClients is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} ExchangeClients is null.");
            }

            if (_exchangeClients != null && _exchangeClients.TryGetValue(CurrentExchange, out DoyenExchange? exchangeClient))
            {
                if (exchangeClient == null)
                {
                    _logger.Error("Cannot place sell order: ExchangeClient is null for {Exchange}", CurrentExchange);
                    throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} ExchangeClient is null.");
                }
                
                DoyenOrder order = new DoyenOrder()
                {
                    Symbol = CurrentSymbol,
                    OrderType = CurrentOrderType,
                    Price = decimal.Parse(OrderPrice),
                    Size = decimal.Parse(OrderQuantity),
                    Side = "Sell",
                    ExchangeType = CurrentExchange
                };
                
                _logger.Information("Placing sell order: {Symbol} {Quantity} @ {Price} on {Exchange}", 
                    CurrentSymbol, OrderQuantity, OrderPrice, CurrentExchange);
                    
                try
                {
                    CEOrder result = await exchangeClient.SendOrder(order);
                    order.OrderId = result.OrderId ?? throw new InvalidOperationException($"{nameof(CEOrder)} ClientOrderId is null.");
                    _logger.Information("Sell order placed successfully: {OrderId}", order.OrderId);
                    NotificationController.Instance.Show($"{_currentSymbol} Order", $"Opened new order: {order.OrderId}", Avalonia.Controls.Notifications.NotificationType.Information);
                }
                catch (ExchangeSharp.APIException ex)
                {
                    _logger.Error(ex, "Failed to place sell order: {ErrorMessage}", ex.Message);
                    NotificationController.Instance.Show($"{_currentSymbol} Order", $"Failed to send order: {ex.Message}", Avalonia.Controls.Notifications.NotificationType.Error);
                }
            }
            else
            {
                _logger.Debug("Cannot place buy order: ExchangeClient is null for {Exchange}", CurrentExchange);
                NotificationController.Instance.Show("Order Entry", $"Invalid exchange: {CurrentExchange}. Please check your account settings.", Avalonia.Controls.Notifications.NotificationType.Warning);
            }
        }

        internal string GetDetailsKey(string symbol, CEExchangeType exchange, decimal price, decimal size)
        {
            return $"{symbol}-{exchange}-{price}-{size.ToString("0.0000000")}";
        }

        private string GetDetailsKey(DoyenOrder order)
        {
            if (order == null)
            {
                _logger.Error("Cannot get details key: Order is null");
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} Order is null.");
            }
            if (order.Symbol == null)
            {
                _logger.Error("Cannot get details key: Order symbol is null for order {OrderId}", order.OrderId);
                throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} Symbol is null.");
            }
            return GetDetailsKey(order.Symbol, order.ExchangeType, order.Price, order.Size);
        }


        public string SaveLayout()
        {
            OrderEntryLayout layout = new OrderEntryLayout();
            layout.Symbol = CurrentSymbol;
            layout.Size = OrderQuantity;
            layout.Price = OrderPrice;
            layout.Exchange = CurrentExchange.ToString();
            layout.OrderType = CurrentOrderType;
            CurrentLayout = layout;
            return layout.Json ?? throw new Exception("Layout is null. This should not happen.");
        }

        public void LoadLayout(string layout)
        {
            _logger.Debug("Loading order entry layout");
            
            OrderEntryLayout? oeLayout = JsonSerializer.Deserialize<OrderEntryLayout>(layout);
            if (oeLayout == null)
            {
                _logger.Error("Failed to deserialize order entry layout");
                throw new Exception("Layout is null. This should not happen.");
            }
            
            if (oeLayout.Exchange != null)
            {
                if (Enum.TryParse(typeof(CEExchangeType), oeLayout.Exchange, out object? exchangeType) && exchangeType != null && exchangeType is CEExchangeType)
                {
                    CurrentExchange = (CEExchangeType)exchangeType;
                }
            }
            if(oeLayout.Symbol == null)
            {
                _logger.Error("Layout symbol is null");
                throw new Exception("Layout symbol is null. This should not happen.");
            }
            else
            {
                CurrentSymbol = oeLayout.Symbol;
            }
            if (oeLayout.OrderType != null)
            {
                CurrentOrderType = oeLayout.OrderType;
            }
            if (oeLayout.Size != null)
            {
                OrderQuantity = oeLayout.Size.ToString();
            }
            if (oeLayout.Price != null)
            {
                OrderPrice = oeLayout.Price.ToString();
            }
            CurrentLayout = oeLayout;
            _logger.Information("Order entry layout loaded for symbol {Symbol}", CurrentSymbol);
        }

        public void Dispose()
        {
            _logger.Debug("Disposing OrderEntryViewModel");
            
            if (_fontScalingInitialized)
            {
                AppController.Instance.OnFontsResize -= Instance_OnFontsResize;
                _fontScalingInitialized = false;
            }
            
            if (CurrentSymbol != null && _symbolSettings != null)
            {
                _symbolSettings.SymbolSettingsChanged -= _symbolSettings_SymbolSettingsChanged;
            }
            
            if (AccountsController.Instance.MasterDepthOfBooks.TryGetValue(CurrentSymbol ?? throw new InvalidOperationException($"{nameof(OrderEntryViewModel)} CurrentSymbol is null."), out DoyenMasterDepthOfBook? masterBook) && masterBook != null)
            {
                masterBook.MarkPriceChangedEvent -= MasterBook_MarkPriceChangedEvent;
            }
            AccountsController.Instance.AccountUpdatedEvent -= AccountsController_AccountUpdatedEvent;
            PropertyChanged -= OrderEntryViewModel_PropertyChanged;
            OnDisposedEvent?.Invoke();
        }
    }
}
