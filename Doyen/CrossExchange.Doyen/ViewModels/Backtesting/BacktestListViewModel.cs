using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Crypto.Exchange;
using CrossExchange.Doyen.Backtesting;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Doyen.Backtester;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CrossExchange.Doyen.ViewModels
{
    public enum BacktestRunState
    {
        Configuring,
        Running,
        Completed,
        Failed,
    }

    public enum BacktestDataSource
    {
        LiveExchange,
        HistoricalJson,
    }

    public partial class BacktestEntry : FontScalableViewModel
    {
        [ObservableProperty]
        private string _id = Guid.NewGuid().ToString()[..8];

        [ObservableProperty]
        private string _name = "New Backtest";

        [ObservableProperty]
        private string _symbol = string.Empty;

        [ObservableProperty]
        private string _exchange = string.Empty;

        [ObservableProperty]
        private BacktestRunState _state = BacktestRunState.Configuring;

        [ObservableProperty]
        private decimal _startingBalance = 10_000m;

        [ObservableProperty]
        private BacktestExecutionMethod _executionMethod = BacktestExecutionMethod.TradeAllocation;

        [ObservableProperty]
        private BacktestFillMethod _fillMethod = BacktestFillMethod.FIFO;

        [ObservableProperty]
        private int _progress = 0;

        [ObservableProperty]
        private string? _errorMessage;

        [ObservableProperty]
        private string _algorithmScript = string.Empty;

        [ObservableProperty]
        private BacktestDataSource _dataSource = BacktestDataSource.LiveExchange;

        [ObservableProperty]
        private string _historicalDataPath = string.Empty;

        public SimulatedClientConfiguration SimulatedClientConfiguration { get; set; } = new SimulatedClientConfiguration();

        public DoyenBacktest? Backtest { get; set; }
        public CancellationTokenSource? CancellationTokenSource { get; set; }
    }

    public partial class BacktestListViewModel : FontScalableViewModel
    {
        public delegate void BacktestSelectedEventHandler(BacktestEntry entry);
        public event BacktestSelectedEventHandler? BacktestSelected;

        public delegate void BacktestUpdatedEventHandler(BacktestEntry entry);
        public event BacktestUpdatedEventHandler? BacktestUpdated;

        public delegate void BacktestDeletedEventHandler(BacktestEntry entry);
        public event BacktestDeletedEventHandler? BacktestDeleted;

        [ObservableProperty]
        private ObservableCollection<BacktestEntry> _backtests = new ObservableCollection<BacktestEntry>();

        [ObservableProperty]
        private ObservableCollection<string> _availableExchanges = new ObservableCollection<string>();

        [ObservableProperty]
        private ObservableCollection<string> _availableSymbols = new ObservableCollection<string>();

        [ObservableProperty]
        private ObservableCollection<string> _availableAlgorithmScripts = new ObservableCollection<string>();

        [ObservableProperty]
        private BacktestEntry? _selectedBacktest;

        [ObservableProperty]
        private string _selectedExchange = string.Empty;

        [ObservableProperty]
        private string _selectedSymbol = string.Empty;

        public ObservableCollection<BacktestExecutionMethod> ExecutionMethods { get; } =
            new ObservableCollection<BacktestExecutionMethod>(
                Enum.GetValues<BacktestExecutionMethod>().Where(v => v != BacktestExecutionMethod.None));

        public ObservableCollection<BacktestFillMethod> FillMethods { get; } =
            new ObservableCollection<BacktestFillMethod>(
                Enum.GetValues<BacktestFillMethod>().Where(v => v != BacktestFillMethod.None));

        public void LoadExchanges()
        {
            AvailableExchanges.Clear();
            foreach (var exchange in AccountsController.Instance.DoyenExchangesByType.Keys)
            {
                AvailableExchanges.Add(exchange.ToString());
            }
            if (AvailableExchanges.Count > 0)
            {
                SelectedExchange = AvailableExchanges[0];
                LoadSymbolsForExchange(SelectedExchange);
            }
            LoadAlgorithmScripts();
        }

        private void LoadAlgorithmScripts()
        {
            AvailableAlgorithmScripts.Clear();
            AvailableAlgorithmScripts.Add(string.Empty);
            if (System.IO.Directory.Exists(Paths.Algorithms))
            {
                foreach (var file in System.IO.Directory.GetFiles(Paths.Algorithms, "*.py"))
                {
                    string scriptName = System.IO.Path.GetFileNameWithoutExtension(file);
                    if (!AvailableAlgorithmScripts.Contains(scriptName))
                        AvailableAlgorithmScripts.Add(scriptName);
                }
            }
        }

        partial void OnSelectedExchangeChanged(string value)
        {
            LoadSymbolsForExchange(value);
        }

        private void LoadSymbolsForExchange(string exchangeName)
        {
            AvailableSymbols.Clear();
            if (string.IsNullOrEmpty(exchangeName)) return;
            if (!Enum.TryParse<CEExchangeType>(exchangeName, out var exchangeType)) return;
            if (!AccountsController.Instance.DoyenExchangesByType.TryGetValue(exchangeType, out var exchange)) return;

            foreach (var symbol in exchange.SymbolQuotesTable.Keys.OrderBy(s => s))
            {
                AvailableSymbols.Add(symbol);
            }
            if (AvailableSymbols.Count > 0)
            {
                SelectedSymbol = AvailableSymbols[0];
            }
        }

        internal void OnBacktestRowClicked(BacktestEntry entry)
        {
            SelectedBacktest = entry;
            BacktestSelected?.Invoke(entry);
        }

        [RelayCommand]
        private void AddBacktest()
        {
            var entry = new BacktestEntry
            {
                Exchange = SelectedExchange,
                Symbol = SelectedSymbol,
                Name = string.IsNullOrEmpty(SelectedSymbol)
                    ? "New Backtest"
                    : $"{SelectedSymbol} Backtest",
            };
            Backtests.Add(entry);
            SelectedBacktest = entry;
            BacktestUpdated?.Invoke(entry);
            // Also fire Selected so the manager panel switches immediately
            BacktestSelected?.Invoke(entry);
        }

        [RelayCommand]
        private async Task RunBacktest(BacktestEntry? entry = null)
        {
            var target = entry ?? SelectedBacktest;
            if (target == null || target.State == BacktestRunState.Running) return;

            if (string.IsNullOrEmpty(target.Exchange) || string.IsNullOrEmpty(target.Symbol))
            {
                NotificationController.Instance.Show("Error",
                    "Please select an exchange and symbol before running a backtest.",
                    Avalonia.Controls.Notifications.NotificationType.Warning);
                return;
            }

            if (!Enum.TryParse<CEExchangeType>(target.Exchange, out var exchangeType) ||
                !AccountsController.Instance.DoyenExchangesByType.TryGetValue(exchangeType, out var doyenExchange))
            {
                NotificationController.Instance.Show("Error",
                    $"Exchange '{target.Exchange}' is not connected.",
                    Avalonia.Controls.Notifications.NotificationType.Error);
                return;
            }

            try
            {
                target.CancellationTokenSource?.Cancel();
                target.CancellationTokenSource = new CancellationTokenSource();
                var cts = target.CancellationTokenSource;

                var simulatedClient = new SimulatedClient(target.SimulatedClientConfiguration);
                var backtest = new DoyenBacktest(simulatedClient, target.ExecutionMethod, target.FillMethod);
                backtest.StartingBalance = target.StartingBalance;
                backtest.EndingBalance = target.StartingBalance;

                target.Backtest = backtest;
                target.State = BacktestRunState.Running;
                target.Progress = 0;
                target.ErrorMessage = null;

                BacktestUpdated?.Invoke(target);

                NotificationController.Instance.Show("Backtest",
                    $"Starting backtest for {target.Symbol} on {target.Exchange}...",
                    Avalonia.Controls.Notifications.NotificationType.Information);

                await Task.Run(async () =>
                {
                    try
                    {
                        if (target.DataSource == BacktestDataSource.HistoricalJson &&
                            !string.IsNullOrEmpty(target.HistoricalDataPath) &&
                            System.IO.File.Exists(target.HistoricalDataPath))
                        {
                            await RunFromHistoricalJson(target, backtest, cts);
                        }
                        else
                        {
                            await RunFromLiveExchange(target, backtest, doyenExchange, cts);
                        }

                        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            target.State = BacktestRunState.Completed;
                            target.Progress = 100;
                            BacktestUpdated?.Invoke(target);
                        });

                        NotificationController.Instance.Show("Backtest",
                            $"Backtest completed. P&L: {backtest.ProfitLoss:+0.##;-0.##;0} ({backtest.ProfitLossPercentage:+0.##;-0.##;0}%)",
                            Avalonia.Controls.Notifications.NotificationType.Success);
                    }
                    catch (OperationCanceledException)
                    {
                        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            target.State = BacktestRunState.Configuring;
                            target.Progress = 0;
                            BacktestUpdated?.Invoke(target);
                        });
                    }
                    catch (Exception ex)
                    {
                        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            target.State = BacktestRunState.Failed;
                            target.ErrorMessage = ex.Message;
                            BacktestUpdated?.Invoke(target);
                        });

                        NotificationController.Instance.Show("Backtest Error",
                            $"Backtest failed: {ex.Message}",
                            Avalonia.Controls.Notifications.NotificationType.Error);
                    }
                }, cts.Token);
            }
            catch (Exception ex)
            {
                NotificationController.Instance.Show("Error",
                    $"Failed to start backtest: {ex.Message}",
                    Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }

        private async Task RunFromLiveExchange(BacktestEntry target, DoyenBacktest backtest, DoyenExchange doyenExchange, CancellationTokenSource cts)
        {
            var candles = await doyenExchange.GetHistoricalCandlesticksListAsync(target.Symbol, 60);
            var trades = await GetHistoricalTradesForBacktest(doyenExchange, target.Symbol);

            int total = Math.Max(1, candles.Count + trades.Count);
            int processed = 0;

            foreach (var candle in candles.OrderBy(c => c.StartTime))
            {
                cts.Token.ThrowIfCancellationRequested();
                backtest.PushCandlestickData(candle);
                processed++;
                int pct = (int)((double)processed / total * 100);
                if (pct != target.Progress)
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => target.Progress = pct);
            }

            foreach (var trade in trades.OrderBy(t => t.Timestamp))
            {
                cts.Token.ThrowIfCancellationRequested();
                await backtest.PushTradeData(new CETrade
                {
                    Symbol = trade.Symbol ?? string.Empty,
                    Price = trade.Price,
                    Size = trade.Size,
                    Timestamp = new DateTimeOffset(trade.Timestamp),
                    Side = string.Equals(trade.Side, "Buy", StringComparison.OrdinalIgnoreCase)
                        ? CETradeSide.Buy
                        : CETradeSide.Sell,
                });
                processed++;
                int pct = (int)((double)processed / total * 100);
                if (pct != target.Progress)
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => target.Progress = pct);
            }
        }

        private async Task RunFromHistoricalJson(BacktestEntry target, DoyenBacktest backtest, CancellationTokenSource cts)
        {
            var dataset = await HistoricalDataLoader.LoadAsync(target.HistoricalDataPath);

            int total = Math.Max(1, dataset.Candles.Count + dataset.Trades.Count + dataset.Books.Count);
            int processed = 0;

            foreach (var candle in dataset.Candles.OrderBy(c => c.StartTime))
            {
                cts.Token.ThrowIfCancellationRequested();
                backtest.PushCandlestickData(candle);
                processed++;
                int pct = (int)((double)processed / total * 100);
                if (pct != target.Progress)
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => target.Progress = pct);
            }

            foreach (var trade in dataset.Trades.OrderBy(t => t.Timestamp))
            {
                cts.Token.ThrowIfCancellationRequested();
                await backtest.PushTradeData(trade);
                processed++;
                int pct = (int)((double)processed / total * 100);
                if (pct != target.Progress)
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => target.Progress = pct);
            }

            foreach (var book in dataset.Books.OrderBy(b => b.LastUpdate))
            {
                cts.Token.ThrowIfCancellationRequested();
                backtest.PushOrderBookData(book);
                processed++;
                int pct = (int)((double)processed / total * 100);
                if (pct != target.Progress)
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => target.Progress = pct);
            }
        }

        [RelayCommand]
        private void StopBacktest(BacktestEntry? entry = null)
        {
            var target = entry ?? SelectedBacktest;
            if (target == null || target.State != BacktestRunState.Running) return;

            target.CancellationTokenSource?.Cancel();

            NotificationController.Instance.Show("Backtest",
                $"Cancelling backtest for {target.Symbol}...",
                Avalonia.Controls.Notifications.NotificationType.Warning);
        }

        [RelayCommand]
        private void DeleteBacktest(BacktestEntry? entry = null)
        {
            var target = entry ?? SelectedBacktest;
            if (target == null) return;

            if (target.State == BacktestRunState.Running)
                StopBacktest(target);

            Backtests.Remove(target);
            SelectedBacktest = Backtests.FirstOrDefault();
            BacktestDeleted?.Invoke(target);
        }

        private async Task<System.Collections.Generic.List<DoyenTrade>> GetHistoricalTradesForBacktest(
            DoyenExchange exchange, string symbol)
        {
            await exchange.GetHistoricalTrades(symbol);
            return exchange.Trades
                .Where(t => t.Symbol == symbol)
                .ToList();
        }
    }
}
