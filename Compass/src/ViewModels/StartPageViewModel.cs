using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class StartPageViewModel : ObservableObject
{
    private readonly ILogger<StartPageViewModel> _logger;
    private readonly IBookmarkService _bookmarkService;
    private readonly IHistoryService _historyService;
    private readonly IReadingListService _readingListService;
    private readonly ITabManager _tabManager;
    private readonly ISettingsService _settings;

    public StartPageViewModel(
        ILogger<StartPageViewModel> logger,
        IBookmarkService bookmarkService,
        IHistoryService historyService,
        IReadingListService readingListService,
        ITabManager tabManager,
        ISettingsService settings)
    {
        _logger = logger;
        _bookmarkService = bookmarkService;
        _historyService = historyService;
        _readingListService = readingListService;
        _tabManager = tabManager;
        _settings = settings;
    }

    [ObservableProperty]
    public partial ObservableCollection<FavoritesItem> Favorites { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<ReadingListItem> ReadingListPreview { get; set; } = new();

    [ObservableProperty]
    public partial PrivacyReportSummary PrivacyReport { get; set; } = new();

    [ObservableProperty]
    public partial string BackgroundImageUrl { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ShowBackground { get; set; } = true;

    [ObservableProperty]
    public partial string Greeting { get; set; } = string.Empty;

    public partial class FavoritesItem : ObservableObject
    {
        public Bookmark Bookmark { get; set; } = null!;
        public byte[]? Thumbnail { get; set; }
        public int Index { get; set; }
    }

    public partial class ReadingListItem : ObservableObject
    {
        public Models.ReadingListItem Item { get; set; } = null!;
        public byte[]? PreviewImage { get; set; }
    }

    public partial class PrivacyReportSummary : ObservableObject
    {
        public int TrackersBlocked { get; set; }
        public int SitesWithTrackers { get; set; }
        public int TrackersBlockedThisWeek { get; set; }
        public double PercentChange { get; set; }
    }

    public async Task LoadAsync()
    {
        UpdateGreeting();
        await LoadFavoritesAsync();
        await LoadReadingListPreviewAsync();
        await LoadPrivacyReportAsync();
    }

    private void UpdateGreeting()
    {
        var hour = DateTime.Now.Hour;
        Greeting = hour switch
        {
            >= 5 and < 12 => "Good morning",
            >= 12 and < 17 => "Good afternoon",
            >= 17 and < 22 => "Good evening",
            _ => "Good night"
        };
    }

    private async Task LoadFavoritesAsync()
    {
        try
        {
            var favoritesFolder = await _bookmarkService.GetFavoritesFolderAsync();
            var bookmarks = favoritesFolder.Bookmarks
                .OrderBy(b => b.Index)
                .Take(12)
                .ToList();

            Favorites.Clear();
            for (int i = 0; i < bookmarks.Count; i++)
            {
                var bookmark = bookmarks[i];
                Favorites.Add(new FavoritesItem
                {
                    Bookmark = bookmark,
                    Index = i
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load favorites");
        }
    }

    private async Task LoadReadingListPreviewAsync()
    {
        try
        {
            var items = await _readingListService.GetReadingListAsync();
            var unread = items.Where(i => !i.IsRead).OrderByDescending(i => i.DateAdded).Take(4).ToList();

            ReadingListPreview.Clear();
            foreach (var item in unread)
            {
                ReadingListPreview.Add(new ReadingListItem { Item = item });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load reading list preview");
        }
    }

    private async Task LoadPrivacyReportAsync()
    {
        try
        {
            // This would come from ContentBlockerService
            PrivacyReport = new PrivacyReportSummary
            {
                TrackersBlocked = 1247,
                SitesWithTrackers = 89,
                TrackersBlockedThisWeek = 234,
                PercentChange = -12.5
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load privacy report");
        }
    }

    [RelayCommand]
    private void OpenFavorite(FavoritesItem item)
    {
        _tabManager.CreateTab(item.Bookmark.Url);
    }

    [RelayCommand]
    private void OpenReadingListItem(ReadingListItem item)
    {
        _tabManager.CreateTab(item.Item.Url);
        _readingListService.MarkAsReadAsync(item.Item.Id, true).GetAwaiter().GetResult();
    }

    [RelayCommand]
    private void OpenPrivacyReport()
    {
        // Navigate to privacy report page
        _tabManager.CreateTab("compass:privacy-report");
    }

    [RelayCommand]
    private void CustomizeStartPage()
    {
        // Show customization options
    }

    [RelayCommand]
    private void AddFavorite()
    {
        // Show add favorite dialog
    }
}