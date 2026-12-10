/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels.Utility;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class GridFilterViewModel : FontScalableViewModel
    {
        private Models.GridFilter _gridFilter { get; set; } = new Models.GridFilter();

        internal event LoadFilter? OnLoadFilterEvent;
        internal delegate void LoadFilter(List<GridFilterItem> property);

        // Calls the viewmodel to call this to construct a filter.
        internal event ConstructFilter? OnConstructFilterEvent;
        internal delegate void ConstructFilter();

        internal event ClearFilter? OnClearFilterEvent;
        internal delegate void ClearFilter();

        internal event FilterChanged? OnFilterChangedEvent;
        internal delegate void FilterChanged(Models.GridFilter filter);

        internal event FilterPropertiesLoaded? OnFilterPropertyAddedEvent;
        internal delegate void FilterPropertiesLoaded(PropertyInfo info, object value);

        private Dictionary<PropertyInfo, object>? _propertyMap { get; set; }

        [ObservableProperty]
        private bool _isFilterVisible = false;

        [ObservableProperty]
        private string _filterButtonIcon = "Filter";

        [ObservableProperty]
        private string _filterButtonTooltip = "Open Filter Menu";

        [ObservableProperty]
        private string _propertyName = string.Empty;

        [ObservableProperty]
        private AvaloniaList<string> _propertiesList = new AvaloniaList<string>();

        [ObservableProperty]
        private ObservableCollection<GridFilterItem> _properties = new ObservableCollection<GridFilterItem>();

        internal void BuildFilterSerializedValue(string serializedFilter)
        {
            Models.GridFilter? filter = JsonSerializer.Deserialize<Models.GridFilter>(serializedFilter);
            if(filter != null && filter.Groups != null)
            {
                List<GridFilterItem> properties = filter.Groups.SelectMany(t => t.Group ?? throw new System.Exception("Group should not be null.")).ToList();
                OnLoadFilterEvent?.Invoke(properties);
            }
        }

        internal void LoadFilterProperties<T>(T obj)
        {
            FilterPropertyCollection<T> properties = new FilterPropertyCollection<T>(obj);
            _propertyMap = properties.PropertyMap!;
            foreach(var property in _propertyMap)
            {
                PropertiesList.Add(property.Key.Name);
            }
            //OnFilterPropertiesLoadedEvent?.Invoke(_propertyMap);
        }

        internal void BuildFilterFromValues(Dictionary<string, GridFilterItem> values)
        {
            _gridFilter.Groups = new List<GridFilterItemGroup>()
            {
                new GridFilterItemGroup()
                {
                    Group = values.Values.Where(t => t.Comparator != FilterComparator.None && t.Property1 != null && t.Property2 != null).ToList(),
                    OuterOperator = FilterOperator.None
                }
            };
            OnFilterChangedEvent?.Invoke(_gridFilter);
        }

        [RelayCommand]
        private void AddPropertyFilter()
        {
            if(_propertyMap == null)
            {
                return;
            }
            var property = _propertyMap.FirstOrDefault(t => t.Key.Name == PropertyName);
            if (property.Key == null)
            {
                return;
            }
            OnFilterPropertyAddedEvent?.Invoke(property.Key, property.Value);
        }

        [RelayCommand]
        private void Apply()
        {
            OnConstructFilterEvent?.Invoke();
        }

        [RelayCommand]
        private void Clear()
        {
            OnClearFilterEvent?.Invoke();
        }

        [RelayCommand]
        private void ToggleFilter()
        {
            IsFilterVisible = !IsFilterVisible;
            if(!IsFilterVisible)
            {
                FilterButtonTooltip = "Open Filter Menu";
                FilterButtonIcon = "Filter";
            }
            else
            {
                FilterButtonTooltip = "Close Filter Menu";
                FilterButtonIcon = "FilterOff";
            }
        }

        public override void Dispose()
        {
            _gridFilter = null!;
            _propertyMap = null!;
            Properties.Clear();
            PropertiesList.Clear();
            OnLoadFilterEvent = null;
            OnConstructFilterEvent = null;
            OnClearFilterEvent = null;
            OnFilterChangedEvent = null;
            OnFilterPropertyAddedEvent = null;
            base.Dispose();
        }
    }
}
