/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Dock.Model.Core;

namespace CrossExchange.Doyen.Utilities
{
    internal class DockHelper
    {
        internal static IDockable? GetDockable(IDockable parent, string id)
        {
            if (parent.Id == id)
            {
                return parent;
            }
            var mvvmParent = parent as Dock.Model.Mvvm.Core.DockBase;
            if (mvvmParent != null)
            {
                return GetMvvmDockable(mvvmParent, id);
            }
            else
            {
                var avaloniaParent = parent as Dock.Model.Avalonia.Core.DockBase;
                if (avaloniaParent != null)
                {
                    return GetAvaloniaDockable(avaloniaParent, id);
                }
            }
            return null;
        }

        internal static IDockable? GetMvvmDockable(Dock.Model.Mvvm.Core.DockBase parent, string id)
        {
            if (parent.ActiveDockable is IDockable && parent.ActiveDockable.Id == id)
            {
                return parent.ActiveDockable;
            }
            if (parent.VisibleDockables == null || parent.VisibleDockables.Count == 0)
            {
                return null;
            }
            foreach (var dockable in parent.VisibleDockables)
            {
                if (dockable is IDockable && dockable.Id == id)
                {
                    return dockable;
                }
                else
                {
                    var foundDockable = GetDockable(dockable, id);
                    if (foundDockable != null)
                    {
                        return foundDockable;
                    }
                }
            }
            return null;
        }

        internal static IDockable? GetAvaloniaDockable(Dock.Model.Avalonia.Core.DockBase parent, string id)
        {
            if (parent.ActiveDockable is IDockable && parent.ActiveDockable.Id == id)
            {
                return parent.ActiveDockable;
            }
            if (parent.VisibleDockables == null || parent.VisibleDockables.Count == 0)
            {
                return null;
            }
            foreach (var dockable in parent.VisibleDockables)
            {
                if (dockable is IDockable && dockable.Id == id)
                {
                    return dockable;
                }
                else
                {
                    var foundDockable = GetDockable(dockable, id);
                    if (foundDockable != null)
                    {
                        return foundDockable;
                    }
                }
            }
            return null;
        }

        internal static void RemoveDockableMargin(Control parent)
        {
            var dockables = new List<Control>();
            FindChildControlsByName(parent, new List<string>() { "PART_DockableControl", "PART_Title" }, dockables);
            foreach (var dockable in dockables)
            {
                dockable.Margin = new Avalonia.Thickness(0);
            }
        }

        internal static void FindChildControlsByName(Control parent, List<string> names, List<Control> controls)
        {
            foreach (var child in parent.GetVisualChildren())
            {
                if (child is Control control)
                {
                    if (names.Find(c => c == control.Name) != null)
                    {
                        controls.Add(control);
                    }
                    FindChildControlsByName(control, names, controls);
                }
            }
        }
    }
}
