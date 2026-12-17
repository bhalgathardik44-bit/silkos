using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Compass.ViewModels;

namespace Compass.Views.Pages;

public sealed partial class ReadingListPage : Page
{
    public ReadingListPage()
    {
        InitializeComponent();
    }

    private void OnReadingListItemTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is Border border && border.Tag is SidebarViewModel.ReadingListItem item)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel mainVm)
            {
                mainVm.TabManager.CreateTab(item.Item.Url);
            }
        }
    }

    private void OnSaveOfflineClick(object sender, RoutedEventArgs e)
    {
        // Save for offline reading
    }

    private void OnDeleteReadingListClick(object sender, RoutedEventArgs e)
    {
        // Delete from reading list
    }
}

// Converters
namespace Compass.Converters
{
    public class WordCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is long count && count > 0)
            {
                return $"{count:N0} words";
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}