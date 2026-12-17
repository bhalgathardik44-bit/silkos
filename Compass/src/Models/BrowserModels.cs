using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Compass.Models;

public enum AppTheme
{
    Light,
    Dark,
    System
}

public enum ToolbarLayout
{
    Compact,
    Separate
}

public enum TabState
{
    Loading,
    Loaded,
    Error,
    Suspended,
    Crashed
}

public enum DownloadState
{
    Pending,
    InProgress,
    Paused,
    Completed,
    Failed,
    Cancelled
}

public enum ProfileType
{
    Personal,
    Work,
    Custom
}

// Core Models
public partial class Tab : ObservableObject
{
    public long Id { get; set; }
    public long ProfileId { get; set; }
    public long? GroupId { get; set; }
    public int Index { get; set; }
    public bool IsPinned { get; set; }
    public bool IsPrivate { get; set; }
    public bool IsMuted { get; set; }
    public bool IsActive { get; set; }
    public bool IsLoading { get; set; }
    public double LoadProgress { get; set; }
    public TabState State { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = "New Tab";
    public string? FaviconUrl { get; set; }
    public byte[]? FaviconData { get; set; }
    public bool CanGoBack { get; set; }
    public bool CanGoForward { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SuspendedAt { get; set; }
    public string? ErrorMessage { get; set; }

    // Navigation history for this tab
    public List<NavigationEntry> NavigationHistory { get; set; } = new();
    public int NavigationIndex { get; set; } = -1;

    [NotMapped]
    public bool IsSuspended => State == TabState.Suspended;

    [NotMapped]
    public bool IsAudible => IsMuted == false && HasAudio;

    [NotMapped]
    public bool HasAudio { get; set; }

    public void UpdateNavigation(string url, string title, bool canGoBack, bool canGoForward)
    {
        Url = url;
        Title = string.IsNullOrWhiteSpace(title) ? "New Tab" : title;
        CanGoBack = canGoBack;
        CanGoForward = canGoForward;

        // Trim forward history if we're not at the end
        if (NavigationIndex < NavigationHistory.Count - 1)
        {
            NavigationHistory = NavigationHistory.Take(NavigationIndex + 1).ToList();
        }

        NavigationHistory.Add(new NavigationEntry { Url = url, Title = title, Timestamp = DateTime.UtcNow });
        NavigationIndex = NavigationHistory.Count - 1;
    }
}

public class NavigationEntry
{
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public partial class TabGroup : ObservableObject
{
    public long Id { get; set; }
    public long ProfileId { get; set; }
    public string Name { get; set; } = "New Group";
    public string Color { get; set; } = "#007AFF";
    public int Order { get; set; }
    public bool IsCollapsed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<Tab> Tabs { get; set; } = new();
}

public partial class Profile : ObservableObject
{
    public long Id { get; set; }
    public string Name { get; set; } = "Profile";
    public string? IconPath { get; set; }
    public ProfileType Type { get; set; }
    public string UserDataFolder { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastUsedAt { get; set; } = DateTime.UtcNow;

    public List<TabGroup> TabGroups { get; set; } = new();
    public List<Tab> Tabs { get; set; } = new();
}

public partial class HistoryEntry : ObservableObject
{
    public long Id { get; set; }
    public long ProfileId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime VisitTime { get; set; }
    public int VisitCount { get; set; } = 1;
    public long? TypedCount { get; set; }
    public string? FaviconUrl { get; set; }
    public byte[]? FaviconData { get; set; }
}

public partial class Bookmark : ObservableObject
{
    public long Id { get; set; }
    public long FolderId { get; set; }
    public long ProfileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int Index { get; set; }
    public DateTime DateAdded { get; set; } = DateTime.UtcNow;
    public DateTime? DateModified { get; set; }
    public string? FaviconUrl { get; set; }
    public byte[]? FaviconData { get; set; }
    public string? Description { get; set; }
    public bool IsFavorite { get; set; }
}

public partial class BookmarkFolder : ObservableObject
{
    public long Id { get; set; }
    public long? ParentId { get; set; }
    public long ProfileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Index { get; set; }
    public DateTime DateAdded { get; set; } = DateTime.UtcNow;
    public DateTime? DateModified { get; set; }
    public bool IsRoot { get; set; }
    public bool IsBookmarkBar { get; set; }
    public bool IsFavorites { get; set; }
    public bool IsUnfiled { get; set; }

    public List<BookmarkFolder> Children { get; set; } = new();
    public List<Bookmark> Bookmarks { get; set; } = new();
}

public partial class ReadingListItem : ObservableObject
{
    public long Id { get; set; }
    public long ProfileId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty?
    public string? Excerpt { get; set; }
    public string? Author { get; set; }
    public DateTime DateAdded { get; set; } = DateTime.UtcNow;
    public DateTime? DateRead { get; set; }
    public bool IsRead { get; set; }
    public bool IsOffline { get; set; }
    public string? OfflinePath { get; set; }
    public byte[]? PreviewImage { get; set; }
    public long WordCount { get; set; }
    public int EstimatedReadingTimeMinutes { get; set; }
}

public partial class DownloadItem : ObservableObject
{
    public long Id { get; set; }
    public long ProfileId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? MimeType { get; set; }
    public long TotalBytes { get; set; }
    public long ReceivedBytes { get; set; }
    public DownloadState State { get; set; }
    public double Progress => TotalBytes > 0 ? (double)ReceivedBytes / TotalBytes : 0;
    public string? Referrer { get; set; }
    public DateTime StartTime { get; set; } = DateTime.UtcNow;
    public DateTime? EndTime { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsDangerous { get; set; }
    public bool HasMarkOfWeb { get; set; }
    public string? Etag { get; set; }
    public bool CanResume { get; set; }
}

public partial class ContentBlockerRule : ObservableObject
{
    public long Id { get; set; }
    public string Rule { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public ContentBlockerRuleType Type { get; set; }
    public string? Domain { get; set; }
    public string ListSource { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public enum ContentBlockerRuleType
{
    Block,
    Allow,
    Hide,
    Cookie
}

public partial class SiteSettings : ObservableObject
{
    public long Id { get; set; }
    public long ProfileId { get; set; }
    public string Origin { get; set; } = string.Empty;
    public double ZoomLevel { get; set; } = 1.0;
    public PermissionState CameraPermission { get; set; } = PermissionState.Ask;
    public PermissionState MicrophonePermission { get; set; } = PermissionState.Ask;
    public PermissionState LocationPermission { get; set; } = PermissionState.Ask;
    public PermissionState NotificationsPermission { get; set; } = PermissionState.Ask;
    public PermissionState PopupsPermission { get; set; } = PermissionState.Allow;
    public PermissionState AutoplayPermission { get; set; } = PermissionState.Allow;
    public bool ContentBlockerEnabled { get; set; } = true;
    public DateTime LastModified { get; set; } = DateTime.UtcNow;
}

public enum PermissionState
{
    Allow,
    Block,
    Ask
}

public partial class Favicon : ObservableObject
{
    public long Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public byte[] Data { get; set; } = Array.Empty<byte>();
    public int Width { get; set; }
    public int Height { get; set; }
    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
}

public partial class Settings : ObservableObject
{
    public long Id { get; set; } = 1;
    public AppTheme Theme { get; set; } = AppTheme.System;
    public bool UseSystemTheme { get; set; } = true;
    public bool ForceDarkPages { get; set; } = false;
    public ToolbarLayout ToolbarLayout { get; set; } = ToolbarLayout.Compact;
    public bool ShowFavoritesBar { get; set; } = false;
    public double SidebarWidth { get; set; } = 280;
    public bool CompactTabs { get; set; } = true;

    public string DefaultSearchEngine { get; set; } = "DuckDuckGo";
    public bool SearchSuggestionsEnabled { get; set; } = true;
    public bool AutoSuspendTabs { get; set; } = true;
    public int TabSuspendTimeoutMinutes { get; set; } = 15;
    public bool WarnBeforeClosingMultipleTabs { get; set; } = true;
    public bool OpenLinksInBackground { get; set; } = false;

    public bool BlockTrackers { get; set; } = true;
    public bool BlockAds { get; set; } = false;
    public string TrackerListUrl { get; set; } = "https://easylist.to/easylist/easylist.txt";
    public bool SendDoNotTrack { get; set; } = true;
    public bool HttpsOnlyMode { get; set; } = false;

    public bool EnableExtensions { get; set; } = false;
    public bool EnableDeveloperTools { get; set; } = true;
    public string DownloadPath { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + @"\Downloads";
    public bool AskWhereToSaveDownloads { get; set; } = false;

    public bool ReducedMotion { get; set; } = false;
    public double GlobalMotionSpeed { get; set; } = 1.0;
    public bool ShowTabAudioIndicator { get; set; } = true;
    public bool ShowTabCloseButtonOnHover { get; set; } = true;
}