using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Websockets;
using IBApi;
using Serilog;

namespace SimpleSpreadTrader
{
    internal class SpreadTrader
    {
        // Configuration parameters
        private readonly string _symbol;
        private readonly decimal _targetSpreadPercent; // e.g.,0.002 for0.2%
        private readonly decimal _orderSize;
        private readonly decimal _minProfitPercent; // e.g.,0.001 for0.1%
        private readonly bool _usePostOnly;

        // State tracking
        private CEOrder? _openOrder = null;
        private CEOrder? _closeOrder = null;
        private decimal _entryPrice =0m;
        private decimal _currentMidPrice =0m;
        private int _currentPosition = 0;
        private bool _isLongPosition = true;

        // API clients
        private ICrossExchangeClient _exchangeClient;
        private ICEPublicWebSocket _dataSocket;
        private ICEAuthenticatedWebSocket _tradingSocket;

        // Locks
        private SemaphoreSlim _tradingLock = new SemaphoreSlim(1,1);

        public SpreadTrader(
            ICrossExchangeClient exchangeClient,
            ICEPublicWebSocket dataSocket,
            ICEAuthenticatedWebSocket tradingSocket,
            string symbol,
            decimal orderSize,
            int initialPosition = 0,
            decimal targetSpreadPercent =0.002m,
            decimal minProfitPercent =0.001m,
            bool usePostOnly = true)
        {
            _exchangeClient = exchangeClient;
            _dataSocket = dataSocket;
            _tradingSocket = tradingSocket;
            _symbol = symbol;
            _orderSize = orderSize;
            _currentPosition = initialPosition;
            _targetSpreadPercent = targetSpreadPercent;
            _minProfitPercent = minProfitPercent;
            _usePostOnly = usePostOnly;

            // Subscribe to events
            _dataSocket.OrderBookUpdate += OnOrderBookUpdate;
            _dataSocket.TradeUpdate += OnTradeUpdate;
            _tradingSocket.OrderUpdate += OnUserOrderUpdate;
            _tradingSocket.TradeUpdate += OnUserTradeUpdate;
        }

        internal async Task Start()
        {
            Log.Information("Starting SpreadTrader for {Symbol}", _symbol);
            Log.Information("Target Spread: {Spread}%, Min Profit: {Profit}%, Order Size: {Size}",
                _targetSpreadPercent *100, _minProfitPercent *100, _orderSize);
            if (_exchangeClient.Exchange == CEExchangeType.Schwab)
            {
                Log.Information("Using Schwab Exchange - ensure account has sufficient buying power and permissions.");
                await _dataSocket.SubscribeOrderBookAsync($"NYSE-{_symbol}");
                await _dataSocket.SubscribeOrderBookAsync($"NASDAQ-{_symbol}");
                await _dataSocket.SubscribeTradesAsync(_symbol);
                await _tradingSocket.RunAsync();
            }
            else
            {
                await _dataSocket.ConnectAsync();
                await _dataSocket.StartAsync();
                await _dataSocket.SubscribeOrderBookAsync(_symbol);

                await _tradingSocket.ConnectAsync();
                await _tradingSocket.StartAsync();
            }
            Log.Information("SpreadTrader started successfully");
        }

        private async void OnOrderBookUpdate(CEBook book)
        {
            if (book.Symbol != _symbol) return;
            if (book.BestBid == decimal.MinValue || book.BestAsk == decimal.MaxValue) return;

            await _tradingLock.WaitAsync();
            try
            {
                // Calculate current market metrics
                decimal bid = book.BestBid;
                decimal ask = book.BestAsk;
                decimal spread = ask - bid;
                decimal spreadPercent = spread / ask;
                _currentMidPrice = (bid + ask) /2m;

                Log.Debug("OrderBook Update: Bid={Bid}, Ask={Ask}, Spread={SpreadPercent:P3}, Mid={Mid}",
                    bid, ask, spreadPercent, _currentMidPrice);

                // Handle open position logic
                if (_openOrder != null && _openOrder.Status == CEOrderStatus.Open)
                {
                    await CheckOpenOrderConditions(bid, ask, spreadPercent);
                }
                else if (_currentPosition == 0 && (_openOrder == null || _openOrder.IsInTerminalStatus))
                {
                    await CheckEntryConditions(bid, ask, spreadPercent);
                }

                // Handle close position logic
                if (_closeOrder != null && _closeOrder.Status == CEOrderStatus.Open)
                {
                    await CheckCloseOrderConditions(bid, ask);
                }
                else if (_currentPosition > 0 || (_openOrder != null && _openOrder.Status == CEOrderStatus.Filled && _closeOrder == null))
                {
                    await CheckExitConditions(bid, ask);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error processing order book update");
            }
            finally
            {
                _tradingLock.Release();
            }
        }

        private async Task CheckEntryConditions(decimal bid, decimal ask, decimal spreadPercent)
        {
            // Only enter if spread is favorable
            if (spreadPercent < _targetSpreadPercent)
            {
                Log.Debug("Spread {SpreadPercent:P3} is below target {TargetPercent:P3}, skipping entry",
                    spreadPercent, _targetSpreadPercent);
                return;
            }

            // Place a buy order at the bid (maker order)
            decimal entryPrice = bid;
            _isLongPosition = true;

            Log.Information("Entry conditions met! Placing BUY order at {Price}", entryPrice);

            try
            {
                _openOrder = await _exchangeClient.SendOrder(
                    _symbol,
                    CEOrderSide.BuyOpen,
                    entryPrice,
                    _orderSize);

                _entryPrice = entryPrice;
                Log.Information("Order placed: {OrderId}", _openOrder.OrderId);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to place entry order");
                _openOrder = null;
            }
        }

        private async Task CheckOpenOrderConditions(decimal bid, decimal ask, decimal spreadPercent)
        {
            if (_openOrder == null) return;

            // Cancel if spread becomes unfavorable or price moved too far
            decimal currentEntryPrice = _isLongPosition ? bid : ask;
            decimal priceChange = Math.Abs(currentEntryPrice - _entryPrice) / _entryPrice;

            if (spreadPercent < _targetSpreadPercent *0.5m || priceChange > 0.01m)
            {
                Log.Information("Cancelling open order due to unfavorable conditions. Spread={SpreadPercent:P3}, PriceChange={Change:P3}",
                    spreadPercent, priceChange);

                try
                {
                    await _exchangeClient.CancelOrder(_openOrder.OrderId ?? "", _symbol);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to cancel order");
                }
            }
        }

        private async Task CheckExitConditions(decimal bid, decimal ask)
        {
            CEOrderSide exitSide = _isLongPosition ? CEOrderSide.SellClose : CEOrderSide.BuyClose;
            try
            {
                _closeOrder = await _exchangeClient.SendOrder(
                    _symbol,
                    exitSide,
                    ask,
                    -_currentPosition,
                    CEOrderType.Limit,
                    postOnly: _usePostOnly);

                Log.Information("Close order placed: {OrderId}", _closeOrder.OrderId);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to place exit order");
            }
        }

        private async Task CheckCloseOrderConditions(decimal bid, decimal ask)
        {
            if (_closeOrder == null) return;

            // Check if we should adjust the close order price
            decimal currentExitPrice = _isLongPosition ? ask : bid;
            decimal orderPrice = _closeOrder.Price;
            decimal priceChange = Math.Abs(currentExitPrice - orderPrice) / orderPrice;

            // If price moved significantly, cancel and replace order
            if (priceChange >0.005m)
            {
                Log.Information("Adjusting close order due to price movement. Old={Old}, New={New}",
                    orderPrice, currentExitPrice);

                try
                {
                    await _exchangeClient.CancelOrder(_closeOrder.OrderId ?? "", _symbol);
                    _closeOrder = null; // Will be recreated in next update
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to cancel close order");
                }
            }
        }

        private void OnTradeUpdate(CETrade trade)
        {
            if (trade == null || trade.Symbol != _symbol) return;

            Log.Debug("Trade Update: Price={Price}, Size={Size}, Side={Side}",
                trade.Price, trade.Size, trade.Side);
        }

        private void OnUserOrderUpdate(CEOrder order)
        {
            if (order.Symbol != _symbol) return;

            Log.Information("Order Update: {OrderId}, Status={Status}, Side={Side}, Price={Price}, Filled={Filled}/{Size}",
                order.OrderId, order.Status, order.Side, order.Price, order.SizeFilled, order.Size);

            // Update our tracked orders
            if (_openOrder != null && order.OrderId == _openOrder.OrderId)
            {
                _openOrder.Update(order);

                if (order.Status == CEOrderStatus.Filled)
                {
                    Log.Information("Entry order FILLED at {Price}", order.FillPrice);
                    _entryPrice = order.FillPrice;
                }
                else if (order.Status == CEOrderStatus.Cancelled)
                {
                    Log.Information("Entry order CANCELLED");
                    _openOrder = null;
                }
            }

            if (_closeOrder != null && order.OrderId == _closeOrder.OrderId)
            {
                _closeOrder.Update(order);

                if (order.Status == CEOrderStatus.Filled)
                {
                    decimal realizedPnL = _isLongPosition
                        ? (order.FillPrice - _entryPrice) / _entryPrice
                        : (_entryPrice - order.FillPrice) / _entryPrice;

                    Log.Information("Close order FILLED at {Price}, Realized PnL: {PnL:P3}",
                        order.FillPrice, realizedPnL);

                    // Reset position
                    _openOrder = null;
                    _closeOrder = null;
                    _entryPrice =0m;
                }
                else if (order.Status == CEOrderStatus.Cancelled)
                {
                    Log.Information("Close order CANCELLED");
                    _closeOrder = null;
                }
            }
        }

        private void OnUserTradeUpdate(CETrade trade)
        {
            if (trade.Symbol != _symbol) return;

            Log.Information("User Trade: {OrderId}, Price={Price}, Size={Size}, Side={Side}",
                trade.OrderId, trade.Price, trade.Size, trade.Side);
        }

        public async Task Stop()
        {
            Log.Information("Stopping SpreadTrader...");

            // Cancel any open orders
            if (_openOrder != null && _openOrder.Status == CEOrderStatus.Open)
            {
                try
                {
                    await _exchangeClient.CancelOrder(_openOrder.OrderId ?? "", _symbol);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to cancel open order on stop");
                }
            }

            if (_closeOrder != null && _closeOrder.Status == CEOrderStatus.Open)
            {
                try
                {
                    await _exchangeClient.CancelOrder(_closeOrder.OrderId ?? "", _symbol);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to cancel close order on stop");
                }
            }

            await _dataSocket.DisconnectAsync();
            await _tradingSocket.DisconnectAsync();

            Log.Information("SpreadTrader stopped");
        }
    }
}
