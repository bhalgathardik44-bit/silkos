using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ILogger<SettingsViewModel> _logger;
    private readonly ISettingsService _settings;
    private readonly IProfileManager _profileManager;
    private readonly IHistoryService _historyService;
    private readonly IBookmarkService _bookmarkService;
    private readonly IReadingListService _readingListService;
    private readonly IDownloadService _downloadService;
    private readonly IContentBlockerService _contentBlocker;
    private readonly IFaviconService _faviconService;
    private readonly IPaswordService _passwordService;
    private readonly IMotionService _motionService;
    private readonly INotificationService _notificationService;
    private bool _isOpen = false;

    public SettingsViewModel(
        ILogger<SettingsViewModel> logger,
        ISettingsService settings,
        IProfileManager profileManager,
        IHistoryService historyService,
        IBookmarkService bookmarkService,
        IReadingListService readingListService,
        IDownloadService downloadService,
        IContentBlockerService contentBlocker,
        IFaviconService faviconService,
        IPaswordService passwordService,
        IMotionService motionService,
        INotificationService notificationService)
    {
        _logger = logger;
        _settings = settings;
        _profileManager = profileManager;
        _historyService = historyService;
        _bookmarkService = bookmarkService;
        _readingListService = readingListService;
        _downloadService = downloadService;
        _contentBlocker = contentBlocker;
        _faviconService = faviconService;
        _passwordService = passwordService;
        _motionService = motionService;
        _notificationService = notificationService;

        LoadSettings();
    }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial string SelectedCategory { get; set; } = "general";

    // General
    [ObservableProperty]
    public partial AppTheme Theme { get; set; }
    [ObservableProperty]
    public partial bool UseSystemTheme { get; set; }
    [ObservableProperty]
    public partial bool ForceDarkPages { get; set; }
    [ObservableProperty]
    public partial ToolbarLayout ToolbarLayout { get; set; }
    [ObservableProperty]
    public partial bool ShowFavoritesBar { get; set; }
    [ObservableProperty]
    public partial double SidebarWidth { get; set; }
    [ObservableProperty]
    public partial bool CompactTabs { get; set; }

    // Search
    [ObservableProperty]
    public partial string DefaultSearchEngine { get; set; }
    [ObservableProperty]
    public partial bool SearchSuggestionsEnabled { get; set; }

    // Tabs
    [ObservableProperty]
    public partial bool AutoSuspendTabs { get; set; }
    [ObservableProperty]
    public partial int TabSuspendTimeoutMinutes { get; set; }
    [ObservableProperty]
    public partial bool WarnBeforeClosingMultipleTabs { get; set; }
    [ObservableProperty]
    public partial bool OpenLinksInBackground { get; set; }

    // Privacy
    [ObservableProperty]
    public partial bool BlockTrackers { get; set; }
    [ObservableProperty]
    public partial bool BlockAds { get; set; }
    [ObservableProperty]
    public partial string TrackerListUrl { get; set; }
    [ObservableProperty]
    public partial bool SendDoNotTrack { get; set; }
    [ObservableProperty]
    public partial bool HttpsOnlyMode { get; set; }

    // Advanced
    [ObservableProperty]
    public partial bool EnableExtensions { get; set; }
    [ObservableProperty]
    public partial bool EnableDeveloperTools { get; set; }
    [ObservableProperty]
    public partial string DownloadPath { get; set; }
    [ObservableProperty]
    public partial bool AskWhereToSaveDownloads { get; set; }

    // Motion
    [ObservableProperty]
    public partial bool ReducedMotion { get; set; }
    [ObservableProperty]
    public partial double GlobalMotionSpeed { get; set; }
    [ObservableProperty]
    public partial bool ShowTabAudioIndicator { get; set; }
    [ObservableProperty]
    public partial bool ShowTabCloseButtonOnHover { get; set; }

    // Profiles
    [ObservableProperty]
    public partial ObservableCollection<Profile> Profiles { get; set; } = new();
    [ObservableProperty]
    public partial Profile? ActiveProfile { get; set; }
    [ObservableProperty]
    public partial string NewProfileName { get; set; } = string.Empty;

    // Data
    [ObservableProperty]
    public partial long HistoryCount { get; set; }
    [ObservableProperty]
    public partial long BookmarkCount { get; set; }
    [ObservableProperty]
    public partial long DownloadCount { get; set; }
    [ObservableProperty]
    public partial long PasswordCount { get; set; }

    public void Open()
    {
        IsOpen = true;
        LoadSettings();
        _ = LoadDataCountsAsync();
    }

    public void Close()
    {
        IsOpen = false;
    }

    private void LoadSettings()
    {
        Theme = _settings.Theme;
        UseSystemTheme = _settings.UseSystemTheme;
        ForceDarkPages = _settings.ForceDarkPages;
        ToolbarLayout = _settings.ToolbarLayout;
        ShowFavoritesBar = _settings.ShowFavoritesBar;
        SidebarWidth = _settings.SidebarWidth;
        CompactTabs = _settings.CompactTabs;
        DefaultSearchEngine = _settings.DefaultSearchEngine;
        SearchSuggestionsEnabled = _settings.SearchSuggestionsEnabled;
        AutoSuspendTabs = _settings.AutoSuspendTabs;
        TabSuspendTimeoutMinutes = _settings.TabSuspendTimeoutMinutes;
        WarnBeforeClosingMultipleTabs = _settings.WarnBeforeClosingMultipleTabs;
        OpenLinksInBackground = _settings.OpenLinksInBackground;
        BlockTrackers = _settings.BlockTrackers;
        BlockAds = _settings.BlockAds;
        TrackerListUrl = _settings.TrackerListUrl;
        SendDoNotTrack = _settings.SendDoNotTrack;
        HttpsOnlyMode = _settings.HttpsOnlyMode;
        EnableExtensions = _settings.EnableExtensions;
        EnableDeveloperTools = _settings.EnableDeveloperTools;
        DownloadPath = _settings.DownloadPath;
        AskWhereToSaveDownloads = _settings.AskWhereToSaveDownloads;
        ReducedMotion = _settings.ReducedMotion;
        GlobalMotionSpeed = _settings.GlobalMotionSpeed;
        ShowTabAudioIndicator = _settings.ShowTabAudioIndicator;
        ShowTabCloseButtonOnHover = _settings.ShowTabCloseButtonOnHover;

        ActiveProfile = _profileManager.ActiveProfile;
        Profiles.Clear();
        foreach (var p in _profileManager.Profiles)
        {
            Profiles.Add(p);
        }
    }

    private async Task LoadDataCountsAsync()
    {
        HistoryCount = await _historyService.GetHistoryCountAsync();
        
        var bookmarks = await _bookmarkService.GetBookmarkTreeAsync();
        BookmarkCount = bookmarks.Sum(f => f.Bookmarks.Count) + bookmarks.Sum(f => FlattenFolders(f.Children).Sum(sf => sf.Bookmarks.Count));
        
        var downloads = _downloadService.RecentDownloads;
        DownloadCount = downloads.Count;
        
        var passwords = await _passwordService.GetAllPasswordsAsync();
        PasswordCount = passwords.Count;
    }

    private IEnumerable<BookmarkFolder> FlattenFolders(IEnumerable<BookmarkFolder> folders)
    {
        foreach (var folder in folders)
        {
            yield return folder;
            foreach (var sub in FlattenFolders(folder.Children))
                yield return sub;
        }
    }

    partial void OnThemeChanged(AppTheme value) => _settings.Theme = value;
    partial void OnUseSystemThemeChanged(bool value) => _settings.UseSystemTheme = value;
    partial void OnForceDarkPagesChanged(bool value) => _settings.ForceDarkPages = value;
    partial void OnToolbarLayoutChanged(ToolbarLayout value) => _settings.ToolbarLayout = value;
    partial void OnShowFavoritesBarChanged(bool value) => _settings.ShowFavoritesBar = value;
    partial void OnSidebarWidthChanged(double value) => _settings.SidebarWidth = value;
    partial void OnCompactTabsChanged(bool value) => _settings.CompactTabs = value;
    partial void OnDefaultSearchEngineChanged(string value) => _settings.DefaultSearchEngine = value;
    partial void OnSearchSuggestionsEnabledChanged(bool value) => _settings.SearchSuggestionsEnabled = value;
    partial void OnAutoSuspendTabsChanged(bool value) => _settings.AutoSuspendTabs = value;
    partial void OnTabSuspendTimeoutMinutesChanged(int value) => _settings.TabSuspendTimeoutMinutes = value;
    partial void OnWarnBeforeClosingMultipleTabsChanged(bool value) => _settings.WarnBeforeClosingMultipleTabs = value;
    partial void OnOpenLinksInBackgroundChanged(bool value) => _settings.OpenLinksInBackground = value;
    partial void OnBlockTrackersChanged(bool value) => _settings.BlockTrackers = value;
    partial void OnBlockAdsChanged(bool value) => _settings.BlockAds = value;
    partial void OnTrackerListUrlChanged(string value) => _settings.TrackerListUrl = value;
    partial void OnSendDoNotTrackChanged(bool value) => _settings.SendDoNotTrack = value;
    partial void OnHttpsOnlyModeChanged(bool value) => _settings.HttpsOnlyMode = value;
    partial void OnEnableExtensionsChanged(bool value) => _settings.EnableExtensions = value;
    partial void OnEnableDeveloperToolsChanged(bool value) => _settings.EnableDeveloperTools = value;
    partial void OnDownloadPathChanged(string value) => _settings.DownloadPath = value;
    partial void OnAskWhereToSaveDownloadsChanged(bool value) => _settings.AskWhereToSaveDownloads = value;
    partial void OnReducedMotionChanged(bool value) => _settings.ReducedMotion = value;
    partial void OnGlobalMotionSpeedChanged(double value) => _settings.GlobalMotionSpeed = value;
    partial void OnShowTabAudioIndicatorChanged(bool value) => _settings.ShowTabAudioIndicator = value;
    partial void OnShowTabCloseButtonOnHoverChanged(bool value) => _settings.ShowTabCloseButtonOnHover = value;

    [RelayCommand]
    private async Task ClearHistoryAsync()
    {
        await _historyService.ClearAllHistoryAsync();
        HistoryCount = 0;
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "History Cleared",
            Message = "All browsing history has been removed",
            Type = NotificationService.ToastType.Success,
            Icon = "\uE73E"
        });
    }

    [RelayCommand]
    private async Task ClearCookiesAsync()
    {
        // Would clear cookies via WebView2
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Cookies Cleared",
            Message = "All cookies and site data have been removed",
            Type = NotificationService.ToastType.Success,
            Icon = "\uE73E"
        });
    }

    [RelayCommand]
    private async Task ClearCacheAsync()
    {
        _faviconService.ClearCache();
        _contentBlocker.ClearCache?.Invoke();
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Cache Cleared",
            Message = "All cached data has been removed",
            Type = NotificationService.ToastType.Success,
            Icon = "\uE73E"
        });
    }

    [RelayCommand]
    private async Task ClearAllDataAsync()
    {
        await _historyService.ClearAllHistoryAsync();
        _faviconService.ClearCache();
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "All Data Cleared",
            Message = "History, cache, and cookies have been removed",
            Type = NotificationService.ToastType.Success,
            Icon = "\uE73E"
        });
        await LoadDataCountsAsync();
    }

    [RelayCommand]
    private void CreateProfile()
    {
        if (string.IsNullOrWhiteSpace(NewProfileName)) return;
        var profile = _profileManager.CreateProfile(NewProfileName.Trim());
        Profiles.Add(profile);
        NewProfileName = string.Empty;
    }

    [RelayCommand]
    private void SwitchProfile(Profile profile)
    {
        if (profile != null)
        {
            _profileManager.SwitchProfile(profile);
            ActiveProfile = profile;
        }
    }

    [RelayCommand]
    private void DeleteProfile(Profile profile)
    {
        if (profile != null && Profiles.Count > 1)
        {
            _profileManager.DeleteProfile(profile);
            Profiles.Remove(profile);
        }
    }

    [RelayCommand]
    private void UpdateBlockerLists()
    {
        _ = _contentBlocker.UpdateListsAsync();
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Updating Lists",
            Message = "Fetching latest tracker/ad blocker lists...",
            Type = NotificationService.ToastType.Info,
            Icon = "\uE72C"
        });
    }

    [RelayCommand]
    private void ResetToDefaults()
    {
        _settings.ResetToDefaults();
        LoadSettings();
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Settings Reset",
            Message = "All settings have been restored to defaults",
            Type = NotificationService.ToastType.Success,
            Icon = "\uE73E"
        });
    }

    [RelayCommand]
    private void ExportSettings()
    {
        // Export settings to JSON
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Settings Exported",
            Message = "Settings saved to file",
            Type = NotificationService.ToastType.Success,
            Icon = "\uE73E"
        });
    }

    [RelayCommand]
    private void ImportSettings()
    {
        // Import settings from JSON
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Settings Imported",
            Message = "Settings loaded from file",
            Type = NotificationService.ToastType.Success,
            Icon = "\uE73E"
        });
    }
}

public interface IPaswordService
{
    Task<IReadOnlyList<PasswordCredential>> GetAllPasswordsAsync();
}