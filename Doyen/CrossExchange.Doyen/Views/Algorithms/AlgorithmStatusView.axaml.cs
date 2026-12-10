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