/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Text.Json;

namespace CrossExchange.Doyen.Models.Layouts
{
    public class MainWindowLayout : DoyenLayout
    {
        public int X { get; set; }
        public int Y { get; set; }
        public double Width { get; set; } = 1920;
        public double Height { get; set; } = 1080;

        public string? SerializedDock { get; set; }

        public MainWindowLayout()
        {
            Name = nameof(MainWindowLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
