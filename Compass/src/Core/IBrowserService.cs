using System.Collections.Generic;

namespace Compass.Core;

public interface IBrowserService
{
    void HandleLaunchArguments(string[] args);
    void CreateNewWindow(string? url = null, bool isPrivate = false);
    void CreateNewTab(string? url = null, bool isPrivate = false, bool background = false);
    void CloseWindow(Window window);
}

public interface ITabManager
{
    IReadOnlyList<Tab> Tabs { get; }
    Tab? ActiveTab { get; }
    event EventHandler<TabChangedEventArgs> ActiveTabChanged;
    event EventHandler<TabEventArgs> TabAdded;
    event EventHandler<TabEventArgs> TabRemoved;
    event EventHandler<TabEventArgs> TabUpdated;

    Tab CreateTab(string? url = null, bool isPrivate = false, TabGroup? group = null);
    void CloseTab(Tab tab);
    void ActivateTab(Tab tab);
    void MoveTab(Tab tab, int newIndex);
    void MoveTabToGroup(Tab tab, TabGroup group);
    void MoveTabToNewWindow(Tab tab);
    void PinTab(Tab tab);
    void UnpinTab(Tab tab);
    void MuteTab(Tab tab);
    void UnmuteTab(Tab tab);
    void DuplicateTab(Tab tab);
    void ReopenClosedTab();
    IReadOnlyList<ClosedTabInfo> GetRecentlyClosedTabs();
    void ClearRecentlyClosedTabs();
    Task SuspendBackgroundTabsAsync();
    void ResumeTab(Tab tab);
}

public interface IProfileManager
{
    IReadOnlyList<Profile> Profiles { get; }
    Profile? ActiveProfile { get; }
    event EventHandler<ProfileChangedEventArgs> ActiveProfileChanged;

    Profile CreateProfile(string name, string? iconPath = null);
    void DeleteProfile(Profile profile);
    void SwitchProfile(Profile profile);
    Profile? GetProfileById(string id);
    Profile? GetDefaultProfile();
}

public interface ISettingsService
{
    T GetSetting<T>(string key, T defaultValue = default!);
    void SetSetting<T>(string key, T value);
    event EventHandler<SettingChangedEventArgs> SettingChanged;

    // Appearance
    AppTheme Theme { get; set; }
    bool UseSystemTheme { get; set; }
    bool ForceDarkPages { get; set; }
    ToolbarLayout ToolbarLayout { get; set; }
    bool ShowFavoritesBar { get; set; }
    double SidebarWidth { get; set; }
    bool CompactTabs { get; set; }

    // Behavior
    string DefaultSearchEngine { get; set; }
    bool SearchSuggestionsEnabled { get; set; }
    bool AutoSuspendTabs { get; set; }
    int TabSuspendTimeoutMinutes { get; set; }
    bool WarnBeforeClosingMultipleTabs { get; set; }
    bool OpenLinksInBackground { get; set; }

    // Privacy
    bool BlockTrackers { get; set; }
    bool BlockAds { get; set; }
    string TrackerListUrl { get; set; }
    bool SendDoNotTrack { get; set; }
    bool HttpsOnlyMode { get; set; }

    // Advanced
    bool EnableExtensions { get; set; }
    bool EnableDeveloperTools { get; set; }
    string DownloadPath { get; set; }
    bool AskWhereToSaveDownloads { get; set; }

    // Motion
    bool ReducedMotion { get; set; }
    double GlobalMotionSpeed { get; set; }
    bool ShowTabAudioIndicator { get; set; }
    bool ShowTabCloseButtonOnHover { get; set; }
}

public interface IHistoryService
{
    Task<IReadOnlyList<HistoryEntry>> GetHistoryAsync(DateTime? from = null, DateTime? to = null, int limit = 1000);
    Task<IReadOnlyList<HistoryEntry>> SearchHistoryAsync(string query, int limit = 100);
    Task AddVisitAsync(string url, string title, DateTime visitTime, long profileId);
    Task DeleteHistoryAsync(DateTime? from = null, DateTime? to = null);
    Task DeleteHistoryEntryAsync(long id);
    Task ClearAllHistoryAsync();
    Task<int> GetHistoryCountAsync();
}

public interface IBookmarkService
{
    Task<IReadOnlyList<BookmarkFolder>> GetBookmarkTreeAsync();
    Task<BookmarkFolder> GetFavoritesFolderAsync();
    Task<BookmarkFolder> GetBookmarkBarFolderAsync();
    Task<Bookmark> AddBookmarkAsync(Bookmark bookmark);
    Task<BookmarkFolder> AddFolderAsync(BookmarkFolder folder);
    Task UpdateBookmarkAsync(Bookmark bookmark);
    Task UpdateFolderAsync(BookmarkFolder folder);
    Task DeleteBookmarkAsync(long id);
    Task DeleteFolderAsync(long id);
    Task MoveBookmarkAsync(long bookmarkId, long targetFolderId, int index);
    Task MoveFolderAsync(long folderId, long targetFolderId, int index);
    Task ImportBookmarksAsync(string htmlPath);
    Task ExportBookmarksAsync(string htmlPath);
}

public interface IReadingListService
{
    Task<IReadOnlyList<ReadingListItem>> GetReadingListAsync();
    Task<ReadingListItem> AddToReadingListAsync(string url, string title, string? excerpt = null);
    Task UpdateReadingListItemAsync(ReadingListItem item);
    Task DeleteReadingListItemAsync(long id);
    Task MarkAsReadAsync(long id, bool isRead);
    Task<ReadingListItem?> GetReadingListItemAsync(long id);
    Task SaveOfflineCopyAsync(long id);
}

public interface IDownloadService
{
    IReadOnlyList<DownloadItem> ActiveDownloads { get; }
    IReadOnlyList<DownloadItem> RecentDownloads { get; }
    event EventHandler<DownloadEventArgs> DownloadStarted;
    event EventHandler<DownloadEventArgs> DownloadProgress;
    event EventHandler<DownloadEventArgs> DownloadCompleted;
    event EventHandler<DownloadEventArgs> DownloadFailed;
    event EventHandler<DownloadEventArgs> DownloadCancelled;

    Task<DownloadItem> StartDownloadAsync(string url, string suggestedFileName, string? referrer = null);
    void PauseDownload(DownloadItem download);
    void ResumeDownload(DownloadItem download);
    void CancelDownload(DownloadItem download);
    void RemoveDownload(DownloadItem download);
    void ClearCompletedDownloads();
    void OpenDownload(DownloadItem download);
    void ShowInFolder(DownloadItem download);
    bool IsPopoverOpen { get; set; }
    void RegisterDownloadOperation(long downloadId, Microsoft.Web.WebView2.Core.CoreWebView2DownloadOperation operation);
}

public interface IContentBlockerService
{
    bool IsEnabled { get; set; }
    bool BlockTrackers { get; set; }
    bool BlockAds { get; set; }
    Task<int> GetBlockedCountAsync(string url);
    Task ReloadRulesAsync();
    Task UpdateListsAsync();
    IReadOnlyList<ContentBlockerRule> GetRules();
    bool ShouldBlockRequest(string url);
    PrivacyReportData GetPrivacyReportData();
}

public interface IFaviconService
{
    Task<byte[]?> GetFaviconAsync(string url);
    Task<byte[]?> GetFaviconForDomainAsync(string domain);
    void ClearCache();
}

public interface IMotionService
{
    MotionConfig Config { get; }
    bool IsReducedMotion { get; }
    double GlobalSpeedMultiplier { get; set; }
    event EventHandler ReducedMotionChanged;

    SpringAnimation CreateSpring(SpringConfig config);
    EasingAnimation CreateEasing(EasingConfig config);
    FlipAnimation CreateFlip(FlipConfig config);
    StaggeredAnimation CreateStagger(StaggerConfig config);
    void StopAllAnimations();
}

public interface INotificationService
{
    void ShowToast(ToastNotification toast);
    void ShowUndoToast(string message, Action undoAction, TimeSpan? duration = null);
    void DismissToast(Guid id);
    void ClearAllToasts();
    IReadOnlyList<ToastNotification> Toasts { get; }
}

public interface IWindowManager
{
    IReadOnlyList<Window> Windows { get; }
    event EventHandler<WindowEventArgs> WindowCreated;
    event EventHandler<WindowEventArgs> WindowClosed;

    Window CreateWindow(string? url = null, bool isPrivate = false);
    void CloseWindow(Window window);
    Window? GetWindowById(int id);
    void BringToFront(Window window);
}

public interface ITabGroupService
{
    IReadOnlyList<TabGroup> Groups { get; }
    event EventHandler<TabGroupEventArgs> GroupAdded;
    event EventHandler<TabGroupEventArgs> GroupRemoved;
    event EventHandler<TabGroupEventArgs> GroupUpdated;

    TabGroup CreateGroup(string name, string? color = null);
    void DeleteGroup(TabGroup group);
    void UpdateGroup(TabGroup group);
    void ReorderGroups(int oldIndex, int newIndex);
    TabGroup? GetGroupById(long id);
}

public interface IPasswordService
{
    Task<bool> SavePasswordAsync(string origin, string username, string password);
    Task<bool> UpdatePasswordAsync(string origin, string username, string password);
    Task<PasswordCredential?> GetPasswordAsync(string origin, string username);
    Task<IReadOnlyList<PasswordCredential>> GetAllPasswordsAsync();
    Task<bool> DeletePasswordAsync(string origin, string username);
    Task<bool> DeleteAllPasswordsAsync();
    Task<PasswordCredential?> FindPasswordForUrlAsync(string url);
}

public interface IWindow : IDisposable
{
    int Id { get; }
    bool IsPrivate { get; }
    void Activate();
    void Close();
    event EventHandler<WindowEventArgs> Closed;
}

// Event Args
public class TabChangedEventArgs : EventArgs
{
    public Tab? OldTab { get; set; }
    public Tab? NewTab { get; set; }
}

public class TabEventArgs : EventArgs
{
    public Tab Tab { get; set; } = null!;
}

public class ProfileChangedEventArgs : EventArgs
{
    public Profile? OldProfile { get; set; }
    public Profile? NewProfile { get; set; }
}

public class SettingChangedEventArgs : EventArgs
{
    public string Key { get; set; } = string.Empty;
    public object? OldValue { get; set; }
    public object? NewValue { get; set; }
}

public class DownloadEventArgs : EventArgs
{
    public DownloadItem Download { get; set; } = null!;
}

public class WindowEventArgs : EventArgs
{
    public Window Window { get; set; } = null!;
}

public class TabGroupEventArgs : EventArgs
{
    public TabGroup Group { get; set; } = null!;
}

public class ClosedTabInfo
{
    public Tab Tab { get; set; } = null!;
    public DateTime ClosedAt { get; set; }
    public int TabIndex { get; set; }
    public TabGroup? Group { get; set; }
}

public record PasswordCredential
{
    public string Origin { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class PrivacyReportData
{
    public int TotalTrackersBlocked { get; set; }
    public int SitesWithTrackers { get; set; }
    public Dictionary<string, int> TrackersByCategory { get; set; } = new();
    public List<TrackerInfo> TopTrackers { get; set; } = new();
}

public class TrackerInfo
{
    public string Domain { get; set; } = string.Empty;
    public int BlockCount { get; set; }
    public string Category { get; set; } = string.Empty;
}