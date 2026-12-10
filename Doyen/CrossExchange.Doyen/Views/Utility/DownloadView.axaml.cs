using Avalonia.Controls;
using CrossExchange.Doyen.ViewModels;
namespace CrossExchange.Doyen.Views;

public partial class DownloadView : UserControl
{
    public DownloadView()
    {
        InitializeComponent();
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        if(DataContext is DownloadViewModel vm)
        {
            vm.HideView = () =>
            {
                this.IsVisible = false;
            };
            vm.ShowView = () =>
            {
                this.IsVisible = true;
            };
        }
    }
}