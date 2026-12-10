/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Threading;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Controllers
{
    internal class TabsController : IDisposable
    {

        private static TabsController? _instance = new Lazy<TabsController>(() => new TabsController()).Value;
        internal static TabsController Instance => _instance ??= new TabsController();

        internal Dictionary<int, List<SymbolTraderViewModel>> TabGroupToTabsTable { get; set; } = new Dictionary<int, List<SymbolTraderViewModel>>();
        internal Dictionary<SymbolTraderViewModel, int> TabToTabGroupTable { get; set; } = new Dictionary<SymbolTraderViewModel, int>();

        private SemaphoreSlim _tablesLock = new SemaphoreSlim(1, 1);

        internal int CurrentTabGroup { get; private set; } = -1;

        internal int AddTab(SymbolTraderViewModel tab)
        {
            int group = TabToTabGroupTable.Count;
            AddTab(group, tab);
            return group;
        }

        internal void AddTab(int group, SymbolTraderViewModel tab)
        {
            if (tab == null) throw new ArgumentNullException(nameof(tab), "Tab cannot be null.");
            _tablesLock.Wait();
            try
            {
                tab.OnVisibleEvent += Tab_GotFocus;
                if (!TabGroupToTabsTable.ContainsKey(group))
                {
                    TabGroupToTabsTable[group] = new List<SymbolTraderViewModel>();
                }
                if (!TabToTabGroupTable.ContainsKey(tab))
                {
                    TabGroupToTabsTable[group].Add(tab);
                    TabToTabGroupTable.Add(tab, group);
                }
                else
                {
                    // If the window is already in a group, remove it from that group
                    int oldGroup = TabToTabGroupTable[tab];
                    if (oldGroup != group)
                    {
                        TabGroupToTabsTable[oldGroup].Remove(tab);
                        TabGroupToTabsTable[group].Add(tab);
                        TabToTabGroupTable[tab] = group;
                    }
                }
            }
            finally
            {
                _tablesLock.Release();
            }
        }

        private void Tab_GotFocus(SymbolTraderViewModel sender)
        {
            if (sender == null) throw new ArgumentNullException(nameof(sender), "Sender cannot be null.");
            if (sender is not SymbolTraderViewModel) throw new ArgumentException("Sender must be of type SymbolTraderView.", nameof(sender));
            CurrentTabGroup = TabToTabGroupTable[sender];
        }

        internal void RemoveTab(SymbolTraderViewModel tab)
        {
            _tablesLock.Wait();
            try
            {
                tab.OnVisibleEvent -= Tab_GotFocus;
                if (TabToTabGroupTable.ContainsKey(tab))
                {
                    if (tab == null) throw new InvalidOperationException("Tab cannot be null.");
                    int group = TabToTabGroupTable[tab];
                    TabGroupToTabsTable[group].Remove(tab);
                    TabToTabGroupTable.Remove(tab);
                }
            }
            finally
            {
                _tablesLock.Release();
            }
        }

        public void Dispose()
        {
            foreach(var tabGroup in TabGroupToTabsTable.Values)
            {
                foreach (var tab in tabGroup)
                {
                    tab.OnVisibleEvent -= Tab_GotFocus;
                }
            }
        }
    }
}
