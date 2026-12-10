/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Models;
using Dock.Model.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CrossExchange.Doyen
{
    internal class ViewLocator : IDataTemplate
    {
        private Dictionary<string, Control> _existingInstances = new Dictionary<string, Control>();

        public Control? Build(object? data)
        {
            var name = data?.GetType().FullName?.Replace("ViewModel", "View");
            if (name is null)
            {
                return new TextBlock { Text = "Invalid Data Type" };
            }
            var type = Type.GetType(name);
            if (type is { })
            {
                var instance = Activator.CreateInstance(type);
                if (instance is { })
                {
                    if (instance is IDoyenSingleInstanceView newSingleInstanceView)
                    {
                        string comparisonKey = newSingleInstanceView.InstanceKey ?? string.Empty;
                        if (newSingleInstanceView.RequireGetKey)
                        {
                            if (data is ObservableObject viewModel)
                            {
                                comparisonKey = newSingleInstanceView.GetKey(viewModel);
                            }
                            else
                            {
                                throw new Exception("IDoyenSingleInstanceView requires a valid ObservableObject to get the key.");
                            }
                        }
                        if (_existingInstances.TryGetValue(comparisonKey, out var existingInstance))
                        {
                            var staleInstances = _existingInstances.Where(t => t.Value.GetType() == existingInstance.GetType() && t.Value != existingInstance);
                            // If we've seen this key before but there are other instances of this type then this is a stale instance.
                            if (staleInstances.Any())
                            {
                                foreach (var staleInstance in staleInstances)
                                {
                                    if(staleInstance.Value is IDoyenSingleInstanceView staleView)
                                    {
                                        if(staleView.InstanceKey != comparisonKey)
                                        {
                                            continue;
                                        }
                                    }
                                    _existingInstances.Remove(staleInstance.Key);
                                }
                                existingInstance = (Control)instance;
                            }
                            return existingInstance;
                        }
                        else
                        {
                            newSingleInstanceView.OnDeletedEvent += (view) =>
                            {
                                var keyToRemove = _existingInstances.FirstOrDefault(t => t.Value == (Control)view).Key;
                                if (keyToRemove != null)
                                {
                                    _existingInstances.Remove(keyToRemove);
                                }
                            };
                            var newControlInstance = (Control)instance;
                            _existingInstances[comparisonKey] = newControlInstance;
                            return newControlInstance;
                        }
                    }
                    else
                    {
                        var control = (Control)instance;
                        return control;
                    }
                }
                else
                {
                    return new TextBlock { Text = "Create Instance Failed: " + type.FullName };
                }
            }
            else
            {
                return new TextBlock { Text = "Not Found: " + name };
            }
        }

        public bool Match(object? data)
        {
            return data is ObservableObject || data is IDockable;
        }
    }
}