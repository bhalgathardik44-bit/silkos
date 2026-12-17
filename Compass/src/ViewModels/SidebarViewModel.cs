using System.Collections.ObjectModel;
using System.ComponentModel;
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
    private readonly ITabManager _tabManager;
    private readonly IProfileManager _profileManager;
    private Sidebar? _sidebar;

    public SidebarViewModel(
        ILogger<SidebarViewModel> logger,
        IBookmarkService bookmarkService,
        IHistoryService historyService,
        IReadingListService readingListService,
        ITabManager tabManager,
        IProfileManager profileManager)
    {
        _logger = logger;
        _bookmarkService = bookmarkService;
        _historyService = historyService;
        _readingListService = readingListService;
        _tabManager = tabManager;
        _profileManager = profileManager;
    }

    public void Initialize(Sidebar sidebar)
    {
        _sidebar = sidebar;
        LoadDataAsync().GetAwaiter().GetResult();
    }

    [ObservableProperty]
    public partial SidebarSection ActiveSection { get; set; } = SidebarSection.TabGroups;

    [ObservableProperty]
    public partial ObservableCollection<TabGroupItem> TabGroups { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<BookmarkFolderItem> Bookmarks { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<ReadingListItem> ReadingList { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<HistoryGroupItem> History { get; set; } = new();

    [ObservableProperty]
    public partial string SearchQuery { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsSearching { get; set; }

    public enum SidebarSection
    {
        TabGroups,
        Bookmarks,
        ReadingList,
        History
    }

    public partial class TabGroupItem : ObservableObject
    {
        public TabGroup Group { get; set; } = null!;
        public ObservableCollection<TabItem> Tabs { get; set; } = new();
        public bool IsExpanded { get; set; } = true;
    }

    public partial class TabItem : ObservableObject
    {
        public Tab Tab { get; set; } = null!;
        public bool IsActive { get; set; }
        public bool IsPinned { get; set; }
    }

    public partial class BookmarkFolderItem : ObservableObject
    {
        public BookmarkFolder Folder { get; set; } = null!;
        public ObservableCollection<BookmarkItem> Children { get; set; } = new();
        public bool IsExpanded { get; set; }
    }

    public partial class BookmarkItem : ObservableObject
    {
        public Bookmark Bookmark { get; set; } = null!;
        public bool IsFavorite { get; set; }
    }

    public partial class ReadingListItem : ObservableObject
    {
        public Models.ReadingListItem Item { get; set; } = null!;
        public bool IsRead { get; set; }
    }

    public partial class HistoryGroupItem : ObservableObject
    {
        public DateTime Date { get; set; }
        public ObservableCollection<HistoryItem> Items { get; set; } = new();
        public bool IsExpanded { get; set; } = true;
    }

    public partial class HistoryItem : ObservableObject
    {
        public HistoryEntry Entry { get; set; } = null!;
    }

    private async Task LoadDataAsync()
    {
        await LoadTabGroupsAsync();
        await LoadBookmarksAsync();
        await LoadReadingListAsync();
        await LoadHistoryAsync();
    }

    private async Task LoadTabGroupsAsync()
    {
        var profile = _profileManager.ActiveProfile;
        if (profile == null) return;

        TabGroups.Clear();
        foreach (var group in profile.TabGroups.OrderBy(g => g.Order))
        {
            var item = new TabGroupItem
            {
                Group = group,
                IsExpanded = !group.IsCollapsed
            };

            foreach (var tab in group.Tabs.OrderBy(t => t.Index))
            {
                item.Tabs.Add(new TabItem
                {
                    Tab = tab,
                    IsActive = tab.IsActive,
                    IsPinned = tab.IsPinned
                });
            }

            TabGroups.Add(item);
        }
    }

    private async Task LoadBookmarksAsync()
    {
        var tree = await _bookmarkService.GetBookmarkTreeAsync();
        Bookmarks.Clear();

        foreach (var folder in tree)
        {
            Bookmarks.Add(BuildFolderItem(folder));
        }
    }

    private BookmarkFolderItem BuildFolderItem(BookmarkFolder folder)
    {
        var item = new BookmarkFolderItem
        {
            Folder = folder,
            IsExpanded = !folder.IsRoot // Expand non-root folders by default
        };

        foreach (var child in folder.Children.OrderBy(c => c.Index))
        {
            item.Children.Add(BuildFolderItem(child));
        }

        foreach (var bookmark in folder.Bookmarks.OrderBy(b => b.Index))
        {
            item.Children.Add(new BookmarkItem
            {
                Bookmark = bookmark,
                IsFavorite = bookmark.IsFavorite
            });
        }

        return item;
    }

    private async Task LoadReadingListAsync()
    {
        var items = await _readingListService.GetReadingListAsync();
        ReadingList.Clear();

        foreach (var item in items.OrderByDescending(i => i.DateAdded))
        {
            ReadingList.Add(new ReadingListItem
            {
                Item = item,
                IsRead = item.IsRead
            });
        }
    }

    private async Task LoadHistoryAsync()
    {
        var entries = await _historyService.GetHistoryAsync(limit: 500);
        History.Clear();

        var grouped = entries
            .GroupBy(e => e.VisitTime.Date)
            .OrderByDescending(g => g.Key);

        foreach (var group in grouped)
        {
            var historyGroup = new HistoryGroupItem
            {
                Date = group.Key,
                IsExpanded = true
            };

            foreach (var entry in group.OrderByDescending(e => e.VisitTime))
            {
                historyGroup.Items.Add(new HistoryItem { Entry = entry });
            }

            History.Add(historyGroup);
        }
    }

    [RelayCommand]
    private void SetActiveSection(SidebarSection section)
    {
        ActiveSection = section;
    }

    [RelayCommand]
    private void ToggleFolderExpansion(BookmarkFolderItem folder)
    {
        folder.IsExpanded = !folder.IsExpanded;
    }

    [RelayCommand]
    private void ToggleTabGroupExpansion(TabGroupItem group)
    {
        group.IsExpanded = !group.IsExpanded;
        group.Group.IsCollapsed = !group.IsExpanded;
    }

    [RelayCommand]
    private void ToggleHistoryGroupExpansion(HistoryGroupItem group)
    {
        group.IsExpanded = !group.IsExpanded;
    }

    [RelayCommand]
    private void ActivateTab(TabItem tabItem)
    {
        _tabManager.ActivateTab(tabItem.Tab);
    }

    [RelayCommand]
    private void CloseTab(TabItem tabItem)
    {
        _tabManager.CloseTab(tabItem.Tab);
    }

    [RelayCommand]
    private void PinTab(TabItem tabItem)
    {
        if (tabItem.IsPinned)
            _tabManager.UnpinTab(tabItem.Tab);
        else
            _tabManager.PinTab(tabItem.Tab);
    }

    [RelayCommand]
    private void OpenBookmark(BookmarkItem bookmarkItem)
    {
        _tabManager.CreateTab(bookmarkItem.Bookmark.Url);
    }

    [RelayCommand]
    private void OpenReadingListItem(ReadingListItem item)
    {
        _tabManager.CreateTab(item.Item.Url);
        _readingListService.MarkAsReadAsync(item.Item.Id, true).GetAwaiter().GetResult();
        item.IsRead = true;
    }

    [RelayCommand]
    private void OpenHistoryItem(HistoryItem item)
    {
        _tabManager.CreateTab(item.Entry.Url);
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery)) return;

        IsSearching = true;
        try
        {
            switch (ActiveSection)
            {
                case SidebarSection.Bookmarks:
                    // Filter bookmarks locally
                    break;
                case SidebarSection.History:
                    var results = await _historyService.SearchHistoryAsync(SearchQuery);
                    // Update history view with results
                    break;
                case SidebarSection.ReadingList:
                    // Filter reading list locally
                    break;
            }
        }
        finally
        {
            IsSearching = false;
        }
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchQuery = string.Empty;
        LoadDataAsync().GetAwaiter().GetResult();
    }
}