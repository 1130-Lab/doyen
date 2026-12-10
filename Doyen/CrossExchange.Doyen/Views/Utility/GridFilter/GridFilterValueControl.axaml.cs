/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace CrossExchange.Doyen.Views.Utility.GridFilter
{
    public partial class GridFilterValueControl : UserControl
    {
        private GridFilterValueControlViewModel _viewModel => DataContext as GridFilterValueControlViewModel ?? throw new Exception("GridFilterValueControl must have a GridFilterValueControlViewModel as its DataContext.");

        private FilterComparator _filtertype = FilterComparator.Equal;
        private PropertyInfo _propertyInfo;
        private Dictionary<Type, List<Control>> _controlTypeMap = new Dictionary<Type, List<Control>>();

        public GridFilterValueControl()
        {
            InitializeComponent();
            _propertyInfo = typeof(int).GetProperties()[0];
        }

        internal GridFilterValueControl(FilterComparator filterType, PropertyInfo propertyInfo)
        {
            InitializeComponent();
            _filtertype = filterType;
            _propertyInfo = propertyInfo;
            CreateFilterControls();
        }

        /// <summary>
        /// Creates a GridFilterItem from the current control values and returns its filter string
        /// </summary>
        internal GridFilterItem GetGridFilterItem()
        {
            var item = new GridFilterItem()
            {
                Property1 = new FilterProperty()
                {
                    Property = _propertyInfo.Name,
                    PropertyType = _propertyInfo.PropertyType
                },
                Comparator = _filtertype
            };

            item.Property2 = new FilterProperty()
            {
                Property = ExtractFilterValue(),
                PropertyType = _propertyInfo.PropertyType
            };

            return item;
        }

        /// <summary>
        /// Returns the filter string by creating a GridFilterItem and calling its GetFilterString method
        /// </summary>
        internal string GetFilterValue()
        {
            var item = GetGridFilterItem();
            return item.GetFilterString();
        }

        /// <summary>
        /// Extracts the raw filter value from the controls
        /// </summary>
        private object ExtractFilterValue()
        {
            foreach (var type in _controlTypeMap)
            {
                switch (type.Key)
                {
                    case Type t when t == typeof(int) || t == typeof(long) || t == typeof(double) || t == typeof(decimal):
                        return ExtractNumericValue(type.Value);

                    case Type t when t == typeof(DateTime):
                        return ExtractDateTimeValue(type.Value);

                    case Type t when t == typeof(bool):
                        return ExtractBooleanValue(type.Value);

                    case Type t when t == typeof(string):
                        return ExtractStringValue(type.Value);

                    case Type t when t == typeof(CEExchangeType):
                        return ExtractExchangeValue(type.Value);

                    case Type t when t == typeof(CEOrderStatus):
                        return ExtractOrderStatusValue(type.Value);
                }
            }
            return string.Empty;
        }

        private string ExtractNumericValue(List<Control> controls)
        {
            var numericControls = controls.OfType<NumericUpDown>().ToList();
            if (numericControls.Count == 1)
            {
                return numericControls[0].Value?.ToString() ?? string.Empty;
            }
            else if (numericControls.Count == 2)
            {
                // For BETWEEN operations, return comma-separated values
                var value1 = numericControls[0].Value?.ToString() ?? string.Empty;
                var value2 = numericControls[1].Value?.ToString() ?? string.Empty;
                return $"{value1},{value2}";
            }
            return string.Empty;
        }

        private string ExtractDateTimeValue(List<Control> controls)
        {
            var dateStacks = controls.OfType<StackPanel>().ToList();
            if (dateStacks.Count == 1)
            {
                var datePicker = dateStacks[0].Children.OfType<DatePicker>().FirstOrDefault();
                var timePicker = dateStacks[0].Children.OfType<TimePicker>().FirstOrDefault();
                
                var dateValue = datePicker?.SelectedDate;
                var timeValue = timePicker?.SelectedTime;
                
                if (dateValue.HasValue)
                {
                    var dateTime = dateValue.Value;
                    if (timeValue.HasValue)
                    {
                        dateTime = dateTime.Add(timeValue.Value);
                    }
                    return dateTime.ToString("o");
                }
            }
            else if (dateStacks.Count == 2)
            {
                // For BETWEEN operations with two date controls
                var dates = new List<string>();
                foreach (var stack in dateStacks)
                {
                    var datePicker = stack.Children.OfType<DatePicker>().FirstOrDefault();
                    var timePicker = stack.Children.OfType<TimePicker>().FirstOrDefault();
                    
                    var dateValue = datePicker?.SelectedDate;
                    var timeValue = timePicker?.SelectedTime;
                    
                    if (dateValue.HasValue)
                    {
                        var dateTime = dateValue.Value;
                        if (timeValue.HasValue)
                        {
                            dateTime = dateTime.Add(timeValue.Value);
                        }
                        dates.Add(dateTime.ToString("o"));
                    }
                    else
                    {
                        dates.Add(string.Empty);
                    }
                }
                return string.Join(",", dates);
            }
            return string.Empty;
        }

        private string ExtractBooleanValue(List<Control> controls)
        {
            var checkBox = controls.OfType<CheckBox>().FirstOrDefault();
            return checkBox?.IsChecked?.ToString() ?? string.Empty;
        }

        private string ExtractStringValue(List<Control> controls)
        {
            var textBoxes = controls.OfType<TextBox>().ToList();
            if (textBoxes.Count == 1)
            {
                return textBoxes[0].Text ?? string.Empty;
            }
            else if (textBoxes.Count == 2)
            {
                // For BETWEEN operations
                var value1 = textBoxes[0].Text ?? string.Empty;
                var value2 = textBoxes[1].Text ?? string.Empty;
                return $"{value1},{value2}";
            }
            return string.Empty;
        }

        private CEExchangeType ExtractExchangeValue(List<Control> controls)
        {
            var comboBox = controls.OfType<ComboBox>().FirstOrDefault();
            if(comboBox?.SelectedItem is CEExchangeType exchange)
            {
                return exchange;
            }
            return CEExchangeType.Unknown;
        }


        private CEOrderStatus ExtractOrderStatusValue(List<Control> controls)
        {
            var comboBox = controls.OfType<ComboBox>().FirstOrDefault();
            if(comboBox?.SelectedItem is CEOrderStatus status)
            {
                return status;
            }
            return CEOrderStatus.Unknown;
        }

        private void CreateFilterControls()
        {
            if (_propertyInfo == null)
            {
                return;
            }
            switch (_propertyInfo.PropertyType)
            {
                case Type t when t == typeof(int) || t == typeof(long) || t == typeof(double) || t == typeof(decimal):
                    AddNumericFilterControls(t);
                    break;
                case Type t when t == typeof(DateTime):
                    AddDateFilterControls();
                    break;
                case Type t when t == typeof(bool):
                    AddBooleanFilterControls();
                    break;
                case Type t when t == typeof(string):
                    AddStringFilterControls();
                    break;
                case Type t when t == typeof(CEExchangeType):
                    AddExchangeFilterControls();
                    break;
                case Type t when t == typeof(CEOrderStatus):
                    AddOrderStatusFilterControls();
                    break;
            }
        }

        private void AddExchangeFilterControls()
        {
            switch(_filtertype)
            {
                case FilterComparator.Equal:
                case FilterComparator.NotEqual:
                    stack_GridFilterControls.Children.Add(CreateExchangeControl());
                    break;
                default:
                    NotificationController.Instance.Show(nameof(CEExchangeType), "Exchange filtering only supports Equal and NotEqual comparators.", NotificationType.Warning);
                    break;
            }
        }

        private ComboBox CreateExchangeControl()
        {
            ComboBox comboBox = new ComboBox
            {
                ItemsSource = Enum.GetValues(typeof(CEExchangeType)).Cast<CEExchangeType>()
            };
            comboBox.SelectedIndex = 0; // Default to the first exchange type
            AddControlToMap(typeof(CEExchangeType), comboBox);
            return comboBox;
        }

        private void AddOrderStatusFilterControls()
        {
            switch (_filtertype)
            {
                case FilterComparator.Equal:
                case FilterComparator.NotEqual:
                    stack_GridFilterControls.Children.Add(CreateOrderStatusControl());
                    break;
                default:
                    NotificationController.Instance.Show(nameof(CEOrderStatus), "Order status filtering only supports Equal and NotEqual comparators.", NotificationType.Warning);
                    break;
            }
        }

        private ComboBox CreateOrderStatusControl()
        {
            ComboBox comboBox = new ComboBox
            {
                ItemsSource = Enum.GetValues(typeof(CEOrderStatus)).Cast<CEOrderStatus>()
            };
            comboBox.SelectedIndex = 0; // Default to the first exchange type
            AddControlToMap(typeof(CEOrderStatus), comboBox);
            return comboBox;
        }

        private void AddStringFilterControls()
        {
            switch (_filtertype)
            {
                case FilterComparator.Equal:
                case FilterComparator.NotEqual:
                case FilterComparator.GreaterThan:
                case FilterComparator.LessThan:
                case FilterComparator.GreaterThanOrEqual:
                case FilterComparator.LessThanOrEqual:
                    stack_GridFilterControls.Children.Add(CreateStringControl());
                    break;
                case FilterComparator.Between:
                case FilterComparator.NotBetween:
                    stack_GridFilterControls.Children.Add(CreateStringControl());
                    stack_GridFilterControls.Children.Add(CreateTextControl(" AND "));
                    stack_GridFilterControls.Children.Add(CreateStringControl());
                    break;
            }
        }

        private TextBox CreateStringControl()
        {
            TextBox textBox = new TextBox
            {
                Watermark = "Filter value . . . "
            };
            AddControlToMap(typeof(string), textBox);
            return textBox;
        }

        private void AddBooleanFilterControls()
        {
            switch (_filtertype)
            {
                case FilterComparator.Equal:
                case FilterComparator.NotEqual:
                    stack_GridFilterControls.Children.Add(CreateBooleanControl());
                    break;
            }
        }

        private CheckBox CreateBooleanControl()
        {
            CheckBox checkBox = new CheckBox();
            AddControlToMap(typeof(bool), checkBox);
            return checkBox;
        }

        private void AddDateFilterControls()
        {
            switch (_filtertype)
            {
                case FilterComparator.Equal:
                case FilterComparator.NotEqual:
                case FilterComparator.GreaterThan:
                case FilterComparator.LessThan:
                case FilterComparator.GreaterThanOrEqual:
                case FilterComparator.LessThanOrEqual:
                    stack_GridFilterControls.Children.Add(CreateDateControl());
                    break;
                case FilterComparator.Between:
                case FilterComparator.NotBetween:
                    stack_GridFilterControls.Children.Add(CreateDateControl());
                    stack_GridFilterControls.Children.Add(CreateTextControl(" AND "));
                    stack_GridFilterControls.Children.Add(CreateDateControl());
                    break;
            }
        }

        private StackPanel CreateDateControl()
        {
            StackPanel dateTimeStack = new StackPanel();
            DatePicker datePicker = new DatePicker();
            TimePicker timePicker = new TimePicker();
            dateTimeStack.Children.Add(datePicker);
            dateTimeStack.Children.Add(timePicker);
            
            AddControlToMap(typeof(DateTime), dateTimeStack);
            return dateTimeStack;
        }

        private void AddNumericFilterControls(Type t)
        {
            switch (_filtertype)
            {
                case FilterComparator.Equal:
                case FilterComparator.NotEqual:
                case FilterComparator.GreaterThan:
                case FilterComparator.LessThan:
                case FilterComparator.GreaterThanOrEqual:
                case FilterComparator.LessThanOrEqual:
                    stack_GridFilterControls.Children.Add(CreateNumericControl(t));
                    break;
                case FilterComparator.Between:
                case FilterComparator.NotBetween:
                    stack_GridFilterControls.Children.Add(CreateNumericControl(t));
                    stack_GridFilterControls.Children.Add(CreateTextControl(" AND "));
                    stack_GridFilterControls.Children.Add(CreateNumericControl(t));
                    break;
            }
        }

        private NumericUpDown CreateNumericControl(Type t)
        {
            NumericUpDown numericUpDown = new NumericUpDown();
            numericUpDown.Minimum = decimal.MinValue;
            numericUpDown.Maximum = decimal.MaxValue;
            numericUpDown.Increment = 1;
            numericUpDown.Bind(NumericUpDown.ValueProperty, new Avalonia.Data.Binding("NormalFontSize") { Source = _viewModel });
            AddControlToMap(t, numericUpDown);
            return numericUpDown;
        }

        private TextBlock CreateTextControl(string text)
        {
            TextBlock textBlock = new TextBlock
            {
                Text = text,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            };
            return textBlock;
        }

        private void AddControlToMap(Type type, Control control)
        {
            if (_controlTypeMap.TryGetValue(type, out var existingControls))
            {
                existingControls.Add(control);
            }
            else
            {
                _controlTypeMap[type] = new List<Control> { control };
            }
        }
    }
}