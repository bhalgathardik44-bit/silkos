using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.ViewModels;

namespace Compass.Views.Pages;

public sealed partial class PrivacyReportPage : Page
{
    public PrivacyReportPage()
    {
        InitializeComponent();
    }

    private void OnUpdateListsClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel mainVm)
        {
            mainVm.ContentBlockerService.UpdateListsAsync().GetAwaiter().GetResult();
        }
    }
}

// Additional view model properties would be needed in StartPageViewModel
// for TrackerCategories and TopTrackers