/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using Avalonia.Input;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;
using System.Collections.Generic;
using System.Threading;

namespace CrossExchange.Doyen.Views 
{
    public partial class AlgorithmListView : GridFilterUserControl
    {
        private AlgorithmListViewModel? _viewModel;
        private SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        private Dictionary<DoyenAlgorithm, DataGridRow> _rowCache = new Dictionary<DoyenAlgorithm, DataGridRow>();

        public AlgorithmListView()
        {
            InitializeComponent();
            grid_Algorithms.LoadingRow += Grid_Algorithms_LoadingRow;
            grid_Algorithms.DoubleTapped += Grid_Algorithms_DoubleTapped;
            grid_Algorithms.SelectionChanged += Grid_Algorithms_SelectionChanged;
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (DataContext is AlgorithmListViewModel viewModel)
            {
                _viewModel = viewModel;
                _viewModel.AlgorithmUpdated += _viewModel_AlgorithmUpdated;
                DataGrids.Add(grid_Algorithms);
            }
            else
            {
                throw new System.Exception("AlgorithmListView must have a AlgorithmListViewModel as its DataContext.");
            }
        }

        private void _viewModel_AlgorithmUpdated(DoyenAlgorithm algorithm)
        {
            _lock.Wait();
            try
            {
                if(_rowCache.TryGetValue(algorithm, out DataGridRow? row))
                {
                    SetColorByState(algorithm, row);
                }
            }
            finally
            {
                _lock.Release();
            }
        }

        private void SetupContextMenu(DoyenAlgorithm algo)
        {
            if (grid_Algorithms.ContextMenu == null)
            {
                grid_Algorithms.ContextMenu = new ContextMenu();
            }
            else
            {

                grid_Algorithms.ContextMenu.Opened -= ContextMenu_Opened;
            }
            grid_Algorithms.ContextMenu.Opened += ContextMenu_Opened;
            grid_Algorithms.ContextMenu.Items.Clear();
            switch (algo.State)
            {
                case AlgoState.None:
                case AlgoState.Initialized:
                    grid_Algorithms.ContextMenu.Items.Add(new MenuItem
                    {
                        Header = "Start",
                        Name = "StartMenuItem"
                    });
                    grid_Algorithms.ContextMenu.Items.Add(new MenuItem
                    {
                        Header = "Settings",
                        Name = "SettingsMenuItem"
                    });
                    grid_Algorithms.ContextMenu.Items.Add(new MenuItem
                    {
                        Header = "Stop",
                        Name = "StopMenuItem"
                    });
                    break;
                case AlgoState.Running:
                    grid_Algorithms.ContextMenu.Items.Add(new MenuItem
                    {
                        Header = "Pause",
                        Name = "PauseMenuItem"
                    });
                    break;
                case AlgoState.Paused:
                    grid_Algorithms.ContextMenu.Items.Add(new MenuItem
                    {
                        Header = "Resume",
                        Name = "PauseMenuItem"
                    });
                    grid_Algorithms.ContextMenu.Items.Add(new MenuItem
                    {
                        Header = "Stop",
                        Name = "StopMenuItem"
                    });
                    break;
                case AlgoState.Stopped:
                    grid_Algorithms.ContextMenu.Items.Add(new MenuItem
                    {
                        Header = "Delete",
                        Name = "DeleteMenuItem"
                    });
                    break;
            }
            UpdateContextMenuCommands();
        }

        private void ContextMenu_Opened(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (grid_Algorithms.SelectedItem is DoyenAlgorithm selectedAlgorithm)
            {
                SetupContextMenu(selectedAlgorithm);
            }
        }

        private void UpdateContextMenuCommands()
        {
            if (_viewModel == null || grid_Algorithms.ContextMenu == null) return;

            foreach (var item in grid_Algorithms.ContextMenu.Items)
            {
                if (item is MenuItem menuItem)
                {
                    switch (menuItem.Name)
                    {
                        case "StartMenuItem":
                            menuItem.Command = _viewModel.StartAlgorithmCommand;
                            break;
                        case "PauseMenuItem":
                            menuItem.Command = _viewModel.PauseAlgorithmCommand;
                            break;
                        case "StopMenuItem":
                            menuItem.Command = _viewModel.StopAlgorithmCommand;
                            break;
                        case "SettingsMenuItem":
                            menuItem.Command = _viewModel.OpenSettingsCommand;
                            break;
                        case "DeleteMenuItem":
                            menuItem.Command = _viewModel.DeleteAlgorithmCommand;
                            break;
                    }
                }
            }
        }

        private void Grid_Algorithms_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (_viewModel == null) return;

            if (grid_Algorithms.SelectedItem is DoyenAlgorithm selectedAlgorithm)
            {
                SetupContextMenu(selectedAlgorithm);
                _viewModel.OnAlgorithmRowClicked(selectedAlgorithm);
            }
        }

        private void Grid_Algorithms_DoubleTapped(object? sender, TappedEventArgs e)
        {
            if (_viewModel?.SelectedAlgorithm != null)
            {
                // Double-click opens settings
                _viewModel.OpenSettingsCommand.Execute(_viewModel.SelectedAlgorithm);
            }
        }

        private void Grid_Algorithms_LoadingRow(object? sender, DataGridRowEventArgs e)
        {
            _lock.Wait();
            try
            {
                if (e.Row.DataContext is DoyenAlgorithm algorithm)
                {
                    _rowCache.Add(algorithm, e.Row);
                    SetColorByState(algorithm, e.Row);
                }
            }
            finally
            {
                _lock.Release();
            }
        }

        private void SetColorByState(DoyenAlgorithm algorithm, DataGridRow row)
        {
            switch (algorithm.State)
            {
                case AlgoState.None:
                    row.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.White);
                    break;
                case AlgoState.Initialized:
                    row.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.Gray);
                    break;
                case AlgoState.Running:
                    row.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.Green);
                    break;
                case AlgoState.Paused:
                    row.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.Yellow);
                    break;
                case AlgoState.Stopped:
                    row.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.Red);
                    break;
            }
        }
    }
}