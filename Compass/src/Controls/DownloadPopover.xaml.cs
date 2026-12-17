using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.Models;
using Compass.Services;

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

    private void OnPauseClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel.PauseDownload(download);
        }
    }

    private void OnResumeClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel.ResumeDownload(download);
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel.CancelDownload(download);
        }
    }

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel.OpenDownload(download);
        }
    }

    private void OnShowInFolderClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel.ShowInFolder(download);
        }
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DownloadItem download)
        {
            ViewModel.RemoveDownload(download);
        }
    }
}