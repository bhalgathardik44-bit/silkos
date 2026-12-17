using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class ToolbarViewModel : ObservableObject
{
    private readonly ITabManager _tabManager;
    private readonly ISettingsService _settings;
    private readonly IBrowserService _browserService;
    private readonly INotificationService _notificationService;
    private UnifiedToolbar? _toolbar;

    public ToolbarViewModel(
        ITabManager tabManager,
        ISettingsService settings,
        IBrowserService browserService,
        INotificationService notificationService)
    {
        _tabManager = tabManager;
        _settings = settings;
        _browserService = browserService;
        _notificationService = notificationService;
    }

    public void Initialize(UnifiedToolbar toolbar)
    {
        _toolbar = toolbar;
    }

    [ObservableProperty]
    public partial bool CanGoBack { get; set; }

    [ObservableProperty]
    public partial bool CanGoForward { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial double LoadProgress { get; set; }

    [ObservableProperty]
    public partial string SecurityIcon { get; set; } = "\uE72E"; // Lock icon

    [ObservableProperty]
    public partial string SecurityTooltip { get; set; } = "Connection is secure";

    [ObservableProperty]
    public partial bool ShowDownloadsButton { get; set; }

    [ObservableProperty]
    public partial int ActiveDownloadCount { get; set; }

    [RelayCommand]
    private void GoBack()
    {
        _tabManager.ActiveTab?.GoBack();
    }

    [RelayCommand]
    private void GoForward()
    {
        _tabManager.ActiveTab?.GoForward();
    }

    [RelayCommand]
    private void ReloadOrStop()
    {
        var tab = _tabManager.ActiveTab;
        if (tab == null) return;

        if (tab.IsLoading)
        {
            tab.Stop();
        }
        else
        {
            tab.Reload();
        }
    }

    [RelayCommand]
    private void NewTab()
    {
        _tabManager.CreateTab("compass:start");
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        // Handled by MainViewModel
    }

    [RelayCommand]
    private void ShowTabOverview()
    {
        // Handled by MainViewModel
    }

    [RelayCommand]
    private void ShowDownloads()
    {
        // Handled by MainViewModel
    }

    [RelayCommand]
    private void ShowOverflowMenu(UIElement anchor)
    {
        // Show context menu at anchor
    }

    public void UpdateForTab(Tab? tab)
    {
        if (tab == null)
        {
            CanGoBack = false;
            CanGoForward = false;
            IsLoading = false;
            LoadProgress = 0;
            SecurityIcon = "\uE72E";
            SecurityTooltip = "Connection is secure";
            return;
        }

        CanGoBack = tab.CanGoBack;
        CanGoForward = tab.CanGoForward;
        IsLoading = tab.IsLoading;
        LoadProgress = tab.LoadProgress;

        // Update security icon based on tab's connection state
        UpdateSecurityIndicator(tab);
    }

    private void UpdateSecurityIndicator(Tab tab)
    {
        try
        {
            var uri = new Uri(tab.Url);
            if (uri.Scheme == "https")
            {
                SecurityIcon = "\uE72E"; // Lock
                SecurityTooltip = "Connection is secure";
            }
            else if (uri.Scheme == "http")
            {
                SecurityIcon = "\uE7BA"; // Warning
                SecurityTooltip = "Connection is not secure";
            }
            else if (uri.Scheme == "compass")
            {
                SecurityIcon = "\uE72E"; // Lock for internal pages
                SecurityTooltip = "Internal page";
            }
            else
            {
                SecurityIcon = "\uE7BA";
                SecurityTooltip = "Unknown protocol";
            }
        }
        catch
        {
            SecurityIcon = "\uE7BA";
            SecurityTooltip = "Invalid URL";
        }
    }

    public void UpdateDownloadState(int count, bool hasActive)
    {
        ActiveDownloadCount = count;
        ShowDownloadsButton = hasActive || count > 0;
    }
}