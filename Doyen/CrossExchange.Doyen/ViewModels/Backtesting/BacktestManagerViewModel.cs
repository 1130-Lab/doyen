using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.ViewModels.Backtesting;
using CrossExchange.Doyen.ViewModels.Utility;
using Doyen.Backtester;
using System.Collections.Generic;

namespace CrossExchange.Doyen.ViewModels
{
    public partial class BacktestManagerViewModel : FontScalableViewModel
    {
        public delegate void BacktestSelectedEventHandler(BacktestManagerViewModel sender, DoyenBacktest backtest);
        public event BacktestSelectedEventHandler? BacktestSelected;

        [ObservableProperty]
        private BacktestListViewModel _backtestListViewModel;

        [ObservableProperty]
        private BacktestStatusViewModel _selectedBacktestStatusViewModel;

        [ObservableProperty]
        private BacktestConfigurationViewModel _selectedBacktestConfigurationViewModel;

        private readonly Dictionary<string, BacktestStatusViewModel> _backtestStatusViewModels = new();
        private readonly Dictionary<string, BacktestConfigurationViewModel> _backtestConfigViewModels = new();

        public BacktestManagerViewModel()
        {
            _backtestListViewModel = new BacktestListViewModel();
            _selectedBacktestStatusViewModel = new BacktestStatusViewModel();
            _selectedBacktestConfigurationViewModel = new BacktestConfigurationViewModel();

            _backtestListViewModel.BacktestUpdated  += OnBacktestUpdated;
            _backtestListViewModel.BacktestSelected += OnBacktestSelected;
            _backtestListViewModel.BacktestDeleted  += OnBacktestDeleted;

            _backtestListViewModel.LoadExchanges();
        }

        private void OnBacktestUpdated(BacktestEntry entry)
        {
            if (_backtestStatusViewModels.TryGetValue(entry.Id, out var statusVm))
            {
                statusVm.UpdateFromEntry(entry);
            }
            else
            {
                statusVm = new BacktestStatusViewModel(entry, BacktestListViewModel);
                _backtestStatusViewModels[entry.Id] = statusVm;
            }
            SelectedBacktestStatusViewModel = statusVm;

            if (!_backtestConfigViewModels.TryGetValue(entry.Id, out var configVm))
            {
                configVm = new BacktestConfigurationViewModel(entry, BacktestListViewModel);
                _backtestConfigViewModels[entry.Id] = configVm;
            }
            else
            {
                configVm.UpdateFromEntry(entry);
            }
            SelectedBacktestConfigurationViewModel = configVm;

            if (entry.Backtest != null)
                BacktestSelected?.Invoke(this, entry.Backtest);
        }

        private void OnBacktestSelected(BacktestEntry entry)
        {
            if (!_backtestStatusViewModels.TryGetValue(entry.Id, out var statusVm))
            {
                statusVm = new BacktestStatusViewModel(entry, BacktestListViewModel);
                _backtestStatusViewModels[entry.Id] = statusVm;
            }
            SelectedBacktestStatusViewModel = statusVm;

            if (!_backtestConfigViewModels.TryGetValue(entry.Id, out var configVm))
            {
                configVm = new BacktestConfigurationViewModel(entry, BacktestListViewModel);
                _backtestConfigViewModels[entry.Id] = configVm;
            }
            SelectedBacktestConfigurationViewModel = configVm;

            if (entry.Backtest != null)
                BacktestSelected?.Invoke(this, entry.Backtest);
        }

        private void OnBacktestDeleted(BacktestEntry entry)
        {
            _backtestStatusViewModels.Remove(entry.Id);
            _backtestConfigViewModels.Remove(entry.Id);

            if (BacktestListViewModel.SelectedBacktest is { } next)
                OnBacktestSelected(next);
            else
            {
                SelectedBacktestStatusViewModel = new BacktestStatusViewModel();
                SelectedBacktestConfigurationViewModel = new BacktestConfigurationViewModel();
            }
        }
    }
}

