using Avalonia.Controls;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{
    internal partial class NewsArticleView : UserControl
    {
        private NewsArticleViewModel? _viewModel;

        public NewsArticleView()
        {
            InitializeComponent();
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
            _viewModel = DataContext as NewsArticleViewModel;
            if (_viewModel == null)
                throw new System.Exception("NewsArticleView must have a NewsArticleViewModel as its DataContext.");
        }
    }
}
