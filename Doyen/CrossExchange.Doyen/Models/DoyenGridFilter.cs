/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.Doyen.Models
{
    internal enum FilterComparator
    {
        None,
        Equal,
        NotEqual,
        GreaterThan,
        LessThan,
        GreaterThanOrEqual,
        LessThanOrEqual,
        Between,
        NotBetween,
        In,
        NotIn
    }

    internal enum FilterOperator
    {
        None,
        And,
        Or
    }

    internal static class FilterUtility
    {
        internal static string GetComparatorString(FilterComparator comparator)
        {
            return comparator switch
            {
                FilterComparator.Equal => "=",
                FilterComparator.NotEqual => "!=",
                FilterComparator.GreaterThan => ">",
                FilterComparator.LessThan => "<",
                FilterComparator.GreaterThanOrEqual => ">=",
                FilterComparator.LessThanOrEqual => "<=",
                FilterComparator.In => "IN",
                FilterComparator.NotIn => "NOT IN",
                FilterComparator.Between => "BETWEEN",
                FilterComparator.NotBetween => "NOT BETWEEN",
                _ => throw new NotImplementedException(),
            };
        }

        internal static string GetOperatorString(FilterOperator op)
        {
            return op switch
            {
                FilterOperator.And => "AND",
                FilterOperator.Or => "OR",
                _ => throw new NotImplementedException(),
            };
        }
    }

    public class GridFilter
    {
        internal List<GridFilterItemGroup>? Groups { get; set; }
        internal FilterOperator Operator { get; set; } = FilterOperator.And;
        private string _operatorString => FilterUtility.GetOperatorString(Operator);

        internal string GetFilterString()
        {
            return string.Join($" {_operatorString} ", Groups!.Select(t => t.GetFilterString()));
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    internal class GridFilterItemGroup
    {
        internal List<GridFilterItem>? Group { get; set; }
        internal FilterOperator OuterOperator { get; set; } = FilterOperator.And;
        internal FilterOperator InnerOperator { get; set; } = FilterOperator.And;
        private string _innerOperatorString => FilterUtility.GetOperatorString(InnerOperator);

        internal string GetFilterString()
        {
            return $"({string.Join($" {_innerOperatorString} ", Group!.Select(t => t.GetFilterString()))}) {(OuterOperator == FilterOperator.None ? "" : FilterUtility.GetOperatorString(OuterOperator))}";
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    internal class GridFilterItem
    {
        internal FilterProperty? Property1 { get; set; }
        internal FilterProperty? Property2 { get; set; }
        internal FilterComparator Comparator { get; set; }

        internal bool Valid()
        {
            if(Property1 == null || Property2 == null) return false;
            return Property1.PropertyType != null && Property2.PropertyType != null && Property1.PropertyType == Property2.PropertyType;
        }

        internal string GetFilterString()
        {
            if (!Valid())
            {
                return string.Empty;
            }
            
            if (Property1?.Property == null || Property2?.Property == null)
            {
                return string.Empty;
            }

            string property1Name = Property1.Property.ToString()!;
            string property2Value = FormatPropertyValue(Property2);

            return $"{property1Name} {FilterUtility.GetComparatorString(Comparator)} {property2Value}";
        }

        private string FormatPropertyValue(FilterProperty property)
        {
            if (property?.Property == null || property.PropertyType == null)
            {
                return string.Empty;
            }

            string value = property.Property.ToString()!;

            switch (Comparator)
            {
                case FilterComparator.Between:
                case FilterComparator.NotBetween:
                    return FormatBetweenValue(value, property.PropertyType);
                    
                case FilterComparator.In:
                case FilterComparator.NotIn:
                    return FormatInValue(value, property.PropertyType);
                    
                default:
                    return FormatSingleValue(value, property.PropertyType);
            }
        }

        private string FormatBetweenValue(string value, Type propertyType)
        {
            var parts = value.Split(',');
            if (parts.Length != 2) return string.Empty;

            var value1 = FormatSingleValue(parts[0].Trim(), propertyType);
            var value2 = FormatSingleValue(parts[1].Trim(), propertyType);
            
            return $"{value1} AND {value2}";
        }

        private string FormatInValue(string value, Type propertyType)
        {
            var parts = value.Split(',');
            var formattedParts = parts.Select(p => FormatSingleValue(p.Trim(), propertyType));
            return $"({string.Join(", ", formattedParts)})";
        }

        private string FormatSingleValue(string value, Type propertyType)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            switch (propertyType)
            {
                case Type t when t == typeof(string):
                    return $"'{value}'";
                    
                case Type t when t == typeof(DateTime):
                    if (DateTime.TryParse(value, out var dateTime))
                    {
                        return $"'{dateTime:yyyy-MM-dd HH:mm:ss}'";
                    }
                    return $"'{value}'";
                    
                case Type t when t == typeof(bool):
                    return value.ToLower();
                    
                default:
                    return value;
            }
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    internal class FilterProperty
    {
        internal string? PropertyName { get; set; }
        private object? _property;
        [JsonIgnore]
        internal object? Property { 
            get
            {
                return _property;
            }
            set
            {
                if(_property == null && value != null)
                {
                    PropertyName = value.ToString();
                }
                _property = value;
            }
        }
        [JsonIgnore]
        internal Type? PropertyType { get; set; } = typeof(string);

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    internal class FilterPropertyCollection<T>
    {
        internal Dictionary<PropertyInfo, object?> PropertyMap { get; set; } = new Dictionary<PropertyInfo, object?>();
        internal FilterPropertyCollection(T obj)
        {
            var properties = typeof(T).GetProperties()
                                      .Where(p => p.GetCustomAttribute<EditableAttribute>()?.AllowEdit != false);
            foreach (var property in properties)
            {
                PropertyMap.Add(property, property.GetValue(obj));
            }
        }
    }
}
