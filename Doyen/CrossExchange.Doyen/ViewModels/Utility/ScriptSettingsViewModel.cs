/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels.Utility;
using System;
using System.IO;
using System.Text.Json;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class ScriptSettingsViewModel : FontScalableViewModel, IDisposable
    {
        public Action<ScriptSettingsModel>? OnSettingsChanged;
        [ObservableProperty]
        private string _json = string.Empty;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _description = string.Empty;

        [ObservableProperty]
        private bool _hasChanges = false;

        [ObservableProperty]
        private ScriptSettingsModel? _model = new ScriptSettingsModel() { Title = "Default", Description = "Default" };

        public ScriptSettingsViewModel()
        {
            string json = File.ReadAllText("example-settings.json");
            LoadJsonConfiguration(json);
        }
        public ScriptSettingsViewModel(string json)
        {
            LoadJsonConfiguration(json);
        }

        public bool LoadJsonConfiguration(string json)
        {
            Json = JsonPrettify(json);
            Model = JsonSerializer.Deserialize<ScriptSettingsModel>(json);
            if (Model == null)
            {
                NotificationController.Instance.Show("Script Error", "Failed to parse script settings JSON.", Avalonia.Controls.Notifications.NotificationType.Error);
                return false;
            }
            Title = Model.Title;
            Description = Model.Description;
            foreach(var property in Model.Properties)
            {
                property.Value.TrySetValueFromString(property.Value.Value.ToString()!, out _);
            }
            OnSettingsChanged?.Invoke(Model);
            return true;
        }

        public void ValueChanged(string property, object newValue)
        {
            if (newValue != Model!.Properties[property].Value && newValue != null)
            {
                string? valueString = newValue.ToString();
                if (valueString != null) 
                {
                    Model!.Properties[property].TrySetValueFromString(valueString, out _);
                    HasChanges = true;
                }
            }
        }

        [RelayCommand]
        private void Save()
        {
            Json = JsonPrettify(JsonSerializer.Serialize(Model));
            HasChanges = false;
        }

        // https://stackoverflow.com/questions/2661063/how-do-i-get-formatted-json-in-net-using-c
        public string JsonPrettify(string json)
        {
            using (var stringReader = new StringReader(json))
            using (var stringWriter = new StringWriter())
            {
                var jsonReader = new Newtonsoft.Json.JsonTextReader(stringReader);
                var jsonWriter = new Newtonsoft.Json.JsonTextWriter(stringWriter) { Formatting = Newtonsoft.Json.Formatting.Indented };
                jsonWriter.WriteToken(jsonReader);
                return stringWriter.ToString();
            }
        }
    }
}
