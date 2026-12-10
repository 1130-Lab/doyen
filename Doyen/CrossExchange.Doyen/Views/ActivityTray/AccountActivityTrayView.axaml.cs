using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models.Layouts;
using CrossExchange.Doyen.Utilities;
using CrossExchange.Doyen.ViewModels;

namespace CrossExchange.Doyen.Views
{
    internal partial class AccountActivityTrayView : UserControl, IDisposable
    {
        private AccountActivityTrayViewModel? _viewModel => DataContext as AccountActivityTrayViewModel;

        public AccountActivityTrayView()
        {
            InitializeComponent();
        }

        protected override void OnGotFocus(GotFocusEventArgs e)
        {
            base.OnGotFocus(e);
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (_viewModel == null)
                throw new Exception("OrderHistoryView must have a OrderHistoryViewModel as its DataContext.");
            if (!LayoutsController.Instance.LoadLayout(nameof(AccountActivityTrayLayout)))
            {
                _viewModel.InitializeLayout();
            }
            _viewModel.DockableAddedEvent += _viewModel_DockableAddedEvent;
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            DockHelper.RemoveDockableMargin(this);
        }

        private void _viewModel_DockableAddedEvent(object sender, Dock.Model.Core.Events.DockableAddedEventArgs args)
        {
            DockHelper.RemoveDockableMargin(this);
        }

        public void Dispose()
        {
            DataContext = null;
        }
    }
}
