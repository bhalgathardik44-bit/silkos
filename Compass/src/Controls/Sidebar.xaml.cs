using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Compass.ViewModels;
using Compass.Converters;

namespace Compass.Controls;

public sealed partial class Sidebar : UserControl
{
    public SidebarViewModel ViewModel { get; set; } = null!;

    public Sidebar()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is SidebarViewModel vm)
        {
            ViewModel = vm;
        }
    }

    public void Initialize(Sidebar sidebar)
    {
        // Initialize sidebar
    }

    private void OnSearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            ViewModel.SearchCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Windows.System.VirtualKey.Escape)
        {
            ViewModel.ClearSearchCommand.Execute(null);
            SearchBox.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
            e.Handled = true;
        }
    }

    private void OnTabPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Grid grid)
        {
            grid.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
            if (grid.FindName("CloseTabButton") is Button closeBtn)
            {
                closeBtn.Visibility = Visibility.Visible;
            }
        }
    }

    private void OnTabPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Grid grid)
        {
            if (grid.FindName("CloseTabButton") is Button closeBtn)
            {
                closeBtn.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void OnTabRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        // Show context menu for tab
    }

    private void OnCloseTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SidebarViewModel.TabItem tabItem)
        {
            ViewModel.CloseTabCommand.Execute(tabItem);
        }
    }

    private void OnTabGroupMoreClick(object sender, RoutedEventArgs e)
    {
        // Show context menu for tab group
    }

    private void OnBookmarkMoreClick(object sender, RoutedEventArgs e)
    {
        // Show context menu for bookmark folder
    }

    private void OnBookmarkItemMoreClick(object sender, RoutedEventArgs e)
    {
        // Show context menu for bookmark item
    }

    private void OnReadingListMoreClick(object sender, RoutedEventArgs e)
    {
        // Show context menu for reading list item
    }

    private void OnClearHistoryClick(object sender, RoutedEventArgs e)
    {
        ViewModel.ClearHistoryCommand.Execute(null);
    }

    private void OnImportBookmarksClick(object sender, RoutedEventArgs e)
    {
        ViewModel.ImportBookmarksCommand.Execute(null);
    }
}

// Additional converters
namespace Compass.Converters
{
    public class ActiveTabForegroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true 
                ? Application.Current.Resources["PrimaryBrush"] 
                : Application.Current.Resources["OnSurfaceBrush"];
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToRotationConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? 90 : 0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class ReadingTimeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is int minutes && minutes > 0)
            {
                return $"{minutes} min read";
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}