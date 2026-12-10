/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;
using System;
using System.Collections.Generic;

namespace CrossExchange.Doyen.Views
{
    public partial class ActiveIndicatorsView : UserControl, IDoyenSingleInstanceView, IDisposable
    {
        private ActiveIndicatorsViewModel? _viewModel => DataContext as ActiveIndicatorsViewModel;

        public Action<IDoyenSingleInstanceView>? OnDeletedEvent { get; set; }

        public string? InstanceKey { get; private set; }

        public bool RequireGetKey => true;

        private Dictionary<string, Button> _indicatorButtons = new Dictionary<string, Button>();

        public ActiveIndicatorsView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (_viewModel == null)
            {
                throw new InvalidOperationException("ActiveIndicatorsViewModel is not set as DataContext.");
            }
            _viewModel.IndicatorAdded += _viewModel_IndicatorAdded;
            _viewModel.IndicatorStopped += _viewModel_IndicatorStopped;
            _viewModel.IndicatorRestarted += _viewModel_IndicatorRestarted;
            _viewModel.OnDisposedEvent += Dispose;
            var indicators = _viewModel.GetActiveIndicators();
            if (indicators != null)
            {
                foreach(var indicator in indicators)
                {
                    _viewModel_IndicatorAdded(indicator.Value, indicator.Key);
                }
            }
        }

        private void _viewModel_IndicatorRestarted(string id, string name, string options)
        {
            var button = _indicatorButtons.GetValueOrDefault(id);
            if (stack_ActiveIndicators != null && button != null)
            {
                stack_ActiveIndicators.Children.Remove(button);
            }
            _indicatorButtons.Remove(id);
        }

        private void _viewModel_IndicatorStopped(string id)
        {
            var button = _indicatorButtons.GetValueOrDefault(id);
            if (stack_ActiveIndicators != null && button != null)
            {
                stack_ActiveIndicators.Children.Remove(button);
            }
            _indicatorButtons.Remove(id);
        }

        private void _viewModel_IndicatorAdded(string id, string name)
        {
            Button indicatorButton = new Button
            {
                Content = name
            };
            indicatorButton.Click += (sender, e) =>
            {
                _viewModel?.OnIndicatorLeftClicked(name);
            };
            indicatorButton.Bind(Button.FontSizeProperty, new Avalonia.Data.Binding("NormalFontSize") { Source = _viewModel });
            _indicatorButtons[id] = indicatorButton;
            stack_ActiveIndicators.Children.Add(indicatorButton);
        }

        public string GetKey(ObservableObject viewModel)
        {
            if(viewModel != null && viewModel is ActiveIndicatorsViewModel aiViewModel)
            {
                if(InstanceKey == null)
                {
                    InstanceKey = $"{nameof(ActiveIndicatorsView)}_{aiViewModel.ParentChartView.InstanceKey}";
                }
                return InstanceKey!;
            }
            throw new Exception("ActiveIndicatorsView requires a valid ActiveIndicatorsViewModel to get the key.");
        }

        public void Dispose()
        {
            if(_viewModel != null)
            {
                _viewModel.IndicatorAdded -= _viewModel_IndicatorAdded;
                _viewModel.IndicatorStopped -= _viewModel_IndicatorStopped;
                _viewModel.IndicatorRestarted -= _viewModel_IndicatorRestarted;
                _viewModel.OnDisposedEvent -= Dispose;
            }
            _indicatorButtons.Clear();
            OnDeletedEvent?.Invoke(this);
        }
    }
}