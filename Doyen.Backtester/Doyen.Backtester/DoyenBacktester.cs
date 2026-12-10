using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Crypto.Websockets;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using ExchangeSharp;

namespace Doyen.Backtester
{
    public enum BacktestExecutionMethod
    {
        None,
        TradeAllocation, // Allocate fills based on actual trades that occurred during the backtest period
        SlippageModel, // Simulate fills based on a slippage model that accounts for market conditions and order size
    }

    public enum BacktestFillMethod
    {
        None,
        FIFO,
        ProRata,
    }

    internal class DoyenBacktestBookTracker
    {
        public decimal SizeAtOpen { get; private set; }
        public decimal OrderSize { get; set; }
        public decimal SizeAhead { get; private set; } = 0m;
        private decimal _lastSize = 0m;

        public readonly CEOrder Order;
        public readonly CEBookLevelSide Side;
        public readonly decimal Price;

        public DoyenBacktestBookTracker(
            CEOrder order,
            CEBook openingBook,
            CEBookLevelSide side,
            decimal price
        )
        {
            Order = order;
            Side = side;
            Price = price;
            SizeAtOpen =
                order.Side == CEOrderSide.BuyOpen
                    ? openingBook.Bids.FirstOrDefault(l => l.Price == price)?.Size ?? 0
                    : openingBook.Asks.FirstOrDefault(l => l.Price == price)?.Size ?? 0;
            OrderSize = order.Size;
            // SizeAtOpen is the total level size (which already includes our order),
            // so the baseline for tracking is SizeAtOpen, not SizeAtOpen + OrderSize.
            _lastSize = SizeAtOpen;
        }

        public void UpdateSizeAhead(CEBook currentBook)
        {
            var currentLevel =
                Side == CEBookLevelSide.Bid
                    ? currentBook.Bids.FirstOrDefault(l => l.Price == Price)
                    : currentBook.Asks.FirstOrDefault(l => l.Price == Price);
            if (currentLevel != null)
            {
                if (currentLevel.Size != _lastSize)
                {
                    if (currentLevel.Size < _lastSize)
                    {
                        // Level shrank: orders ahead of us are being consumed.
                        SizeAhead = Math.Max(0, SizeAhead - (_lastSize - currentLevel.Size));
                    }
                    // Level grew: new orders joined behind us in the FIFO queue — SizeAhead is unchanged.
                    _lastSize = currentLevel.Size;
                }
            }
        }
    }

    public class DoyenBacktest
    {
        private readonly SimulatedClient _simulatedClient;

        public decimal StartingBalance { get; set; }
        public decimal EndingBalance { get; set; }
        public List<decimal> BalanceHistory { get; private set; } = new List<decimal>();

        public decimal ProfitLoss => EndingBalance - StartingBalance;
        public decimal ProfitLossPercentage =>
            StartingBalance != 0 ? (ProfitLoss / StartingBalance) * 100 : 0;

        public int TotalTrades { get; set; }
        public int WinningTrades { get; set; }
        public int LosingTrades => TotalTrades - WinningTrades;

        public List<decimal> TradeReturns { get; private set; } = new List<decimal>();
        public decimal AverageReturn => TradeReturns.Count > 0 ? TradeReturns.Average() : 0;
        public decimal MaxReturn => TradeReturns.Count > 0 ? TradeReturns.Max() : 0;
        public decimal MinReturn => TradeReturns.Count > 0 ? TradeReturns.Min() : 0;
        public decimal ReturnStdDev =>
            TradeReturns.Count > 1
                ? (decimal)
                    System.Math.Sqrt(
                        TradeReturns.Average(r =>
                            (double)System.Math.Pow((double)(r - AverageReturn), 2)
                        )
                    )
                : 0;
        public decimal SharpeRatio => ReturnStdDev != 0 ? AverageReturn / ReturnStdDev : 0;
        public decimal SortinoRatio
        {
            get
            {
                var negativeReturns = TradeReturns.Where(r => r < 0).ToList();
                var downsideStdDev =
                    negativeReturns.Count > 1
                        ? (decimal)
                            System.Math.Sqrt(
                                negativeReturns.Average(r =>
                                    (double)System.Math.Pow((double)(r - AverageReturn), 2)
                                )
                            )
                        : 0;
                return downsideStdDev != 0 ? AverageReturn / downsideStdDev : 0;
            }
        }
        public decimal MaxDrawdown
        {
            get
            {
                if (BalanceHistory.Count == 0)
                    return 0;
                decimal peak = BalanceHistory[0];
                decimal maxDrawdown = 0;
                foreach (var balance in BalanceHistory)
                {
                    if (balance > peak)
                        peak = balance;
                    var drawdown = peak - balance;
                    if (drawdown > maxDrawdown)
                        maxDrawdown = drawdown;
                }
                return maxDrawdown;
            }
        }

        private readonly SimulatedPublicWebSocket _dataSocket;
        private readonly SimulatedAuthenticatedWebSocket _tradeSocket;
        private readonly BacktestExecutionMethod _executionMethod;
        private readonly BacktestFillMethod _fillMethod;

        private readonly List<CEOrder> _buyOrders = new List<CEOrder>();
        private readonly List<CEOrder> _sellOrders = new List<CEOrder>();

        // ConcurrentDictionary so OnOrderUpdated can safely remove a filled/cancelled entry
        // even when it fires synchronously inside FillBuyOrder/FillSellOrder while
        // _bookMemoryLock is already held by the fill path.
        private readonly ConcurrentDictionary<string, DoyenBacktestBookTracker> _bookAtOpen =
            new ConcurrentDictionary<string, DoyenBacktestBookTracker>();

        private readonly Dictionary<string, List<CEBook>> _bookMemory =
            new Dictionary<string, List<CEBook>>();

        private readonly SemaphoreSlim _bookMemoryLock = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _tradeLock = new SemaphoreSlim(1, 1);

        public DoyenBacktest(
            SimulatedClient simulatedClient,
            BacktestExecutionMethod executionMethod,
            BacktestFillMethod fillMethod
        )
        {
            _simulatedClient = simulatedClient;
            _dataSocket = (SimulatedPublicWebSocket)simulatedClient.GetPublicWebsocket();
            _tradeSocket = (SimulatedAuthenticatedWebSocket)
                simulatedClient.GetAuthenticatedWebsocket();
            _tradeSocket.OrderUpdate += OnOrderUpdated;
            _executionMethod = executionMethod;
            _fillMethod = fillMethod;
        }

        private void OnOrderUpdated(CEOrder order)
        {
            if (order.OrderId == null || order.Symbol == null)
                return;

            if (order.Status == CEOrderStatus.Open || order.Status == CEOrderStatus.Opening)
            {
                if (!_bookAtOpen.ContainsKey(order.OrderId))
                {
                    // Avoid blocking here: if the book memory lock is held by the fill path,
                    // don't attempt to wait and instead skip creating the tracker. This
                    // prevents a deadlock when FillOrder fires OrderUpdate synchronously.
                    var entered = _bookMemoryLock.Wait(0);
                    if (!entered)
                        return;
                    try
                    {
                        var book = _bookMemory.TryGetValue(order.Symbol, out var symbolBooks)
                            ? symbolBooks
                                .Where(l => l.LastUpdate < order.TimeStamp)
                                .MinBy(b =>
                                    Math.Abs((order.TimeStamp - b.LastUpdate).TotalMilliseconds)
                                )
                            : null;
                        if (book != null)
                        {
                            var side =
                                order.Side == CEOrderSide.BuyOpen
                                    ? CEBookLevelSide.Bid
                                    : CEBookLevelSide.Ask;
                            _bookAtOpen.TryAdd(
                                order.OrderId,
                                new DoyenBacktestBookTracker(order, book, side, order.Price)
                            );
                        }
                    }
                    finally
                    {
                        _bookMemoryLock.Release();
                    }
                }
            }
            else if (
                order.Status == CEOrderStatus.Filled
                || order.Status == CEOrderStatus.Cancelled
            )
            {
                _bookAtOpen.TryRemove(order.OrderId, out _);
            }
        }

        public void PushOrderBookData(CEBook orderBook)
        {
            _bookMemoryLock.Wait();
            _dataSocket.PublishOrderBook(orderBook);
            try
            {
                if (_bookMemory.TryGetValue(orderBook.Symbol, out var symbolBooks))
                {
                    symbolBooks.Add(GetBookCopy(orderBook));
                    // Walk forward (oldest first) and prune entries older than 60 s relative
                    // to the incoming book's own timestamp, not DateTime.UtcNow.
                    for (int i = 0; i < symbolBooks.Count; i++)
                    {
                        if ((orderBook.LastUpdate - symbolBooks[i].LastUpdate).TotalSeconds > 60)
                        {
                            symbolBooks.RemoveAt(i);
                            i--;
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                else
                {
                    _bookMemory.TryAdd(
                        orderBook.Symbol,
                        new List<CEBook> { GetBookCopy(orderBook) }
                    );
                }

                // Advance position tracking for every open FIFO order on this symbol.
                foreach (var tracker in _bookAtOpen.Values)
                {
                    if (tracker.Order.Symbol == orderBook.Symbol)
                        tracker.UpdateSizeAhead(orderBook);
                }
            }
            finally
            {
                _bookMemoryLock.Release();
            }
        }

        private CEBook GetBookCopy(CEBook orderBook)
        {
            return new CEBook(orderBook.Exchange)
            {
                AllowZeroedLevels = orderBook.AllowZeroedLevels,
                Depth = orderBook.Depth,
                Exchange = orderBook.Exchange,
                IsSnapshotOnly = orderBook.IsSnapshotOnly,
                Subscribed = orderBook.Subscribed,
                // New lists so in-place Size mutations (bid.Size -= ...) don't corrupt stored books.
                Asks = orderBook.Asks?.ToList(),
                Bids = orderBook.Bids?.ToList(),
                Symbol = orderBook.Symbol,
                // Preserve the original timestamp; using UtcNow breaks all temporal MinBy lookups.
                LastUpdate = orderBook.LastUpdate,
            };
        }

        public async Task PushTradeData(CETrade trade)
        {
            await _tradeLock.WaitAsync();
            try
            {
                _tradeSocket.PublishTrade(trade);
                if (_executionMethod == BacktestExecutionMethod.TradeAllocation)
                {
                    await GetOrdersBySide(_buyOrders, _sellOrders);

                    TryFillBuyOrder(trade);
                    TryFillSellOrder(trade);
                }
            }
            finally
            {
                _tradeLock.Release();
            }
        }

        private void TryFillBuyOrder(CETrade trade)
        {
            var buyOrdersFillable = _buyOrders
                .Where(o => o.Price >= trade.Price)
                .OrderByDescending(t => t.Price)
                .ToList();
            if (buyOrdersFillable != null && buyOrdersFillable.Count > 0)
            {
                _bookMemoryLock.Wait();
                try
                {
                    CEBook? closestBookSource = _bookMemory.TryGetValue(
                        trade.Symbol,
                        out var symbolBooks
                    )
                        ? symbolBooks
                            .Where(l => l.LastUpdate < trade.Timestamp)
                            .MinBy(b =>
                                Math.Abs((trade.Timestamp - b.LastUpdate).TotalMilliseconds)
                            )
                        : null;
                    CEBook? closestBook =
                        closestBookSource != null ? GetBookCopy(closestBookSource) : null;
                    if (closestBook != null)
                    {
                        for (int i = 0; i < closestBook.Bids.Count; i++)
                        {
                            var bid = closestBook.Bids[i];
                            if (bid.Price >= trade.Price)
                            {
                                while (bid.Size > 0 && trade.Size > 0)
                                {
                                    CEOrder? currentBestOrder = buyOrdersFillable.FirstOrDefault();
                                    if (
                                        currentBestOrder == null
                                        || currentBestOrder.OrderId == null
                                    )
                                    {
                                        break;
                                    }
                                    decimal userFillSize = 0;
                                    switch (_executionMethod)
                                    {
                                        case BacktestExecutionMethod.TradeAllocation:
                                            switch (_fillMethod)
                                            {
                                                case BacktestFillMethod.FIFO:
                                                    if (
                                                        _bookAtOpen.TryGetValue(
                                                            currentBestOrder.OrderId,
                                                            out var tracker
                                                        )
                                                    )
                                                    {
                                                        userFillSize = Math.Max(
                                                            0,
                                                            Math.Min(
                                                                currentBestOrder.Size,
                                                                trade.Size - tracker.SizeAhead
                                                            )
                                                        );
                                                    }
                                                    break;
                                                case BacktestFillMethod.ProRata:
                                                    userFillSize = GetProRataSize(
                                                        trade.Size,
                                                        bid.Size,
                                                        currentBestOrder.Size
                                                    );
                                                    break;
                                            }
                                            break;
                                        case BacktestExecutionMethod.SlippageModel:
                                            break;
                                    }
                                    FillBuyOrder(userFillSize, trade, currentBestOrder, bid);
                                    if (currentBestOrder.Status == CEOrderStatus.Filled)
                                    {
                                        buyOrdersFillable.Remove(currentBestOrder);
                                    }
                                }
                            }
                        }
                    }
                }
                finally
                {
                    _bookMemoryLock.Release();
                }
            }
        }

        private void FillBuyOrder(
            decimal userFillSize,
            CETrade trade,
            CEOrder currentBestOrder,
            CEBookLevel bid
        )
        {
            var levelFillSize = Math.Min(trade.Size, bid.Size);
            bid.Size -= levelFillSize;
            // FillOrder(orderId, fillPrice, fillSize)
            _simulatedClient.FillOrder(currentBestOrder.OrderId, bid.Price, userFillSize);
            trade.Size -= levelFillSize;
        }

        private void TryFillSellOrder(CETrade trade)
        {
            var sellOrdersFillable = _sellOrders
                .Where(o => o.Price <= trade.Price)
                .OrderBy(t => t.Price)
                .ToList();
            if (sellOrdersFillable != null && sellOrdersFillable.Count > 0)
            {
                _bookMemoryLock.Wait();
                try
                {
                    CEBook? closestBookSource = _bookMemory.TryGetValue(
                        trade.Symbol,
                        out var symbolBooks
                    )
                        ? symbolBooks
                            .Where(l => l.LastUpdate < trade.Timestamp)
                            .MinBy(b =>
                                Math.Abs((trade.Timestamp - b.LastUpdate).TotalMilliseconds)
                            )
                        : null;
                    CEBook? closestBook =
                        closestBookSource != null ? GetBookCopy(closestBookSource) : null;
                    if (closestBook != null)
                    {
                        for (int i = 0; i < closestBook.Asks.Count; i++)
                        {
                            var ask = closestBook.Asks[i];
                            // Sell orders fill when the ask price is at or below the trade price.
                            if (ask.Price <= trade.Price)
                            {
                                while (ask.Size > 0 && trade.Size > 0)
                                {
                                    CEOrder? currentBestOrder = sellOrdersFillable.FirstOrDefault();
                                    if (
                                        currentBestOrder == null
                                        || currentBestOrder.OrderId == null
                                    )
                                    {
                                        break;
                                    }
                                    decimal userFillSize = 0;
                                    switch (_executionMethod)
                                    {
                                        case BacktestExecutionMethod.TradeAllocation:
                                            switch (_fillMethod)
                                            {
                                                case BacktestFillMethod.FIFO:
                                                    if (
                                                        _bookAtOpen.TryGetValue(
                                                            currentBestOrder.OrderId,
                                                            out var tracker
                                                        )
                                                    )
                                                    {
                                                        userFillSize = Math.Max(
                                                            0,
                                                            Math.Min(
                                                                currentBestOrder.Size,
                                                                trade.Size - tracker.SizeAhead
                                                            )
                                                        );
                                                    }
                                                    break;
                                                case BacktestFillMethod.ProRata:
                                                    userFillSize = GetProRataSize(
                                                        trade.Size,
                                                        ask.Size,
                                                        currentBestOrder.Size
                                                    );
                                                    break;
                                            }
                                            break;
                                        case BacktestExecutionMethod.SlippageModel:
                                            break;
                                    }
                                    FillSellOrder(userFillSize, trade, currentBestOrder, ask);
                                    if (currentBestOrder.Status == CEOrderStatus.Filled)
                                    {
                                        sellOrdersFillable.Remove(currentBestOrder);
                                    }
                                }
                            }
                        }
                    }
                }
                finally
                {
                    _bookMemoryLock.Release();
                }
            }
        }

        private void FillSellOrder(
            decimal userFillSize,
            CETrade trade,
            CEOrder currentBestOrder,
            CEBookLevel ask
        )
        {
            var levelFillSize = Math.Min(trade.Size, ask.Size);
            ask.Size -= levelFillSize;
            // FillOrder(orderId, fillPrice, fillSize)
            _simulatedClient.FillOrder(currentBestOrder.OrderId, ask.Price, userFillSize);
            trade.Size -= levelFillSize;
        }

        private static decimal GetProRataSize(
            decimal tradeSize,
            decimal bookLevelSize,
            decimal orderSize
        )
        {
            return bookLevelSize > 0 ? orderSize / bookLevelSize * tradeSize : 0;
        }

        private async Task GetOrdersBySide(List<CEOrder> buyOrders, List<CEOrder> sellOrders)
        {
            var orders = await _simulatedClient.GetOpenOrdersAsync();
            buyOrders.Clear();
            sellOrders.Clear();
            buyOrders.AddRange(orders.Where(o => o.Side == CEOrderSide.BuyOpen));
            sellOrders.AddRange(orders.Where(o => o.Side == CEOrderSide.SellClose));
        }

        public void PushCandlestickData(CECandlestick candlestick)
        {
            _dataSocket.PublishCandlestick(candlestick);
        }
    }
}
