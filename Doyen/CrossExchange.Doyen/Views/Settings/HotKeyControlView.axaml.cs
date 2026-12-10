using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using CrossExchange.Doyen.ViewModels;
using System;

namespace CrossExchange.Doyen.Views
{
    internal partial class HotKeySettingControlView : UserControl, IDisposable
    {
        internal HotKeyControlViewModel? ViewModel => DataContext as HotKeyControlViewModel;

        public HotKeySettingControlView()
        {
            InitializeComponent();
        }

        public void Dispose()
        {
            if (ViewModel != null)
            {
                ViewModel.Dispose();
            }
        }
    }
}