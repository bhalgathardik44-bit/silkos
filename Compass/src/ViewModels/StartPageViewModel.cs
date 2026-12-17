using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml.Media.Imaging;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class StartPageViewModel : ObservableObject
{
    private readonly ILogger<StartPageViewModel> _logger;
    private readonly IHistoryService _historyService;
    private readonly IBookmarkService _bookmarkService;
    private readonly IReadingListService _readingListService;
    private readonly ITabManager _tabManager;
    private readonly ISettingsService _settings;

    public StartPageViewModel(
        ILogger<StartPageViewModel> logger,
        IHistoryService historyService,
        IBookmarkService bookmarkService,
        IReadingListService readingListService,
        ITabManager tabManager,
        ISettingsService settings)
    {
        _logger = logger;
        _historyService = historyService;
        _bookmarkService = bookmarkService;
        _readingListService = readingListService;
        _tabManager = tabManager;
        _settings = settings;

        LoadDataAsync().GetAwaiter().GetResult();
    }

    [ObservableProperty]
    public partial ObservableCollection<StartPageSection> Sections { get; set; } = new();

    [ObservableProperty]
    public partial string SearchQuery { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime CurrentDate { get; set; } = DateTime.Now;

    public void Refresh()
    {
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var history = await _historyService.GetHistoryAsync(limit: 20);
        var bookmarks = await _bookmarkService.GetFavoritesFolderAsync();
        var readingList = await _readingListService.GetReadingListAsync();

        var sections = new List<StartPageSection>
        {
            new StartPageSection
            {
                Title = "Favorites",
                Icon = "\uE734",
                Items = bookmarks.Bookmarks
                    .Take(8)
                    .Select(b => new StartPageItem
                    {
                        Title = b.Title,
                        Url = b.Url,
                        FaviconUrl = b.FaviconUrl,
                        Type = StartPageItemType.Bookmark
                    })
                    .ToList()
            },
            new StartPageSection
            {
                Title = "Recent History",
                Icon = "\uE81C",
                Items = history
                    .Where(h => !h.Url.StartsWith("compass:"))
                    .Take(10)
                    .Select(h => new StartPageItem
                    {
                        Title = h.Title,
                        Url = h.Url,
                        FaviconUrl = $"https://www.google.com/s2/favicons?domain={new Uri(h.Url).Host}",
                        Type = StartPageItemType.History,
                        Subtitle = GetRelativeTime(h.VisitTime)
                    })
                    .ToList()
            },
            new StartPageSection
            {
                Title = "Reading List",
                Icon = "\uE70C",
                Items = readingList
                    .Where(r => !r.IsRead)
                    .Take(6)
                    .Select(r => new StartPageItem
                    {
                        Title = r.Title,
                        Url = r.Url,
                        FaviconUrl = $"https://www.google.com/s2/favicons?domain={new Uri(r.Url).Host}",
                        Type = StartPageItemType.ReadingList,
                        Subtitle = $"~{r.EstimatedReadingTimeMinutes} min read"
                    })
                    .ToList()
            },
            new StartPageSection
            {
                Title = "Frequently Visited",
                Icon = "\uE8A4",
                Items = history
                    .Where(h => !h.Url.StartsWith("compass:"))
                    .GroupBy(h => new Uri(h.Url).Host)
                    .OrderByDescending(g => g.Count())
                    .Take(8)
                    .Select(g => new StartPageItem
                    {
                        Title = g.Key,
                        Url = $"https://{g.Key}",
                        FaviconUrl = $"https://www.google.com/s2/favicons?domain={g.Key}",
                        Type = StartPageItemType.Frequent,
                        Subtitle = $"{g.Count()} visits"
                    })
                    .ToList()
            }
        };

        Sections.Clear();
        foreach (var section in sections.Where(s => s.Items.Count > 0))
        {
            Sections.Add(section);
        }
    }

    private string GetRelativeTime(DateTime time)
    {
        var diff = DateTime.UtcNow - time;
        if (diff.TotalMinutes < 1) return "Just now";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
        if (diff.TotalHours < 24) return $"{(int)diff.TotalHours}h ago";
        if (diff.TotalDays < 7) return $"{(int)diff.TotalDays}d ago";
        return time.ToString("MMM d");
    }

    [RelayCommand]
    private void NavigateToUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        _tabManager.CreateTab(url);
    }

    [RelayCommand]
    private void AddToReadingList(string url, string title)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        _ = _readingListService.AddToReadingListAsync(url, title);
    }

    [RelayCommand]
    private void RemoveFromReadingList(long id)
    {
        _ = _readingListService.DeleteReadingListItemAsync(id);
        Refresh();
    }
}

public partial class StartPageSection : ObservableObject
{
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public List<StartPageItem> Items { get; set; } = new();
}

public partial class StartPageItem : ObservableObject
{
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? FaviconUrl { get; set; }
    public StartPageItemType Type { get; set; }
    public string? Subtitle { get; set; }
}

public enum StartPageItemType
{
    Bookmark,
    History,
    ReadingList,
    Frequent
}