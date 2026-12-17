using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Compass.ViewModels;
using Compass.Models;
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
        // Initialize sidebar state
    }

    private void OnFavoriteClick(object sender, RoutedEventArgs e)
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

    private void OnAddBookmarkClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.SidebarViewModel?.AddBookmarkCommand?.Execute(null);
        }
    }

    private void OnAddReadingListClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.SidebarViewModel?.AddToReadingListCommand?.Execute(null);
        }
    }

    private void OnReadingListClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ReadingListItem item)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel vm)
            {
                vm.TabManager.CreateTab(item.Url);
            }
        }
    }

    private void OnMarkReadClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ReadingListItem item)
        {
            ViewModel?.ToggleReadStatusCommand?.Execute(item);
        }
    }

    private void OnRemoveReadingListClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ReadingListItem item)
        {
            ViewModel?.RemoveFromReadingListCommand?.Execute(item.Id);
        }
    }

    private void OnHistoryClick(object sender, RoutedEventArgs e)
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

    private void OnClearHistoryClick(object sender, RoutedEventArgs e)
    {
        ViewModel?.ClearHistoryCommand?.Execute(null);
    }

    private void OnOpenDownloadsClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.TabManager.CreateTab("compass:downloads");
        }
    }

    private void OnPauseDownloadClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel?.PauseDownloadCommand?.Execute(download);
        }
    }

    private void OnResumeDownloadClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel?.ResumeDownloadCommand?.Execute(download);
        }
    }

    private void OnCancelDownloadClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel?.CancelDownloadCommand?.Execute(download);
        }
    }

    private void OnOpenDownloadClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel?.OpenDownloadCommand?.Execute(download);
        }
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.SettingsViewModel.Open();
        }
    }

    private void OnExtensionsClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.TabManager.CreateTab("compass:extensions");
        }
    }

    private void OnResizeManipulation(object sender, ManipulationDeltaRoutedEventArgs e)
    {
        var delta = e.Delta.Translation.X;
        ViewModel?.AdjustWidthCommand?.Execute(-delta);
    }
}

// Additional converters for Sidebar
namespace Compass.Converters
{
    public class ReadTooltipConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "Mark as Unread" : "Mark as Read";
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    public class ReadIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "\uE73E" : "\uE73D"; // Check vs uncheck
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    public class RelativeTimeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is DateTime time)
            {
                var diff = DateTime.UtcNow - time;
                if (diff.TotalMinutes < 1) return "Just now";
                if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
                if (diff.TotalHours < 24) return $"{(int)diff.TotalHours}h ago";
                if (diff.TotalDays < 7) return $"{(int)diff.TotalDays}d ago";
                return time.ToString("MMM d");
            }
            return string.Empty;
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }
}