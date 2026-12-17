using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Compass.ViewModels;
using Compass.Converters;

namespace Compass.Controls;

public sealed partial class DownloadPopover : UserControl
{
    public IDownloadService ViewModel { get; set; } = null!;

    public DownloadPopover()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is IDownloadService vm)
        {
            ViewModel = vm;
        }
    }

    private void OnPauseResumeClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Models.DownloadItem download)
        {
            if (download.State == Models.DownloadState.InProgress)
                ViewModel.PauseDownload(download);
            else if (download.State == Models.DownloadState.Paused)
                ViewModel.ResumeDownload(download);
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Models.DownloadItem download)
        {
            ViewModel.CancelDownload(download);
        }
    }

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Models.DownloadItem download)
        {
            ViewModel.OpenDownload(download);
        }
    }

    private void OnShowInFolderClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Models.DownloadItem download)
        {
            ViewModel.ShowInFolder(download);
        }
    }

    private void OnRetryClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Models.DownloadItem download)
        {
            // Retry download
            ViewModel.StartDownloadAsync(download.Url, download.FileName, download.Referrer).GetAwaiter().GetResult();
        }
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Models.DownloadItem download)
        {
            ViewModel.RemoveDownload(download);
        }
    }

    private void OnClearCompletedClick(object sender, RoutedEventArgs e)
    {
        ViewModel.ClearCompletedDownloads();
    }

    private void OnShowAllClick(object sender, RoutedEventArgs e)
    {
        // Navigate to downloads page
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.TabManager.CreateTab("compass:downloads");
        }
    }
}

// Additional converters
namespace Compass.Converters
{
    public class DownloadCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is int count && count > 0)
            {
                return $" ({count} active)";
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class MimeTypeToIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is string mime)
            {
                if (mime.StartsWith("image/")) return "\uE749"; // Image
                if (mime.StartsWith("video/")) return "\uE714"; // Video
                if (mime.StartsWith("audio/")) return "\uE7D0"; // Audio
                if (mime.StartsWith("application/pdf")) return "\uE7A1"; // PDF
                if (mime.StartsWith("application/zip") || mime.StartsWith("application/x-")) return "\uE7BF"; // Archive
                if (mime.StartsWith("text/")) return "\uE70F"; // Document
            }
            return "\uE739"; // File
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class IsInProgressConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is Models.DownloadState state && (state == Models.DownloadState.InProgress || state == Models.DownloadState.Pending)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class PauseResumeTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is Models.DownloadState state && state == Models.DownloadState.InProgress ? "Pause" : "Resume";
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class IsPausableConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is Models.DownloadState state && (state == Models.DownloadState.InProgress || state == Models.DownloadState.Paused)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class IsCancellableConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is Models.DownloadState state && (state == Models.DownloadState.InProgress || state == Models.DownloadState.Pending || state == Models.DownloadState.Paused)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class IsCompletedConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is Models.DownloadState state && state == Models.DownloadState.Completed
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class IsFailedConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is Models.DownloadState state && state == Models.DownloadState.Failed
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class IsRemovableConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is Models.DownloadState state && (state == Models.DownloadState.Completed || state == Models.DownloadState.Failed || state == Models.DownloadState.Cancelled)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class RecentCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is int count ? $"{count} recent download{(count != 1 ? "s" : "")}" : "No recent downloads";
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}