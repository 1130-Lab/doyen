/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Text.Json.Serialization;
using Avalonia.Controls;
using CrossExchange.Doyen.Controllers;
using SukiUI.Controls;

namespace CrossExchange.Doyen.Models
{
    internal class DoyenWindow
    {
        internal int Group { get; set; } = 0;
        internal DoyenUIContextType Context { get; set; } = DoyenUIContextType.Unknown;
        private string _title = "Doyen Window";
        internal string? Title
        {
            get => _title;
            set
            {
                if (value != null && value.Length > 0)
                {
                    _title = value;
                    if (Window != null)
                    {
                        Window.Title = value;
                    }
                }
                else
                {
                    _title = "Doyen Window";
                }
            }
        }
        private double _width = 800;
        internal double Width
        {
            get => _width;
            set
            {
                if (value > 0)
                {
                    _width = value;
                    if (Window != null)
                    {
                        Window.Width = value;
                    }
                }
            }
        }
        private double _height = 600;
        internal double Height
        {
            get => _height;
            set
            {
                if (value > 0)
                {
                    _height = value;
                    if (Window != null)
                    {
                        Window.Height = value;
                    }
                }
            }
        }
        private int _x = 0;
        internal int X
        {
            get => _x;
            set
            {
                if (value >= 0)
                {
                    _x = value;
                    if (Window != null)
                    {
                        var newPosition = Window.Position.WithX(value);
                        Window.Position = newPosition;
                    }
                }
            }
        }
        private int _y = 0;
        internal int Y
        {
            get => _y;
            set
            {
                if (value >= 0)
                {
                    _y = value;
                    if (Window != null)
                    {
                        var newPosition = Window.Position.WithY(value);
                        Window.Position = newPosition;
                    }
                }
            }
        }

        [JsonIgnore]
        internal SukiWindow? Window { get; set; }
        [JsonIgnore]
        private int? _hash = null;

        internal DoyenWindow()
        {
            Window = null;
        }

        internal DoyenWindow(int group, DoyenUIContextType context, SukiWindow window)
        {
            Group = group;
            Context = context;
            Window = window;
            Title = window.Title;
            Width = window.Width;
            Height = window.Height;
            X = (int)window.Position.X;
            Y = (int)window.Position.Y;
        }

        public override bool Equals(object? obj)
        {
            if(obj == null || GetType() != obj.GetType())
            {
                return false;
            }
            return GetHashCode() == obj.GetHashCode();
        }

        public override int GetHashCode()
        {
            if(_hash == null)
            {
                _hash = $"{Title}@{Context}_{Group}".GetHashCode();
            }
            return _hash.Value;
        }
    }
}
