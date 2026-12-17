using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Compass.ViewModels;

namespace Compass.Views.Pages;

public sealed partial class HistoryPage : Page
{
    public HistoryPage()
    {
        InitializeComponent();
    }

    private void OnClearHistoryClick(object sender, RoutedEventArgs e)
    {
        // Show confirmation dialog and clear history
    }

    private void OnHistoryItemTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is Border border && border.Tag is SidebarViewModel.HistoryItem item)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel mainVm)
            {
                mainVm.TabManager.CreateTab(item.Entry.Url);
            }
        }
    }
}