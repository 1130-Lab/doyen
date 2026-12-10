/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;
using SukiUI.Controls;
using System;

namespace CrossExchange.Doyen.Views
{
    public partial class ScriptSettingsView : UserControl, IDisposable
    {
        private ScriptSettingsViewModel _viewModel => DataContext as ScriptSettingsViewModel ?? throw new InvalidOperationException("DataContext is not set to ScriptSettingsViewModel.");

        public ScriptSettingsView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            _viewModel.OnSettingsChanged += SettingsChanged;
            if(_viewModel.Model != null && !string.IsNullOrEmpty(_viewModel.Json))
            {
                SettingsChanged(_viewModel.Model);
            }
            _viewModel.HasChanges = false;
        }

        private void SettingsChanged(ScriptSettingsModel model)
        {
            foreach(var property in model.Properties)
            {   
                GlassCard card = new GlassCard() { Margin = new Avalonia.Thickness(10) };
                StackPanel propertyPanel = new StackPanel();

                TextBlock title = new TextBlock()
                {
                    FontSize = 16,
                    Text = property.Value?.Title ?? "<Invalid Title>"
                };

                propertyPanel.Children.Add(title);

                TextBlock description = new TextBlock()
                {
                    Text = property.Value?.Description ?? "<Invalid Description>"
                };

                propertyPanel.Children.Add(description);

                TextBlock options = new TextBlock()
                {
                    Text = property.Value?.Options ?? "<Invalid Options>",
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                };

                TextBlock valueType = new TextBlock()
                {
                    Text = property.Value?.TypeName ?? "<Invalid Type>",
                };

                Control valueEntryControl = new Control();
                switch (property.Value?.DerivedType)
                {
                    case Type t when t == typeof(string):
                        valueEntryControl = new TextBox() { Text = (string)(property.Value.Value ?? string.Empty), Tag = property.Key };
                        (valueEntryControl as TextBox)!.TextChanged += ScriptSettingsView_TextChanged;
                        break;
                    case Type t when t == typeof(bool):
                        valueEntryControl = new CheckBox() { IsChecked = (bool)(property.Value.Value ?? false), Tag = property.Key };
                        (valueEntryControl as CheckBox)!.IsCheckedChanged += ScriptSettingsView_IsCheckedChanged;
                        break;
                    case Type t when t == typeof(double):
                        valueEntryControl = new NumericUpDown() { Value = (decimal)(property.Value.Value ?? 0m), Tag = property.Key };
                        (valueEntryControl as NumericUpDown)!.ValueChanged += ScriptSettingsView_ValueChanged;
                        break;
                    case Type t when t == typeof(int):
                        int defaultValue = 0;
                        if (property.Value != null && property.Value.Value != null)
                        {
                            string? numberString = property.Value.Value.ToString();
                            if (numberString != null)
                            {
                                defaultValue = int.Parse(numberString);
                            }
                        }
                        valueEntryControl = new NumericUpDown() { Value = defaultValue, FormatString = "0", Tag = property.Key };
                        (valueEntryControl as NumericUpDown)!.ValueChanged += ScriptSettingsView_ValueChanged;
                        break;
                }
                StackPanel valueEntryPanel = new StackPanel() { Orientation = Avalonia.Layout.Orientation.Horizontal };
                valueEntryPanel.Children.Add(options);
                valueEntryPanel.Children.Add(valueEntryControl);
                propertyPanel.Children.Add(valueEntryPanel);
                card.Content = propertyPanel;
                stack_PropertyStack.Children.Add(card);
            }
        }

        private void ScriptSettingsView_TextChanged(object? sender, TextChangedEventArgs e)
        {
            TextBox textPropertyEditor = (sender as TextBox)!;
            string property = (textPropertyEditor.Tag as string)!;
            _viewModel.ValueChanged(property, textPropertyEditor.Text!);
        }

        private void ScriptSettingsView_IsCheckedChanged(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            CheckBox togglePropertyEditor = (sender as CheckBox)!;
            string property = (togglePropertyEditor.Tag as string)!;
            _viewModel.ValueChanged(property, togglePropertyEditor.IsChecked!);
        }

        private void ScriptSettingsView_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
        {
            NumericUpDown decimalPropertEditor = (sender as NumericUpDown)!;
            string property = (decimalPropertEditor.Tag as string)!;
            _viewModel.ValueChanged(property, decimalPropertEditor.Value!);
        }

        public void Dispose()
        {
            if (_viewModel != null)
            {
                _viewModel.OnSettingsChanged -= SettingsChanged;
                _viewModel.Dispose();
            }
            foreach(var child in stack_PropertyStack.Children)
            {
                if (child is GlassCard card)
                {
                    if(card.Content is StackPanel propertyPanel)
                    {
                        foreach (var control in propertyPanel.Children)
                        {
                            if (control is TextBox textBox)
                            {
                                textBox.TextChanged -= ScriptSettingsView_TextChanged;
                            }
                            else if (control is CheckBox checkBox)
                            {
                                checkBox.IsCheckedChanged -= ScriptSettingsView_IsCheckedChanged;
                            }
                            else if (control is NumericUpDown numericUpDown)
                            {
                                numericUpDown.ValueChanged -= ScriptSettingsView_ValueChanged;
                            }
                        }
                    }
                }
            }
            stack_PropertyStack.Children.Clear();
        }
    }
}