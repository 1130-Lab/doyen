/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Collections.Generic;
using System.ComponentModel;

namespace CrossExchange.Doyen.Models.Layouts
{
    public class BaseGridFilterLayout : DoyenLayout
    {
        public bool GridFilterExpanded { get; set; }
        public string? GridFilter { get; set; }
        public List<GridSortDescriptor>? DataGridSortDescriptions { get; set; }
        public List<GridColumnLayoutDescriptor>? GridColumnLayouts { get; set; }

        public BaseGridFilterLayout()
        {
            Name = nameof(BaseGridFilterLayout);
        }
    }

    public class GridSortDescriptor
    {
        public string? PropertyName { get; set; }
        public ListSortDirection SortDirection { get; set; }
    }

    public class GridColumnLayoutDescriptor
    {
        public string? Header { get; set; }
        public double Index { get; set; }
        public double Width { get; set; }
    }
}
