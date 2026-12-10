/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Utility;
using CrossExchange.Doyen.ViewModels.Utility;
using SukiUI.Dialogs;
using System;
using System.Collections.Generic;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class ActiveIndicatorsViewModel : FontScalableViewModel, IDisposableViewModel
    {
        public delegate void IndicatorAddedEventHandler(string id, string name);
        public event IndicatorAddedEventHandler? IndicatorAdded;

        public delegate void IndicatorRestartedEventHandler(string id, string name, string options);
        public event IndicatorRestartedEventHandler? IndicatorRestarted;

        public delegate void IndicatorStoppedEventHandler(string indicatorId);
        public event IndicatorStoppedEventHandler? IndicatorStopped;

        private Dictionary<string, string> _indicatorIdToSettingsTable = new Dictionary<string, string>();
        private Dictionary<string, string> _indicatorNameToIdTable = new Dictionary<string, string>();

        internal IDoyenSingleInstanceView ParentChartView { get; set; } = null!;

        public Action? OnDisposedEvent { get; set; }

        internal Dictionary<string, string> GetActiveIndicators()
        {
            return _indicatorNameToIdTable;
        }

        internal void AddIndicator(string id, string name, string settings)
        {
            if (!_indicatorNameToIdTable.ContainsKey(name))
            {
                _indicatorNameToIdTable.Add(name, id);
                _indicatorIdToSettingsTable.Add(id, settings);
                IndicatorAdded?.Invoke(id, name);
            }
        }

        internal void OnIndicatorRightClicked(string name)
        {
            if (_indicatorNameToIdTable.TryGetValue(name, out string? id) && id != null)
            {
                IndicatorStopped?.Invoke(id);
            }
        }

        internal void OnIndicatorLeftClicked(string name)
        {
            if (_indicatorNameToIdTable.TryGetValue(name, out string? id) && id != null)
            {
                if (_indicatorIdToSettingsTable.TryGetValue(id, out string? settings) && settings != null)
                {
                    var scriptSettingsControl = new ScriptSettingsViewModel(settings);
                    AppController.Instance.DialogManager.CreateDialog()
                    .WithContent(scriptSettingsControl)
                    .WithActionButton("Stop", _ =>
                    {
                        _indicatorNameToIdTable.Remove(name);
                        _indicatorIdToSettingsTable.Remove(id);
                        IndicatorStopped?.Invoke(id);
                    }, true, "Primary")
                    .WithActionButton("Restart", _ =>
                    {
                        scriptSettingsControl.SaveCommand.Execute(null);
                        _indicatorNameToIdTable.Remove(name);
                        _indicatorIdToSettingsTable.Remove(id);
                        IndicatorRestarted?.Invoke(id, name, scriptSettingsControl.Json);
                    }, true, "Primary")
                    .WithActionButton("Close", _ => { }, true, "Primary")
                    .Dismiss().ByClickingBackground()
                    .TryShow();
                }
            }
        }

        public new void Dispose()
        {
            IndicatorAdded = null;
            IndicatorRestarted = null;
            IndicatorStopped = null;
            _indicatorIdToSettingsTable.Clear();
            _indicatorNameToIdTable.Clear();
            OnDisposedEvent?.Invoke();
        }
    }
}
