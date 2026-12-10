using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.Models.Layouts;

namespace CrossExchange.Doyen.Views
{
    internal partial class MasterTraderView : UserControl
    {
        private static bool _isInitialized = false;
        public MasterTraderView()
        {
            InitializeComponent();
        }

        protected override void OnGotFocus(GotFocusEventArgs e)
        {
            base.OnGotFocus(e);
            WindowsController.Instance.UpdateFocus(DoyenUIContextType.Trading);
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (!_isInitialized)
            {
                _isInitialized = true;
                LayoutsController.Instance.LoadLayout(nameof(SymbolTabControlLayout));
            }
        }
    }
}