using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class SidebarViewModel : ObservableObject
{
    private readonly ILogger<SidebarViewModel> _logger;
    private readonly IBookmarkService _bookmarkService;
    private readonly IHistoryService _historyService;
    private readonly IReadingListService _readingListService;
    private readonly IDownloadService _downloadService;
    private readonly ITabManager _tabManager;

    public SidebarViewModel(
        ILogger<SidebarViewModel> logger,
        IBookmarkService bookmarkService,
        IHistoryService historyService,
        IReadingListService readingListService,
        IDownloadService downloadService,
        ITabManager tabManager)
    {
        _logger = logger;
        _bookmarkService = bookmarkService;
        _historyService = historyService;
        _readingListService = readingListService;
        _downloadService = downloadService;
        _tabManager = tabManager;

        _ = LoadDataAsync();
    }

    public void Initialize(Sidebar sidebar)
    {
        // Initialize sidebar
    }

    [ObservableProperty]
    public partial ObservableCollection<BookmarkFolder> BookmarkTree { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<ReadingListItem> ReadingList { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<HistoryEntry> RecentHistory { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<DownloadItem> RecentDownloads { get; set; } = new();

    [ObservableProperty]
    public partial double Width { get; set; } = 280;

    public IEnumerable<Bookmark> Favorites => BookmarkTree.FirstOrDefault()?.Bookmarks ?? Array.Empty<Bookmark>();

    private async Task LoadDataAsync()
    {
        try
        {
            var bookmarks = await _bookmarkService.GetBookmarkTreeAsync();
            BookmarkTree.Clear();
            foreach (var b in bookmarks) BookmarkTree.Add(b);

            var history = await _historyService.GetHistoryAsync(limit: 50);
            RecentHistory.Clear();
            foreach (var h in history) RecentHistory.Add(h);

            var readingList = await _readingListService.GetReadingListAsync();
            ReadingList.Clear();
            foreach (var r in readingList.Where(r => !r.IsRead).Take(20)) ReadingList.Add(r);

            RecentDownloads.Clear();
            foreach (var d in _downloadService.RecentDownloads.Take(10)) RecentDownloads.Add(d);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load sidebar data");
        }
    }

    public void Refresh()
    {
        _ = LoadDataAsync();
    }

    [RelayCommand]
    private void AdjustWidth(double delta)
    {
        Width = Math.Clamp(Width + delta, 200, 400);
    }

    [RelayCommand]
    private void CommitWidth()
    {
        // Save to settings
    }

    [RelayCommand]
    private void AddBookmark()
    {
        // Show add bookmark dialog
    }

    [RelayCommand]
    private void AddToReadingList()
    {
        var tab = _tabManager.ActiveTab;
        if (tab != null)
        {
            _ = _readingListService.AddToReadingListAsync(tab.Url, tab.Title);
        }
    }

    [RelayCommand]
    private void ToggleReadStatus(ReadingListItem item)
    {
        _ = _readingListService.MarkAsReadAsync(item.Id, !item.IsRead);
    }

    [RelayCommand]
    private void RemoveFromReadingList(long id)
    {
        _ = _readingListService.DeleteReadingListItemAsync(id);
        Refresh();
    }

    [RelayCommand]
    private void ClearHistory()
    {
        _ = _historyService.ClearAllHistoryAsync();
        Refresh();
    }

    [RelayCommand]
    private void PauseDownload(DownloadItem download)
    {
        _downloadService.PauseDownload(download);
    }

    [RelayCommand]
    private void ResumeDownload(DownloadItem download)
    {
        _downloadService.ResumeDownload(download);
    }

    [RelayCommand]
    private void CancelDownload(DownloadItem download)
    {
        _downloadService.CancelDownload(download);
    }

    [RelayCommand]
    private void OpenDownload(DownloadItem download)
    {
        _downloadService.OpenDownload(download);
    }
}