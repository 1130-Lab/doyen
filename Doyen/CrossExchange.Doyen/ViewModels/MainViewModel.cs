using CommunityToolkit.Mvvm.ComponentModel;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.ViewModels.Utility;
using System;

namespace CrossExchange.Doyen.ViewModels
{
    internal partial class MainViewModel : FontScalableViewModel
    {
        private LoginViewModel? _loginViewModel = new LoginViewModel();
        private DoyenMasterViewModel? _doyenMasterViewModel = new DoyenMasterViewModel();

        [ObservableProperty]
        private object? _currentView;

        public MainViewModel()
        {
            _loginViewModel.OnLoginEvent += LoginView_OnLoginEvent;
            CurrentView = _loginViewModel;
            if (Avalonia.Controls.Design.IsDesignMode)
            {
                return;
            }
        }

        private void LoginView_OnLoginEvent(bool success, string errors)
        {
            if (_loginViewModel == null) throw new InvalidOperationException("LoginViewModel is not initialized.");

            if (success)
            {
                try
                {
                    _loginViewModel.OnLoginEvent -= LoginView_OnLoginEvent;
                    CurrentView = _doyenMasterViewModel;
                    _loginViewModel.Loading = false;
                }
                catch (Exception ex)
                {
                    _loginViewModel.Loading = false;
                    _loginViewModel.LoginSucceeded = false;
                    NotificationController.Instance.ShowToast_NoDependency("Initialization Error", ex.Message, Avalonia.Controls.Notifications.NotificationType.Error);
                }
            }
            else
            {
                _loginViewModel.Loading = false;
                _loginViewModel.LoginSucceeded = false;
                NotificationController.Instance.ShowToast_NoDependency("Login Failed", errors, Avalonia.Controls.Notifications.NotificationType.Error);
            }
        }
    }
}
