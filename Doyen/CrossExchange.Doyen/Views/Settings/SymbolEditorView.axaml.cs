using Avalonia.Controls;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{

    internal partial class SymbolEditorView : UserControl
    {
        private SymbolEditorViewModel? _viewModel => DataContext as SymbolEditorViewModel;

        public SymbolEditorView()
        {
            InitializeComponent();
        }
    }

}