using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class SmartSearchViewModel : ObservableObject
{
    private readonly ILogger<SmartSearchViewModel> _logger;
    private readonly IHistoryService _historyService;
    private readonly IBookmarkService _bookmarkService;
    private readonly ITabManager _tabManager;
    private readonly IReadingListService _readingListService;
    private readonly ISettingsService _settings;
    private readonly IFaviconService _faviconService;
    private Tab? _currentTab;
    private CancellationTokenSource? _suggestionCts;

    public SmartSearchViewModel(
        ILogger<SmartSearchViewModel> logger,
        IHistoryService historyService,
        IBookmarkService bookmarkService,
        ITabManager tabManager,
        IReadingListService readingListService,
        ISettingsService settings,
        IFaviconService faviconService)
    {
        _logger = logger;
        _historyService = historyService;
        _bookmarkService = bookmarkService;
        _tabManager = tabManager;
        _readingListService = readingListService;
        _settings = settings;
        _faviconService = faviconService;
    }

    public void Initialize()
    {
        _tabManager.ActiveTabChanged += OnActiveTabChanged;
    }

    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DisplayText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsFocused { get; set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    [ObservableProperty]
    public partial bool ShowSuggestions { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<SearchSuggestion> Suggestions { get; set; } = new();

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    public partial class SearchSuggestion : ObservableObject
    {
        public string Text { get; set; } = string.Empty;
        public string? Subtext { get; set; }
        public string? Icon { get; set; }
        public SuggestionType Type { get; set; }
        public string? Url { get; set; }
        public Action? Action { get; set; }
    }

    public enum SuggestionType
    {
        History,
        Bookmark,
        OpenTab,
        ReadingList,
        SearchEngine,
        SearchQuery
    }

    private void OnActiveTabChanged(object? sender, TabChangedEventArgs e)
    {
        _currentTab = e.NewTab;
        UpdateForTab(e.NewTab);
    }

    public void UpdateForTab(Tab? tab)
    {
        _currentTab = tab;
        
        if (tab == null)
        {
            DisplayText = string.Empty;
            return;
        }

        if (IsFocused)
        {
            DisplayText = tab.Url;
        }
        else
        {
            DisplayText = GetDisplayUrl(tab.Url);
        }
    }

    private string GetDisplayUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            if (uri.Scheme == "compass")
            {
                return "Start Page";
            }
            return uri.Host;
        }
        catch
        {
            return url;
        }
    }

    partial void OnQueryChanged(string value)
    {
        _suggestionCts?.Cancel();
        _suggestionCts = new CancellationTokenSource();
        
        if (_settings.SearchSuggestionsEnabled && !string.IsNullOrWhiteSpace(value))
        {
            _ = UpdateSuggestionsAsync(value, _suggestionCts.Token);
        }
        else
        {
            Suggestions.Clear();
            ShowSuggestions = false;
        }
    }

    partial void OnIsFocusedChanged(bool value)
    {
        IsExpanded = value;
        
        if (value && _currentTab != null)
        {
            DisplayText = _currentTab.Url;
            if (!string.IsNullOrWhiteSpace(Query))
            {
                _ = UpdateSuggestionsAsync(Query, CancellationToken.None);
            }
        }
        else if (_currentTab != null)
        {
            DisplayText = GetDisplayUrl(_currentTab.Url);
            ShowSuggestions = false;
        }
    }

    private async Task UpdateSuggestionsAsync(string query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            ShowSuggestions = false;
            return;
        }

        IsLoading = true;
        try
        {
            var newSuggestions = new List<SearchSuggestion>();

            // History suggestions
            var history = await _historyService.SearchHistoryAsync(query, 5);
            foreach (var entry in history)
            {
                var favicon = await _faviconService.GetFaviconForDomainAsync(new Uri(entry.Url).Host);
                newSuggestions.Add(new SearchSuggestion
                {
                    Text = entry.Title,
                    Subtext = entry.Url,
                    Icon = "\uE81C",
                    Type = SuggestionType.History,
                    Url = entry.Url,
                    Action = () => _tabManager.CreateTab(entry.Url)
                });
            }

            // Bookmark suggestions
            var bookmarks = await _bookmarkService.GetBookmarkTreeAsync();
            var flatBookmarks = FlattenBookmarks(bookmarks);
            foreach (var bookmark in flatBookmarks.Where(b => 
                b.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                b.Url.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(5))
            {
                newSuggestions.Add(new SearchSuggestion
                {
                    Text = bookmark.Title,
                    Subtext = bookmark.Url,
                    Icon = bookmark.IsFavorite ? "\uE734" : "\uE8A4",
                    Type = SuggestionType.Bookmark,
                    Url = bookmark.Url,
                    Action = () => _tabManager.CreateTab(bookmark.Url)
                });
            }

            // Open tab suggestions
            foreach (var tab in _tabManager.Tabs.Where(t => 
                t.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                t.Url.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(3))
            {
                newSuggestions.Add(new SearchSuggestion
                {
                    Text = tab.Title,
                    Subtext = "Open tab",
                    Icon = "\uE739",
                    Type = SuggestionType.OpenTab,
                    Url = tab.Url,
                    Action = () => _tabManager.ActivateTab(tab)
                });
            }

            // Reading List suggestions
            var readingList = await _readingListService.GetReadingListAsync();
            foreach (var item in readingList.Where(i => 
                i.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.Url.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(3))
            {
                newSuggestions.Add(new SearchSuggestion
                {
                    Text = item.Title,
                    Subtext = "Reading List",
                    Icon = "\uE70C",
                    Type = SuggestionType.ReadingList,
                    Url = item.Url,
                    Action = () => _tabManager.CreateTab(item.Url)
                });
            }

            // Search engine suggestion
            newSuggestions.Add(new SearchSuggestion
            {
                Text = $"Search for \"{query}\"",
                Subtext = _settings.DefaultSearchEngine,
                Icon = "\uE721",
                Type = SuggestionType.SearchEngine,
                Action = () => PerformSearch(query)
            });

            Suggestions.Clear();
            foreach (var s in newSuggestions)
            {
                Suggestions.Add(s);
            }

            ShowSuggestions = Suggestions.Count > 0;
        }
        catch (OperationCanceledException)
        {
            // Ignore
        }
        finally
        {
            IsLoading = false;
        }
    }

    private IEnumerable<Bookmark> FlattenBookmarks(IEnumerable<BookmarkFolder> folders)
    {
        foreach (var folder in folders)
        {
            foreach (var bookmark in folder.Bookmarks)
            {
                yield return bookmark;
            }
            foreach (var bookmark in FlattenBookmarks(folder.Children))
            {
                yield return bookmark;
            }
        }
    }

    [RelayCommand]
    private void SubmitQuery()
    {
        if (string.IsNullOrWhiteSpace(Query)) return;

        var url = Query.Trim();
        
        if (IsValidUrl(url))
        {
            if (!url.StartsWith("http://") && !url.StartsWith("https://") && !url.StartsWith("compass:"))
            {
                url = "https://" + url;
            }
            _currentTab?.Navigate(url);
        }
        else
        {
            PerformSearch(url);
        }

        ShowSuggestions = false;
        IsFocused = false;
    }

    [RelayCommand]
    private void SelectSuggestion(SearchSuggestion suggestion)
    {
        suggestion.Action?.Invoke();
        ShowSuggestions = false;
        IsFocused = false;
    }

    [RelayCommand]
    private void Focus()
    {
        IsFocused = true;
    }

    [RelayCommand]
    private void Blur()
    {
        IsFocused = false;
    }

    [RelayCommand]
    private void ClearQuery()
    {
        Query = string.Empty;
        ShowSuggestions = false;
    }

    [RelayCommand]
    private void ToggleReaderMode()
    {
        _currentTab?.ToggleReaderMode();
    }

    [RelayCommand]
    private void ShowPageSettings()
    {
        // Show page settings flyout
    }

    private void PerformSearch(string query)
    {
        var searchEngine = _settings.DefaultSearchEngine;
        var searchUrl = searchEngine switch
        {
            "DuckDuckGo" => $"https://duckduckgo.com/?q={Uri.EscapeDataString(query)}",
            "Google" => $"https://www.google.com/search?q={Uri.EscapeDataString(query)}",
            "Bing" => $"https://www.bing.com/search?q={Uri.EscapeDataString(query)}",
            "Brave" => $"https://search.brave.com/search?q={Uri.EscapeDataString(query)}",
            _ => $"https://duckduckgo.com/?q={Uri.EscapeDataString(query)}"
        };

        _currentTab?.Navigate(searchUrl);
    }

    private bool IsValidUrl(string input)
    {
        if (input.Contains(".") && !input.Contains(" "))
        {
            var parts = input.Split('.');
            if (parts.Length >= 2 && parts.All(p => p.Length > 0))
            {
                return true;
            }
        }
        
        if (input.StartsWith("http://") || input.StartsWith("https://") || 
            input.StartsWith("compass:") || input.StartsWith("file://"))
        {
            return true;
        }

        return false;
    }
}