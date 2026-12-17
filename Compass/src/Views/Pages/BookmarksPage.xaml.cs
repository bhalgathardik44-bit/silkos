using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Compass.ViewModels;

namespace Compass.Views.Pages;

public sealed partial class BookmarksPage : Page
{
    public BookmarksPage()
    {
        InitializeComponent();
    }

    private void OnAddBookmarkClick(object sender, RoutedEventArgs e)
    {
        // Show add bookmark dialog
    }

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        // Show file picker for import
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        // Show file picker for export
    }

    private void OnAddBookmarkToFolderClick(object sender, RoutedEventArgs e)
    {
        // Show add bookmark to specific folder dialog
    }

    private void OnBookmarkItemTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is Border border && border.Tag is SidebarViewModel.BookmarkItem item)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel mainVm)
            {
                mainVm.TabManager.CreateTab(item.Bookmark.Url);
            }
        }
    }

    private void OnEditBookmarkClick(object sender, RoutedEventArgs e)
    {
        // Show edit bookmark dialog
    }

    private void OnDeleteBookmarkClick(object sender, RoutedEventArgs e)
    {
        // Delete bookmark
    }
}

// Converters
namespace Compass.Converters
{
    public class BoolToFavoritesIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "\uE734" : "\uE8A4"; // Star vs Folder
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}