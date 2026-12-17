using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.ViewModels;
using Compass.Models;

namespace Compass.Views.Pages;

public sealed partial class HistoryPage : Page
{
    public HistoryPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            await vm.StartPageViewModel.LoadDataAsync();
        }
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        // Filter history
    }

    private void OnSearchQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        // Search history
    }

    private void OnFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        // Filter by time range
    }

    private void OnClearHistoryClick(object sender, RoutedEventArgs e)
    {
        var vm = (App.Current as App)?.Services.GetService<ISettingsService>();
        // Show confirmation dialog
    }

    private void OnHistoryItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is HistoryEntry entry)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel vm)
            {
                vm.TabManager.CreateTab(entry.Url);
            }
        }
    }

    private void OnOpenInNewTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item && item.Tag is HistoryEntry entry)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel vm)
            {
                vm.TabManager.CreateTab(entry.Url);
            }
        }
    }

    private void OnOpenInPrivateClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item && item.Tag is HistoryEntry entry)
        {
            var browserService = (App.Current as App)?.Services.GetService<IBrowserService>();
            browserService?.CreateNewWindow(entry.Url, true);
        }
    }

    private void OnCopyLinkClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item && item.Tag is HistoryEntry entry)
        {
            Windows.ApplicationModel.DataTransfer.DataPackage package = new();
            package.SetText(entry.Url);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
        }
    }

    private void OnRemoveFromHistoryClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item && item.Tag is HistoryEntry entry)
        {
            var historyService = (App.Current as App)?.Services.GetService<IHistoryService>();
            historyService?.DeleteHistoryEntryAsync(entry.Id);
        }
    }
}