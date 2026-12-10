/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.Doyen.Views.Utility.GridFilter;
using Material.Icons;
using Material.Icons.Avalonia;
using SukiUI.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace CrossExchange.Doyen;

internal partial class GridFilterView : UserControl, IDisposable
{
    private GridFilterViewModel? _viewModel;

    private Dictionary<PropertyInfo, (ComboBox comparatorSelector, GridFilterValueControl valueInput)> _propertyInfoToInputsTable = new Dictionary<PropertyInfo, (ComboBox comparatorSelector, GridFilterValueControl valueInput)>();

    public GridFilterView()
    {
        InitializeComponent();
    }

    internal void Initialize(double width)
    {
        _viewModel = DataContext as GridFilterViewModel;
        if (_viewModel == null)
        {
            throw new Exception("GridFilterView must have a GridFilterViewModel as its DataContext.");
        }
        _viewModel.OnFilterPropertyAddedEvent += LoadProperty;
        _viewModel.OnConstructFilterEvent += ViewModel_OnConstructFilterRequest;
        _viewModel.OnClearFilterEvent += _viewModel_OnClearFilterEvent;
        _viewModel.OnLoadFilterEvent += _viewModel_OnLoadFilterEvent;
    }

    private void _viewModel_OnLoadFilterEvent(List<GridFilterItem> loadedProperties)
    {
        foreach(var loadedProperty in loadedProperties)
        {
            if(loadedProperty.Property1 == null) throw new Exception("Property1 should not be null.");
            else if (loadedProperty.Property1.PropertyName == null) throw new Exception("Property1.PropertyName should not be null.");
            var actualProperty = _propertyInfoToInputsTable.FirstOrDefault(p => p.Key.Name == loadedProperty.Property1.PropertyName);
            if (actualProperty.Key != null)
            {
                // Find the corresponding MaterialIconKind for the comparator
                var iconKind = filterCompareIcons.FirstOrDefault(kvp => kvp.Value == loadedProperty.Comparator).Key;
                actualProperty.Value.comparatorSelector.SelectedItem = iconKind;
                
                // Note: Loading values into GridFilterValueControl would require additional implementation
                // as it doesn't currently support setting values from loaded data
            }
        }
        ViewModel_OnConstructFilterRequest();
    }

    private void _viewModel_OnClearFilterEvent()
    {
        LogicGrid.Children.Clear();
        _propertyInfoToInputsTable.Clear();
        _viewModel!.BuildFilterFromValues(new Dictionary<string, GridFilterItem>());
    }

    private void ViewModel_OnConstructFilterRequest()
    {
        Dictionary<string, GridFilterItem> gridFilterItems = new Dictionary<string, GridFilterItem>();
        foreach(var propertySetting in _propertyInfoToInputsTable)
        {
            if(propertySetting.Value.comparatorSelector.SelectedItem == null)
            {
                // No comparator selected, create empty item
                GridFilterItem item = new GridFilterItem()
                {
                    Property1 = new FilterProperty() { Property = propertySetting.Key.Name, PropertyType = propertySetting.Key.PropertyType },
                    Comparator = FilterComparator.None,
                    Property2 = null
                };
                gridFilterItems.Add(propertySetting.Key.Name, item);
            }
            else
            {
                // Get the filter item from the GridFilterValueControl
                var filterItem = propertySetting.Value.valueInput.GetGridFilterItem();
                gridFilterItems.Add(propertySetting.Key.Name, filterItem);
            }
        }
        _viewModel!.BuildFilterFromValues(gridFilterItems);
    }

    private Dictionary<Material.Icons.MaterialIconKind, FilterComparator> filterCompareIcons = new Dictionary<Material.Icons.MaterialIconKind, FilterComparator>()
    {
        { Material.Icons.MaterialIconKind.Equal, FilterComparator.Equal },
        { Material.Icons.MaterialIconKind.NotEqual, FilterComparator.NotEqual },
        { Material.Icons.MaterialIconKind.GreaterThan, FilterComparator.GreaterThan },
        { Material.Icons.MaterialIconKind.LessThan, FilterComparator.LessThan },
        { Material.Icons.MaterialIconKind.GreaterThanOrEqual, FilterComparator.GreaterThanOrEqual },
        { Material.Icons.MaterialIconKind.LessThanOrEqual, FilterComparator.LessThanOrEqual },
        { Material.Icons.MaterialIconKind.BorderInside, FilterComparator.Between },
        { Material.Icons.MaterialIconKind.BorderOutside, FilterComparator.NotBetween }
    };

    // Add tooltip mapping for the material icons
    private Dictionary<Material.Icons.MaterialIconKind, string> iconTooltips = new Dictionary<Material.Icons.MaterialIconKind, string>()
    {
        { Material.Icons.MaterialIconKind.Equal, "Equal to" },
        { Material.Icons.MaterialIconKind.NotEqual, "Not equal to" },
        { Material.Icons.MaterialIconKind.GreaterThan, "Greater than" },
        { Material.Icons.MaterialIconKind.LessThan, "Less than" },
        { Material.Icons.MaterialIconKind.GreaterThanOrEqual, "Greater than or equal to" },
        { Material.Icons.MaterialIconKind.LessThanOrEqual, "Less than or equal to" },
        { Material.Icons.MaterialIconKind.BorderInside, "Between (inclusive)" },
        { Material.Icons.MaterialIconKind.BorderOutside, "Not between (exclusive)" }
    };

    private AvaloniaList<MaterialIconKind> _icons = new AvaloniaList<MaterialIconKind>()
    { 
        MaterialIconKind.Equal,
        MaterialIconKind.NotEqual,
        MaterialIconKind.GreaterThan,
        MaterialIconKind.LessThan,
        MaterialIconKind.GreaterThanOrEqual,
        MaterialIconKind.LessThanOrEqual,
        MaterialIconKind.BorderInside,
        MaterialIconKind.BorderOutside
    };

    internal void LoadProperty(PropertyInfo info, object value)
    {
        if (_propertyInfoToInputsTable.ContainsKey(info))
        {
            NotificationController.Instance.Show("Grid Filter", $"Property '{info.Name}' is already added to the filter.", NotificationType.Warning);
            return;
        }
        
        GlassCard itemCard = new GlassCard();
        StackPanel cardPanel = new StackPanel() { Orientation = Avalonia.Layout.Orientation.Vertical };
        StackPanel itemPanel = new StackPanel() { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 5 };
        itemPanel.Children.Add(new TextBlock() { Text = info.Name, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
        
        ComboBox comparatorSelector = new ComboBox()
        {
            ItemsSource = _icons,
            Padding = new Avalonia.Thickness(0, 0, 0, 0),
            Margin = new Avalonia.Thickness(0, 0, 0, 0),
            Tag = info
        };

        comparatorSelector.DropDownOpened += ComparatorSelector_DropDownOpened;
        comparatorSelector.SelectionChanged += ComparatorSelector_SelectionChanged;

        // Update ItemTemplate to include tooltips
        comparatorSelector.ItemTemplate = new FuncDataTemplate<MaterialIconKind>((kind, _) =>
        {
            var materialIcon = new MaterialIcon
            {
                Kind = kind,
                Foreground = Brushes.White,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
                Padding = new Avalonia.Thickness(0, 0, 0, 0),
                Margin = new Avalonia.Thickness(0, 0, 0, 0)
            };
            
            return materialIcon;
        }, false);

        // Set the selection box template for the selected item (Avalonia 11+) with tooltip
        comparatorSelector.SelectionBoxItemTemplate = new FuncDataTemplate<MaterialIconKind>((kind, _) =>
        {
            var materialIcon = new MaterialIcon
            {
                Kind = kind,
                Foreground = Brushes.White,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
                Padding = new Avalonia.Thickness(0, 0, 0, 0),
                Margin = new Avalonia.Thickness(0, 0, 0, 0)
            };
            
            return materialIcon;
        }, false);

        itemPanel.Children.Add(comparatorSelector);
        
        StackPanel selectionPanel = new StackPanel() { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 5 };
        
        // Create GridFilterValueControl with default Equal comparator (will be updated when user selects)
        GridFilterValueControl gridFilterValueControl = new GridFilterValueControl(FilterComparator.Equal, info);
        selectionPanel.Children.Add(gridFilterValueControl);
        
        Button removeButton = new Button()
        {
            Padding = new Avalonia.Thickness(0, 0, 0, 0),
            Margin = new Avalonia.Thickness(0, 0, 0, 0),
            Width = 16,
            BorderThickness = new Avalonia.Thickness(0)
        };
        var closeIcon = new MaterialIcon
        {
            Kind = MaterialIconKind.Close,
            Foreground = Brushes.White,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        // Add tooltip to the remove button
        ToolTip.SetTip(closeIcon, "Remove filter");
        removeButton.Content = closeIcon;
        
        removeButton.Click += (s, e) =>
        {
            LogicGrid.Children.Remove(itemCard);
            _propertyInfoToInputsTable.Remove(info);
        };
        
        itemPanel.Children.Add(selectionPanel);
        itemPanel.Children.Add(removeButton);
        cardPanel.Children.Add(itemPanel);
        itemCard.Content = cardPanel;
        _propertyInfoToInputsTable.Add(info, (comparatorSelector, gridFilterValueControl));
        LogicGrid.Children.Add(itemCard);
    }

    private void ComparatorSelector_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if(sender is ComboBox comparatorSelector && comparatorSelector.SelectedItem is MaterialIconKind selectedKind)
        {
            // Add tooltip if available
            if (iconTooltips.TryGetValue(selectedKind, out string? tooltip))
            {
                ToolTip.SetTip(comparatorSelector, tooltip);
            }

            if (comparatorSelector.Tag is PropertyInfo propInfo && filterCompareIcons.TryGetValue(selectedKind, out var comparator))
            {
                // Find the corresponding GridFilterValueControl and recreate it with the new comparator
                if (_propertyInfoToInputsTable.TryGetValue(propInfo, out var entry))
                {
                    if(entry.valueInput.Parent is StackPanel parentPanel)
                    {
                        int index = parentPanel.Children.IndexOf(entry.valueInput);
                        if (index != -1)
                        {
                            // Remove the old control
                            parentPanel.Children.RemoveAt(index);
                            
                            // Create a new GridFilterValueControl with the selected comparator
                            GridFilterValueControl newValueControl = new GridFilterValueControl(comparator, propInfo);
                            
                            // Insert the new control at the same position
                            parentPanel.Children.Insert(index, newValueControl);
                            
                            // Update the dictionary entry
                            _propertyInfoToInputsTable[propInfo] = (comparatorSelector, newValueControl);
                        }
                    }
                }
            }
        }
    }

    private void ComparatorSelector_DropDownOpened(object? sender, EventArgs e)
    {
        if(sender is ComboBox comparatorSelector)
        {
            foreach (var item in comparatorSelector.Items)
            {
                if (item is MaterialIconKind kind)
                {
                    var control = comparatorSelector.ContainerFromItem(item);

                    // Add tooltip if available
                    if (control != null && iconTooltips.TryGetValue(kind, out string? tooltip))
                    {
                        ToolTip.SetTip(control, tooltip);
                    }
                }
            }
        }
    }

    public void Dispose()
    {
        if (_viewModel != null)
        {
            _viewModel.OnFilterPropertyAddedEvent -= LoadProperty;
            _viewModel.OnConstructFilterEvent -= ViewModel_OnConstructFilterRequest;
            _viewModel.OnClearFilterEvent -= _viewModel_OnClearFilterEvent;
            _viewModel.OnLoadFilterEvent -= _viewModel_OnLoadFilterEvent;
        }
        _propertyInfoToInputsTable.Clear();
        DataContext = null;
    }
}