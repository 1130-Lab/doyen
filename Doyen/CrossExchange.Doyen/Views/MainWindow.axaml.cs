using Avalonia.Styling;
using CrossExchange.Doyen.Controllers;
using CrossExchange.Doyen.Models;
using CrossExchange.Doyen.ViewModels;
using CrossExchange.Doyen.Services;
using SukiUI;
using SukiUI.Controls;
using System;

namespace CrossExchange.Doyen.Views
{
    internal partial class MainWindow : SukiWindow
    {
        internal static MainWindow? Instance { get; private set; }
        internal MainWindowModel? ViewModel => Instance?.DataContext as MainWindowModel;
        internal MainViewModel? MainViewModel => Content as MainViewModel;

        public MainWindow()
        {
            InitializeComponent();
            Instance = this;
            DoyenWindow mainWindow = new DoyenWindow(0, DoyenUIContextType.Global, this);
            mainWindow.Title = $"{AppController.Instance.ApplicationName} Edition - v{AppController.Instance.ApplicationVersion}";
            SukiTheme.GetInstance().ChangeBaseTheme(ThemeVariant.Dark);
            AppController.Instance.MainWindow = this;
            if(MainViewModel == null) throw new InvalidOperationException("MainViewModel is not initialized.");
            WindowsController.Instance.AddWindow(0, mainWindow);
            
            HotkeyService.Instance.AttachToMainWindow(this);
            
            Closing += (s, e) =>
            {
                HotkeyService.Instance.Dispose();
            };
        }
    }
}