using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Compass.Core;
using Compass.Models;
using Compass.Services;
using Compass.Views;

namespace Compass.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IBrowserService _browserService;
    private readonly ITabManager _tabManager;
    private readonly IProfileManager _profileManager;
    private readonly ISettingsService _settings;
    private readonly IWindowManager _windowManager;
    private readonly INotificationService _notificationService;
    private readonly IDownloadService _downloadService;
    private readonly IMotionService _motionService;

    public MainViewModel(
        IBrowserService browserService,
        ITabManager tabManager,
        IProfileManager profileManager,
        ISettingsService settings,
        IWindowManager windowManager,
        INotificationService notificationService,
        IDownloadService downloadService,
        IMotionService motionService,
        ToolbarViewModel toolbarViewModel,
        SidebarViewModel sidebarViewModel,
        TabStripViewModel tabStripViewModel,
        SmartSearchViewModel smartSearchViewModel,
        StartPageViewModel startPageViewModel,
        TabOverviewViewModel tabOverviewViewModel,
        SettingsViewModel settingsViewModel)
    {
        _browserService = browserService;
        _tabManager = tabManager;
        _profileManager = profileManager;
        _settings = settings;
        _windowManager = windowManager;
        _notificationService = notificationService;
        _downloadService = downloadService;
        _motionService = motionService;

        ToolbarViewModel = toolbarViewModel;
        SidebarViewModel = sidebarViewModel;
        TabStripViewModel = tabStripViewModel;
        SmartSearchViewModel = smartSearchViewModel;
        StartPageViewModel = startPageViewModel;
        TabOverviewViewModel = tabOverviewViewModel;
        SettingsViewModel = settingsViewModel;

        _settings.SettingChanged += OnSettingChanged;
        _tabManager.ActiveTabChanged += OnActiveTabChanged;
        _tabManager.TabAdded += OnTabAdded;
        _tabManager.TabRemoved += OnTabRemoved;
        _downloadService.DownloadStarted += OnDownloadStarted;
        _downloadService.DownloadCompleted += OnDownloadCompleted;
        _downloadService.DownloadFailed += OnDownloadFailed;

        UpdateFromSettings();
    }

    public ToolbarViewModel ToolbarViewModel { get; }
    public SidebarViewModel SidebarViewModel { get; }
    public TabStripViewModel TabStripViewModel { get; }
    public SmartSearchViewModel SmartSearchViewModel { get; }
    public StartPageViewModel StartPageViewModel { get; }
    public TabOverviewViewModel TabOverviewViewModel { get; }
    public SettingsViewModel SettingsViewModel { get; }

    public ITabManager TabManager => _tabManager;
    public IProfileManager ProfileManager => _profileManager;
    public ISettingsService Settings => _settings;
    public INotificationService NotificationService => _notificationService;
    public IDownloadService DownloadService => _downloadService;
    public IMotionService MotionService => _motionService;

    [ObservableProperty]
    public partial double ToolbarHeight { get; set; } = 44;

    [ObservableProperty]
    public partial double SidebarWidth { get; set; } = 280;

    [ObservableProperty]
    public partial bool IsSidebarOpen { get; set; } = true;

    [ObservableProperty]
    public partial SystemBackdrop SystemBackdrop { get; set; } = new MicaBackdrop();

    public void Initialize(Window window, TabContentHost tabContentHost, Sidebar sidebar, UnifiedToolbar toolbar)
    {
        TabStripViewModel.Initialize(tabContentHost);
        SidebarViewModel.Initialize(sidebar);
        ToolbarViewModel.Initialize(toolbar);
        SmartSearchViewModel.Initialize();

        // Restore session or create initial tab
        _ = RestoreOrCreateInitialTabAsync();
    }

    public void InitializeForUrl(string url, bool isPrivate)
    {
        if (!_tabManager.Tabs.Any())
        {
            _tabManager.CreateTab(url, isPrivate);
        }
    }

    private async Task RestoreOrCreateInitialTabAsync()
    {
        await Task.Delay(100); // Let UI initialize
        
        if (_tabManager is TabManager tm)
        {
            await tm.RestoreSessionAsync();
        }

        // If no tabs restored, create start page
        if (!_tabManager.Tabs.Any())
        {
            _tabManager.CreateTab("compass:start");
        }
    }

    public void Shutdown()
    {
        _tabManager.ActiveTabChanged -= OnActiveTabChanged;
        _tabManager.TabAdded -= OnTabAdded;
        _tabManager.TabRemoved -= OnTabRemoved;
        _settings.SettingChanged -= OnSettingChanged;
        _downloadService.DownloadStarted -= OnDownloadStarted;
        _downloadService.DownloadCompleted -= OnDownloadCompleted;
        _downloadService.DownloadFailed -= OnDownloadFailed;

        if (_tabManager is TabManager tm)
        {
            tm.Shutdown();
        }

        _motionService.StopAllAnimations();
    }

    private void OnSettingChanged(object? sender, SettingChangedEventArgs e)
    {
        UpdateFromSettings();
    }

    private void UpdateFromSettings()
    {
        ToolbarHeight = _settings.ToolbarLayout == ToolbarLayout.Separate ? 72 : 44;
        SidebarWidth = _settings.SidebarWidth;
        IsSidebarOpen = _settings.SidebarWidth > 0;
        
        SystemBackdrop = _settings.Theme switch
        {
            AppTheme.Light => new MicaBackdrop { Kind = MicaKind.Base },
            AppTheme.Dark => new MicaBackdrop { Kind = MicaKind.BaseAlt },
            _ => new MicaBackdrop { Kind = MicaKind.Base }
        };
    }

    private void OnActiveTabChanged(object? sender, TabChangedEventArgs e)
    {
        SmartSearchViewModel.UpdateForTab(e.NewTab);
        TabStripViewModel.UpdateActiveTab(e.NewTab);
        OnPropertyChanged(nameof(TabManager));
    }

    private void OnTabAdded(object? sender, TabEventArgs e)
    {
        TabStripViewModel.AddTab(e.Tab);
    }

    private void OnTabRemoved(object? sender, TabEventArgs e)
    {
        TabStripViewModel.RemoveTab(e.Tab);
    }

    private void OnDownloadStarted(object? sender, DownloadEventArgs e)
    {
        ToolbarViewModel.UpdateDownloadState(_downloadService.ActiveDownloads.Count, true);
    }

    private void OnDownloadCompleted(object? sender, DownloadEventArgs e)
    {
        ToolbarViewModel.UpdateDownloadState(_downloadService.ActiveDownloads.Count, _downloadService.ActiveDownloads.Count > 0);
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Download Complete",
            Message = e.Download.FileName,
            Type = NotificationService.ToastType.Success,
            Icon = "\uE73E"
        });
    }

    private void OnDownloadFailed(object? sender, DownloadEventArgs e)
    {
        ToolbarViewModel.UpdateDownloadState(_downloadService.ActiveDownloads.Count, _downloadService.ActiveDownloads.Count > 0);
        _notificationService.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Download Failed",
            Message = $"{e.Download.FileName}: {e.Download.ErrorMessage}",
            Type = NotificationService.ToastType.Error,
            Icon = "\uE783"
        });
    }

    public void AdjustSidebarWidth(double delta)
    {
        var newWidth = Math.Clamp(SidebarWidth + delta, 200, 400);
        SidebarWidth = newWidth;
    }

    public void CommitSidebarWidth()
    {
        _settings.SidebarWidth = SidebarWidth;
        IsSidebarOpen = SidebarWidth > 0;
    }

    public void ToggleSidebar()
    {
        IsSidebarOpen = !IsSidebarOpen;
        if (IsSidebarOpen && SidebarWidth < 200)
        {
            SidebarWidth = 280;
        }
        else if (!IsSidebarOpen)
        {
            SidebarWidth = 0;
        }
    }

    [RelayCommand]
    private void NewTab()
    {
        _tabManager.CreateTab("compass:start");
    }

    [RelayCommand]
    private void NewPrivateWindow()
    {
        _browserService.CreateNewWindow("compass:start", true);
    }

    [RelayCommand]
    private void ToggleTabOverview()
    {
        TabOverviewViewModel.Toggle();
    }

    [RelayCommand]
    private void OpenSettings()
    {
        SettingsViewModel.Open();
    }
}