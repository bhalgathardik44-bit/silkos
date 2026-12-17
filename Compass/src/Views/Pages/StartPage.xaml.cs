using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Compass.ViewModels;
using Compass.Converters;

namespace Compass.Views.Pages;

public sealed partial class StartPage : Page
{
    public StartPageViewModel ViewModel { get; set; } = null!;

    public StartPage()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private async void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is StartPageViewModel vm)
        {
            ViewModel = vm;
            await ViewModel.LoadAsync();
        }
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (ViewModel != null)
        {
            await ViewModel.LoadAsync();
        }
    }

    private void OnSearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel mainVm)
            {
                mainVm.SmartSearchViewModel.Query = StartPageSearchBox.Text;
                mainVm.SmartSearchViewModel.SubmitQueryCommand.Execute(null);
            }
            e.Handled = true;
        }
    }

    private void OnFavoritePointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            // Subtle scale animation
            var storyboard = new Storyboard();
            var scaleX = new DoubleAnimation { From = 1, To = 1.02, Duration = TimeSpan.FromMilliseconds(150), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var scaleY = new DoubleAnimation { From = 1, To = 1.02, Duration = TimeSpan.FromMilliseconds(150), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            
            Storyboard.SetTarget(scaleX, border.RenderTransform);
            Storyboard.SetTargetProperty(scaleX, "CompositeTransform.ScaleX");
            Storyboard.SetTarget(scaleY, border.RenderTransform);
            Storyboard.SetTargetProperty(scaleY, "CompositeTransform.ScaleY");
            
            storyboard.Begin();
        }
    }

    private void OnFavoritePointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            var storyboard = new Storyboard();
            var scaleX = new DoubleAnimation { From = 1.02, To = 1, Duration = TimeSpan.FromMilliseconds(200), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var scaleY = new DoubleAnimation { From = 1.02, To = 1, Duration = TimeSpan.FromMilliseconds(200), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            
            Storyboard.SetTarget(scaleX, border.RenderTransform);
            Storyboard.SetTargetProperty(scaleX, "CompositeTransform.ScaleX");
            Storyboard.SetTarget(scaleY, border.RenderTransform);
            Storyboard.SetTargetProperty(scaleY, "CompositeTransform.ScaleY");
            
            storyboard.Begin();
        }
    }

    private void OnFavoriteTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is Border border && border.Tag is StartPageViewModel.FavoritesItem item)
        {
            ViewModel.OpenFavoriteCommand.Execute(item);
        }
    }

    private void OnCustomizeClick(object sender, RoutedEventArgs e)
    {
        ViewModel.CustomizeStartPageCommand.Execute(null);
    }

    private void OnPrivacyReportClick(object sender, RoutedEventArgs e)
    {
        ViewModel.OpenPrivacyReportCommand.Execute(null);
    }

    private void OnViewAllReadingListClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel mainVm)
        {
            mainVm.TabManager.CreateTab("compass:reading-list");
        }
    }
}

// Additional converters
namespace Compass.Converters
{
    public class IntToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is int i && i > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class PrivacyReportTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is int count)
            {
                return $"{count:N0} trackers blocked across {89} websites";
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}