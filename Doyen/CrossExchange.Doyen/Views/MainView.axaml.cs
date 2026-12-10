using Avalonia.Controls;
using Avalonia.Interactivity;
using CrossExchange.Doyen.Controllers;

namespace CrossExchange.Doyen.Views
{
    internal partial class MainView : UserControl
    {
        public MainView()
        {
            InitializeComponent();
        }

        protected override async void OnUnloaded(RoutedEventArgs e)
        {
            AppController.Instance.IsClosing = true;
            if (AppController.Instance.LoggedIn)
            {
                LayoutsController.Instance.Save();
                ConfigurationController.Instance.SaveConfiguration();
                AccountsController.Instance.SaveAccounts();
            }
            AppController.Instance.AppCancellationTokenSource.Cancel();
            base.OnUnloaded(e);
            if (ConfigurationController.Instance.AppConfiguration.UsageDataCollection)
            {
                await AppController.Instance.CommunityApi.EndUserSessionAsync(AppController.Instance.SessionId);
            }
        }
    }
}