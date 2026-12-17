using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Compass.ViewModels;
using Compass.Converters;

namespace Compass.Controls;

public sealed partial class ToastContainer : UserControl
{
    public NotificationService ViewModel { get; set; } = null!;

    public ToastContainer()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is NotificationService vm)
        {
            ViewModel = vm;
        }
    }

    private void OnToastLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Border border)
        {
            // Animate in
            var storyboard = new Storyboard();
            
            var translateX = new DoubleAnimation
            {
                From = 400,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(350),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(translateX, border.RenderTransform);
            Storyboard.SetTargetProperty(translateX, "TranslateTransform.X");

            var opacity = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(200),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(opacity, border);
            Storyboard.SetTargetProperty(opacity, "Opacity");

            storyboard.Children.Add(translateX);
            storyboard.Children.Add(opacity);
            storyboard.Begin();
        }
    }

    private void OnToastUnloaded(object sender, RoutedEventArgs e)
    {
        // Could animate out here if needed
    }

    private void OnActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is NotificationService.ToastNotification toast)
        {
            toast.Action?.Invoke();
            ViewModel.DismissToast(toast.Id);
        }
    }

    private void OnDismissClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is NotificationService.ToastNotification toast)
        {
            ViewModel.DismissToast(toast.Id);
        }
    }
}

// Additional converters
namespace Compass.Converters
{
    public class ToastTypeToIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value switch
            {
                NotificationService.ToastType.Success => "\uE73E", // Checkmark
                NotificationService.ToastType.Warning => "\uE7BA", // Warning
                NotificationService.ToastType.Error => "\uE783",   // Error
                NotificationService.ToastType.Undo => "\uE7A6",    // Undo
                NotificationService.ToastType.Download => "\uE896", // Download
                NotificationService.ToastType.Permission => "\uE72E", // Lock
                _ => "\uE707" // Info
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class ToastTypeToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value switch
            {
                NotificationService.ToastType.Success => Application.Current.Resources["SuccessBrush"],
                NotificationService.ToastType.Warning => Application.Current.Resources["WarningBrush"],
                NotificationService.ToastType.Error => Application.Current.Resources["ErrorBrush"],
                NotificationService.ToastType.Undo => Application.Current.Resources["PrimaryBrush"],
                NotificationService.ToastType.Download => Application.Current.Resources["PrimaryBrush"],
                NotificationService.ToastType.Permission => Application.Current.Resources["PrimaryBrush"],
                _ => Application.Current.Resources["PrimaryBrush"]
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class IsUndoTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is NotificationService.ToastType type && type == NotificationService.ToastType.Undo 
                ? Visibility.Visible 
                : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}