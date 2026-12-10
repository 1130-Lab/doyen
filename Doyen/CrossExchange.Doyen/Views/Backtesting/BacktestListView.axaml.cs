using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views;

public partial class BacktestListView : UserControl
{
    private BacktestListViewModel? _viewModel;

    public BacktestListView()
    {
        InitializeComponent();
        grid_Backtests.LoadingRow         += Grid_Backtests_LoadingRow;
        grid_Backtests.SelectionChanged   += Grid_Backtests_SelectionChanged;
        grid_Backtests.DoubleTapped       += Grid_Backtests_DoubleTapped;
    }

    protected override void OnDataContextChanged(System.EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_viewModel != null)
        {
            _viewModel.BacktestUpdated         -= OnBacktestUpdated;
            _viewModel.PropertyChanged         -= OnViewModelPropertyChanged;
        }

        _viewModel = DataContext as BacktestListViewModel;

        if (_viewModel != null)
        {
            _viewModel.BacktestUpdated         += OnBacktestUpdated;
            _viewModel.PropertyChanged         += OnViewModelPropertyChanged;
        }
    }

    // Keep the DataGrid's selected row in sync when the VM sets SelectedBacktest
    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(BacktestListViewModel.SelectedBacktest)) return;
        var entry = _viewModel?.SelectedBacktest;
        if (entry != null && grid_Backtests.SelectedItem != entry)
            grid_Backtests.SelectedItem = entry;
    }

    private void OnBacktestUpdated(BacktestEntry entry)
    {
        if (Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
            RefreshRowColor(entry);
        else
            Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => RefreshRowColor(entry));
    }

    private void Grid_Backtests_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_viewModel == null) return;
        if (grid_Backtests.SelectedItem is BacktestEntry entry)
        {
            SetupContextMenu(entry);
            _viewModel.OnBacktestRowClicked(entry);
        }
    }

    private void Grid_Backtests_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (_viewModel?.SelectedBacktest is { } entry && entry.State == BacktestRunState.Configuring)
            _viewModel.RunBacktestCommand.Execute(entry);
    }

    private void Grid_Backtests_LoadingRow(object? sender, DataGridRowEventArgs e)
    {
        if (e.Row.DataContext is BacktestEntry entry)
            SetRowColor(entry, e.Row);
    }

    private void RefreshRowColor(BacktestEntry entry)
    {
        foreach (var item in grid_Backtests.ItemsSource)
        {
            if (item == entry)
            {
                var row = item as DataGridRow;
                if (row != null)
                    SetRowColor(entry, row);
                break;
            }
        }
    }

    private static void SetRowColor(BacktestEntry entry, DataGridRow row)
    {
        row.Foreground = entry.State switch
        {
            BacktestRunState.Configuring => new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.White),
            BacktestRunState.Running     => new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.DodgerBlue),
            BacktestRunState.Completed   => new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.LimeGreen),
            BacktestRunState.Failed      => new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.OrangeRed),
            _                            => new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.White),
        };
    }

    private void SetupContextMenu(BacktestEntry entry)
    {
        if (_viewModel == null) return;
        grid_Backtests.ContextMenu ??= new ContextMenu();
        grid_Backtests.ContextMenu.Items.Clear();

        switch (entry.State)
        {
            case BacktestRunState.Configuring:
            case BacktestRunState.Completed:
            case BacktestRunState.Failed:
                grid_Backtests.ContextMenu.Items.Add(new MenuItem
                {
                    Header = "Run",
                    Command = _viewModel.RunBacktestCommand,
                    CommandParameter = entry,
                });
                break;
            case BacktestRunState.Running:
                grid_Backtests.ContextMenu.Items.Add(new MenuItem
                {
                    Header = "Stop",
                    Command = _viewModel.StopBacktestCommand,
                    CommandParameter = entry,
                });
                break;
        }

        grid_Backtests.ContextMenu.Items.Add(new MenuItem
        {
            Header = "Delete",
            Command = _viewModel.DeleteBacktestCommand,
            CommandParameter = entry,
        });
    }
}