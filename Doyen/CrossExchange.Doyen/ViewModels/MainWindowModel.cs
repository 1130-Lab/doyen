using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels.Utility;
using SukiUI.Dialogs;
using SukiUI.Toasts;
using System;
using System.Reflection;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class MainWindowModel : FontScalableViewModel
    {
        [ObservableProperty]
        private SukiToastManager? _toastManager = new SukiToastManager();

        [ObservableProperty]
        private SukiDialogManager? _dialogManager = new SukiDialogManager();

        public MainWindowModel()
        {
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
        }
    }
}
