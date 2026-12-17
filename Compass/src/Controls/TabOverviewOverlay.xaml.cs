using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Compass.ViewModels;
using Compass.Converters;

namespace Compass.Controls;

public sealed partial class TabOverviewOverlay : UserControl
{
    public TabOverviewViewModel ViewModel { get; set; } = null!;

    public TabOverviewOverlay()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is TabOverviewViewModel vm)
        {
            ViewModel = vm;
        }
    }

    private void OnSearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape)
        {
            ViewModel.CloseCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        ViewModel.CloseCommand.Execute(null);
    }

    private void OnNewTabGroupClick(object sender, RoutedEventArgs e)
    {
        ViewModel.NewTabGroupCommand.Execute(null);
    }

    private void OnNewTabInGroupClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewViewModel.TabGroupOverview group)
        {
            ViewModel.NewTabInGroupCommand.Execute(group);
        }
    }

    private void OnCloseGroupClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewViewModel.TabGroupOverview group)
        {
            ViewModel.CloseTabGroupCommand.Execute(group);
        }
    }

    private void OnThumbnailPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            if (border.FindName("CloseThumbnailButton") is Button closeBtn)
            {
                closeBtn.Visibility = Visibility.Visible;
            }
            if (border.FindName("DragOverlay") is Border dragOverlay)
            {
                dragOverlay.Visibility = Visibility.Visible;
            }
        }
    }

    private void OnThumbnailPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            if (border.FindName("CloseThumbnailButton") is Button closeBtn)
            {
                closeBtn.Visibility = Visibility.Collapsed;
            }
            if (border.FindName("DragOverlay") is Border dragOverlay)
            {
                dragOverlay.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void OnThumbnailPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        // Handle drag start for tab reordering/tear-off
    }

    private void OnThumbnailPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        // Handle drag end
    }

    private void OnThumbnailTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is Border border && border.Tag is TabOverviewViewModel.TabThumbnail thumbnail)
        {
            ViewModel.ActivateTabCommand.Execute(thumbnail);
        }
    }

    private void OnThumbnailRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        // Show context menu for thumbnail
    }

    private void OnCloseThumbnailClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewViewModel.TabThumbnail thumbnail)
        {
            ViewModel.CloseTabCommand.Execute(thumbnail);
        }
    }
}

// Additional converters
namespace Compass.Converters
{
    public class TabCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is int count ? $"{count} tab{(count != 1 ? "s" : "")}" : "0 tabs";
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}