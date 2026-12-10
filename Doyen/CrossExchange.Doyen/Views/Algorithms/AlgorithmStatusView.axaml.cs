/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using Avalonia.Collections;
using Avalonia.Controls;
using System.Linq;

namespace CrossExchange.Doyen.Views
{
    public partial class AlgorithmStatusView : GridFilterUserControl
    {
        public AlgorithmStatusView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            DataGrids.Add(dg_Orders);
            DataGrids.Add(dg_Subscriptions);
            ApplyDefaultSort();
        }

        private void ApplyDefaultSort()
        {
            DataGridSortDescription? realSortDescriptionBid = dg_Orders.CollectionView.SortDescriptions.FirstOrDefault(t => t.PropertyPath.Equals("OrderTime"));
            realSortDescriptionBid = DataGridSortDescription.FromPath("OrderTime", System.ComponentModel.ListSortDirection.Descending);
            dg_Orders.CollectionView.SortDescriptions.Add(realSortDescriptionBid);
        }
    }
}