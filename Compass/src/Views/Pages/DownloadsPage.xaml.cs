using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.ViewModels;
using Compass.Models;

namespace Compass.Views.Pages;

public sealed partial class DownloadsPage : Page
{
    public DownloadsPage()
    {
        InitializeComponent();
    }

    private void OnClearCompletedClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel mainVm)
        {
            mainVm.DownloadService.ClearCompletedDownloads();
        }
    }

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel mainVm)
            {
                mainVm.DownloadService.OpenDownload(download);
            }
        }
    }

    private void OnShowInFolderClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel mainVm)
            {
                mainVm.DownloadService.ShowInFolder(download);
            }
        }
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel mainVm)
            {
                mainVm.DownloadService.RemoveDownload(download);
            }
        }
    }
}