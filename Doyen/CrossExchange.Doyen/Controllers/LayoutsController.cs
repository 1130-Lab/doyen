/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using CrossExchange.Doyen.Models.Layouts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CrossExchange.Doyen.Controllers
{
    internal class LayoutsController
    {
        private static LayoutsController _instance = new Lazy<LayoutsController>().Value;
        internal static LayoutsController Instance => _instance;

        public event OnLayoutLoading? LayoutLoading;
        public delegate void OnLayoutLoading(string name);

        internal Dictionary<string, DoyenLayout> Layouts { get; } = new Dictionary<string, DoyenLayout>();
        internal Dictionary<string, ISerializedLayout> Controls { get; } = new Dictionary<string, ISerializedLayout>();

        private Dictionary<string, string> LayoutJsonContentTable { get; } = new Dictionary<string, string>();

        internal void Save()
        {
            foreach(var control in Controls)
            {
                string json = control.Value.SaveLayout();
                if (!string.IsNullOrEmpty(json))
                {
                    ConfigurationController.Instance.SaveFileWithOptionalEncryption(
                        Path.Combine(Paths.Layouts, $"{control.Key}"),
                        json,
                        ConfigurationController.Instance.AppConfiguration.EncryptLayouts);
                }
            }
        }

        internal void Load(string username)
        {
            LayoutJsonContentTable.Clear();
            string[] jsonFiles = Directory.GetFiles(Paths.Layouts, "*.json", SearchOption.TopDirectoryOnly);
            string[] encFiles = Directory.GetFiles(Paths.Layouts, "*.enc", SearchOption.TopDirectoryOnly);
            string[] files = jsonFiles.Concat(encFiles).ToArray();
            foreach(var file in files)
            {
                string modelName = Path.GetFileNameWithoutExtension(file);
                string? json = ConfigurationController.Instance.LoadFileWithOptionalEncryption<string>(
                    Path.Combine(Paths.Layouts, modelName),
                    ConfigurationController.Instance.AppConfiguration.EncryptLayouts);
                LayoutLoading?.Invoke(modelName);
                if (json == null)
                {
                    continue; // Skip if no json content found
                }
                LayoutJsonContentTable.Add(modelName, json);
            }
        }

        internal void AddLayout(string name, DoyenLayout layout)
        {
            if (Layouts.ContainsKey(name))
            {
                Layouts[name] = layout;
            }
            else
            {
                Layouts.Add(name, layout);
            }
        }

        internal void RemoveLayout(string name)
        {
            if (Layouts.ContainsKey(name))
            {
                Layouts.Remove(name);
            }
        }

        internal void AddControl(string name, ISerializedLayout control)
        {
            if (Controls.ContainsKey(name))
            {
                Controls[name] = control;
            }
            else
            {
                Controls.Add(name, control);
            }
        }

        internal DoyenLayout? SaveLayout(string name)
        {
            if (Layouts.ContainsKey(name))
            {
                if (Controls.TryGetValue(name, out ISerializedLayout? control))
                {
                    string layoutJson = control.SaveLayout();
                    if (!string.IsNullOrEmpty(layoutJson))
                    {
                        return Layouts[name];
                    }
                }
                else
                {
                    throw new Exception($"Control {name} does not exist.");
                }
            }
            return null;
        }

        internal bool LoadLayout(string name)
        {
            if (Layouts.ContainsKey(name))
            {
                string layoutJson = Layouts[name].Json ?? throw new Exception("Layout does not contain json data.");
                if(Controls.TryGetValue(name, out ISerializedLayout? control))
                {
                    control.LoadLayout(layoutJson);
                }
                else
                {
                    throw new Exception($"Control {name} does not exist.");
                }
                return true;
            }
            else if(LayoutJsonContentTable.TryGetValue(name, out string? jsonContent) && !string.IsNullOrEmpty(jsonContent))
            {
                if (Controls.TryGetValue(name, out ISerializedLayout? control))
                {
                    control.LoadLayout(jsonContent);
                    if (control.CurrentLayout != null)
                    {
                        AddLayout(name, control.CurrentLayout);
                    }
                    return true;
                }
            }
            return false;
        }
    }
}
