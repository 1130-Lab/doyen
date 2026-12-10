using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels.Utility;
using CrossExchange.Models.Enums;
using Doyen.Backtester;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace CrossExchange.Doyen.ViewModels
{
    public partial class BacktestStatusViewModel : FontScalableViewModel
    {
        private BacktestEntry? _entry;
        private BacktestListViewModel? _listViewModel;

        // ── read-only identity ──────────────────────────────────────────
        [ObservableProperty] private string _backtestId = string.Empty;

        // ── editable configuration (two-way through to BacktestEntry) ───
        public string BacktestName
        {
            get => _entry?.Name ?? string.Empty;
            set { if (_entry != null) _entry.Name = value; OnPropertyChanged(); }
        }

        public string Exchange
        {
            get => _entry?.Exchange ?? string.Empty;
            set
            {
                if (_entry == null || _entry.Exchange == value) return;
                _entry.Exchange = value;
                OnPropertyChanged();
                LoadSymbolsForExchange(value);
            }
        }

        public string Symbol
        {
            get => _entry?.Symbol ?? string.Empty;
            set { if (_entry != null) _entry.Symbol = value; OnPropertyChanged(); }
        }

        public decimal StartingBalance
        {
            get => _entry?.StartingBalance ?? 10_000m;
            set { if (_entry != null) _entry.StartingBalance = value; OnPropertyChanged(); }
        }

        public BacktestExecutionMethod ExecutionMethod
        {
            get => _entry?.ExecutionMethod ?? BacktestExecutionMethod.TradeAllocation;
            set { if (_entry != null) _entry.ExecutionMethod = value; OnPropertyChanged(); }
        }

        public BacktestFillMethod FillMethod
        {
            get => _entry?.FillMethod ?? BacktestFillMethod.FIFO;
            set { if (_entry != null) _entry.FillMethod = value; OnPropertyChanged(); }
        }

        // ── live state ──────────────────────────────────────────────────
        [ObservableProperty] private BacktestRunState _state = BacktestRunState.Configuring;
        [ObservableProperty] private int _progress;
        [ObservableProperty] private string? _errorMessage;

        // ── results ─────────────────────────────────────────────────────
        [ObservableProperty] private decimal _endingBalance;
        [ObservableProperty] private decimal _profitLoss;
        [ObservableProperty] private decimal _profitLossPercentage;
        [ObservableProperty] private int _totalTrades;
        [ObservableProperty] private int _winningTrades;
        [ObservableProperty] private int _losingTrades;
        [ObservableProperty] private decimal _averageReturn;
        [ObservableProperty] private decimal _maxReturn;
        [ObservableProperty] private decimal _minReturn;
        [ObservableProperty] private decimal _sharpeRatio;
        [ObservableProperty] private decimal _sortinoRatio;
        [ObservableProperty] private decimal _maxDrawdown;

        // ── picker sources ───────────────────────────────────────────────
        [ObservableProperty] private ObservableCollection<string> _availableExchanges = new();
        [ObservableProperty] private ObservableCollection<string> _availableSymbols = new();

        public ObservableCollection<BacktestExecutionMethod> ExecutionMethods { get; } =
            new(Enum.GetValues<BacktestExecutionMethod>().Where(v => v != BacktestExecutionMethod.None));

        public ObservableCollection<BacktestFillMethod> FillMethods { get; } =
            new(Enum.GetValues<BacktestFillMethod>().Where(v => v != BacktestFillMethod.None));

        // ── visibility helpers ───────────────────────────────────────────
        public bool IsConfiguring => State == BacktestRunState.Configuring;
        public bool IsRunning     => State == BacktestRunState.Running;
        public bool HasResults    => State == BacktestRunState.Completed || State == BacktestRunState.Failed;
        public bool HasEntry      => _entry != null;

        // ── commands ─────────────────────────────────────────────────────
        [RelayCommand]
        private void Run()  => _listViewModel?.RunBacktestCommand.Execute(_entry);

        [RelayCommand]
        private void Stop() => _listViewModel?.StopBacktestCommand.Execute(_entry);

        // ── constructors ─────────────────────────────────────────────────
        public BacktestStatusViewModel() { }

        public BacktestStatusViewModel(BacktestEntry entry, BacktestListViewModel listViewModel)
        {
            _listViewModel = listViewModel;
            // Mirror the shared exchange list from the list VM
            AvailableExchanges = listViewModel.AvailableExchanges;
            AttachEntry(entry);
        }

        // ── public API ───────────────────────────────────────────────────
        public void UpdateFromEntry(BacktestEntry entry)
        {
            if (_entry != entry)
                AttachEntry(entry);

            State        = entry.State;
            Progress     = entry.Progress;
            ErrorMessage = entry.ErrorMessage;

            // Notify all pass-through properties so the UI refreshes
            OnPropertyChanged(nameof(BacktestName));
            OnPropertyChanged(nameof(Exchange));
            OnPropertyChanged(nameof(Symbol));
            OnPropertyChanged(nameof(StartingBalance));
            OnPropertyChanged(nameof(ExecutionMethod));
            OnPropertyChanged(nameof(FillMethod));

            var bt = entry.Backtest;
            if (bt != null)
            {
                EndingBalance        = bt.EndingBalance;
                ProfitLoss           = bt.ProfitLoss;
                ProfitLossPercentage = bt.ProfitLossPercentage;
                TotalTrades          = bt.TotalTrades;
                WinningTrades        = bt.WinningTrades;
                LosingTrades         = bt.LosingTrades;
                AverageReturn        = bt.AverageReturn;
                MaxReturn            = bt.MaxReturn;
                MinReturn            = bt.MinReturn;
                SharpeRatio          = bt.SharpeRatio;
                SortinoRatio         = bt.SortinoRatio;
                MaxDrawdown          = bt.MaxDrawdown;
            }
            else
            {
                EndingBalance = entry.StartingBalance;
                ProfitLoss = ProfitLossPercentage = 0;
                TotalTrades = WinningTrades = LosingTrades = 0;
                AverageReturn = MaxReturn = MinReturn = 0;
                SharpeRatio = SortinoRatio = MaxDrawdown = 0;
            }
        }

        // ── private helpers ──────────────────────────────────────────────
        private void AttachEntry(BacktestEntry entry)
        {
            _entry = entry;
            BacktestId = entry.Id;
            OnPropertyChanged(nameof(HasEntry));
            // Load symbols for whatever exchange this entry already has
            if (!string.IsNullOrEmpty(entry.Exchange))
                LoadSymbolsForExchange(entry.Exchange);
        }

        private void LoadSymbolsForExchange(string exchangeName)
        {
            AvailableSymbols.Clear();
            if (string.IsNullOrEmpty(exchangeName)) return;
            if (!Enum.TryParse<CEExchangeType>(exchangeName, out var exchangeType)) return;
            if (!AccountsController.Instance.DoyenExchangesByType.TryGetValue(exchangeType, out var exchange)) return;

            foreach (var symbol in exchange.SymbolQuotesTable.Keys.OrderBy(s => s))
                AvailableSymbols.Add(symbol);

            // Keep the entry's symbol if it exists in the new list, otherwise default to first
            if (_entry != null && !AvailableSymbols.Contains(_entry.Symbol) && AvailableSymbols.Count > 0)
            {
                _entry.Symbol = AvailableSymbols[0];
                OnPropertyChanged(nameof(Symbol));
            }
        }

        partial void OnStateChanged(BacktestRunState value)
        {
            OnPropertyChanged(nameof(IsConfiguring));
            OnPropertyChanged(nameof(IsRunning));
            OnPropertyChanged(nameof(HasResults));
        }
    }
}
