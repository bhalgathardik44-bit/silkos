using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class ToolbarViewModel : ObservableObject
{
    private readonly ILogger<ToolbarViewModel> _logger;
    private readonly ITabManager _tabManager;
    private readonly ISettingsService _settings;
    private readonly IDownloadService _downloadService;
    private readonly IBrowserService _browserService;
    private Tab? _currentTab;

    public ToolbarViewModel(
        ILogger<ToolbarViewModel> logger,
        ITabManager tabManager,
        ISettingsService settings,
        IDownloadService downloadService,
        IBrowserService browserService)
    {
        _logger = logger;
        _tabManager = tabManager;
        _settings = settings;
        _downloadService = downloadService;
        _browserService = browserService;

        _tabManager.ActiveTabChanged += OnActiveTabChanged;
        _downloadService.DownloadStarted += (s, e) => UpdateDownloadState();
        _downloadService.DownloadProgress += (s, e) => UpdateDownloadState();
        _downloadService.DownloadCompleted += (s, e) => UpdateDownloadState();
        _downloadService.DownloadFailed += (s, e) => UpdateDownloadState();
        _downloadService.DownloadCancelled += (s, e) => UpdateDownloadState();

        _settings.SettingChanged += OnSettingChanged;
        UpdateLayoutState();
    }

    public ITabManager TabManager => _tabManager;
    public ISettingsService Settings => _settings;
    public IDownloadService DownloadService => _downloadService;

    [ObservableProperty]
    public partial bool CanGoBack { get; set; }

    [ObservableProperty]
    public partial bool CanGoForward { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string SecurityTooltip { get; set; } = "Connection is secure";

    [ObservableProperty]
    public partial ToolbarLayout ToolbarLayout { get; set; }

    [ObservableProperty]
    public partial bool ShowFavoritesBar { get; set; }

    [ObservableProperty]
    public partial bool ShowExtensionsButton { get; set; }

    [ObservableProperty]
    public partial bool ShowDownloadsButton { get; set; }

    [ObservableProperty]
    public partial int ActiveDownloadCount { get; set; }

    [ObservableProperty]
    public partial bool HasActiveDownloads { get; set; }

    public SmartSearchViewModel? SmartSearchViewModel { get; set; }

    public void Initialize(UnifiedToolbar toolbar)
    {
        UpdateLayoutState();
        UpdateFavoritesBarVisibility();
    }

    private void OnSettingChanged(object? sender, SettingChangedEventArgs e)
    {
        if (e.Key == nameof(ISettingsService.ToolbarLayout))
        {
            ToolbarLayout = _settings.ToolbarLayout;
            UpdateLayoutState();
        }
        else if (e.Key == nameof(ISettingsService.ShowFavoritesBar))
        {
            ShowFavoritesBar = _settings.ShowFavoritesBar;
            UpdateFavoritesBarVisibility();
        }
        else if (e.Key == nameof(ISettingsService.EnableExtensions))
        {
            ShowExtensionsButton = _settings.EnableExtensions;
        }
    }

    private void OnActiveTabChanged(object? sender, TabChangedEventArgs e)
    {
        _currentTab = e.NewTab;
        UpdateTabState(e.NewTab);
    }

    private void UpdateTabState(Tab? tab)
    {
        if (tab == null)
        {
            CanGoBack = false;
            CanGoForward = false;
            IsLoading = false;
            SecurityTooltip = "No active tab";
            return;
        }

        CanGoBack = tab.CanGoBack;
        CanGoForward = tab.CanGoForward;
        IsLoading = tab.IsLoading;

        // Security indicator
        if (tab.Url.StartsWith("https://"))
        {
            SecurityTooltip = "Connection is secure";
        }
        else if (tab.Url.StartsWith("http://"))
        {
            SecurityTooltip = "Connection is not secure";
        }
        else if (tab.Url.StartsWith("compass:"))
        {
            SecurityTooltip = "Internal page";
        }
        else
        {
            SecurityTooltip = "Unknown connection";
        }
    }

    private void UpdateLayoutState()
    {
        ToolbarLayout = _settings.ToolbarLayout;
        ShowExtensionsButton = _settings.EnableExtensions;
    }

    private void UpdateFavoritesBarVisibility()
    {
        ShowFavoritesBar = _settings.ShowFavoritesBar;
    }

    public void UpdateDownloadState(int count = -1, bool hasActive = false)
    {
        if (count >= 0) ActiveDownloadCount = count;
        HasActiveDownloads = hasActive || ActiveDownloadCount > 0;
        ShowDownloadsButton = HasActiveDownloads || _downloadService.RecentDownloads.Count > 0;
    }

    [RelayCommand]
    private void Back() => _currentTab?.GoBack();

    [RelayCommand]
    private void Forward() => _currentTab?.GoForward();

    [RelayCommand]
    private void Reload() => _currentTab?.Reload();

    [RelayCommand]
    private void Stop() => _currentTab?.Stop();

    [RelayCommand]
    private void Home() => _currentTab?.Navigate("compass:start");

    [RelayCommand]
    private void Extensions() => _tabManager.CreateTab("compass:extensions");

    [RelayCommand]
    private void Downloads() => _tabManager.CreateTab("compass:downloads");

    [RelayCommand]
    private void ToggleSidebar()
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.ToggleSidebar();
        }
    }

    [RelayCommand]
    private void ShowProfileMenu()
    {
        // Show profile/menu flyout
    }

    // Favorites (from bookmarks bar folder)
    public IEnumerable<Bookmark> Favorites
    {
        get
        {
            // This would be populated from BookmarkService
            return Array.Empty<Bookmark>();
        }
    }
}