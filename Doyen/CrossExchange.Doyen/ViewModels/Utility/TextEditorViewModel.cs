using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.ViewModels.Utility;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class TextEditorViewModel : FontScalableViewModel
    {
        [ObservableProperty]
        private string _text = string.Empty;

        [ObservableProperty]
        private bool _hasChanges = false;

        internal TextEditorViewModel(string defaultText)
        {
            Text = defaultText;
        }
    }
}
