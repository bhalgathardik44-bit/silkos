using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.ViewModels;
using Compass.Models;

namespace Compass.Views.Pages;

public sealed partial class BookmarksPage : Page
{
    private BookmarkFolder? _selectedFolder;

    public BookmarksPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Initialize
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        // Filter bookmarks
    }

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        // Import bookmarks from HTML
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        // Export bookmarks to HTML
    }

    private void OnNewFolderClick(object sender, RoutedEventArgs e)
    {
        // Create new top-level folder
    }

    private void OnAddBookmarkClick(object sender, RoutedEventArgs e)
    {
        if (_selectedFolder != null)
        {
            // Show add bookmark dialog
        }
    }

    private void OnNewSubFolderClick(object sender, RoutedEventArgs e)
    {
        if (_selectedFolder != null)
        {
            // Create subfolder
        }
    }

    private void OnEditFolderClick(object sender, RoutedEventArgs e)
    {
        // Edit folder
    }

    private void OnDeleteFolderClick(object sender, RoutedEventArgs e)
    {
        // Delete folder
    }

    private void OnOpenBookmarkClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Bookmark bookmark)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel vm)
            {
                vm.TabManager.CreateTab(bookmark.Url);
            }
        }
    }

    private void OnEditBookmarkClick(object sender, RoutedEventArgs e)
    {
        // Edit bookmark
    }

    private void OnDeleteBookmarkClick(object sender, RoutedEventArgs e)
    {
        // Delete bookmark
    }

    private void OnOpenBookmarkFlyoutClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item && item.Tag is Bookmark bookmark)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel vm)
            {
                vm.TabManager.CreateTab(bookmark.Url);
            }
        }
    }

    private void OnOpenInNewTabFlyoutClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item && item.Tag is Bookmark bookmark)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel vm)
            {
                vm.TabManager.CreateTab(bookmark.Url);
            }
        }
    }

    private void OnOpenInPrivateFlyoutClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item && item.Tag is Bookmark bookmark)
        {
            var browserService = (App.Current as App)?.Services.GetService<IBrowserService>();
            browserService?.CreateNewWindow(bookmark.Url, true);
        }
    }

    private void OnEditBookmarkFlyoutClick(object sender, RoutedEventArgs e)
    {
        // Edit bookmark
    }

    private void OnCopyLinkFlyoutClick(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem item && item.Tag is Bookmark bookmark)
        {
            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(bookmark.Url);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
        }
    }

    private void OnDeleteBookmarkFlyoutClick(object sender, RoutedEventArgs e)
    {
        // Delete bookmark
    }
}