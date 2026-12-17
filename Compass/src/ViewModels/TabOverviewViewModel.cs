using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class TabOverviewViewModel : ObservableObject
{
    private readonly ILogger<TabOverviewViewModel> _logger;
    private readonly ITabManager _tabManager;
    private readonly IProfileManager _profileManager;

    public TabOverviewViewModel(
        ILogger<TabOverviewViewModel> logger,
        ITabManager tabManager,
        IProfileManager profileManager)
    {
        _logger = logger;
        _tabManager = tabManager;
        _profileManager = profileManager;
    }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<TabGroupOverview> TabGroups { get; set; } = new();

    [ObservableProperty]
    public partial string SearchQuery { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsSearching { get; set; }

    public partial class TabGroupOverview : ObservableObject
    {
        public TabGroup Group { get; set; } = null!;
        public ObservableCollection<TabThumbnail> Tabs { get; set; } = new();
        public bool IsExpanded { get; set; } = true;
    }

    public partial class TabThumbnail : ObservableObject
    {
        public Tab Tab { get; set; } = null!;
        public byte[]? Thumbnail { get; set; }
        public bool IsHovered { get; set; }
        public bool IsDragging { get; set; }
        public double Rotation { get; set; }
    }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        if (IsOpen)
        {
            LoadTabs();
        }
    }

    public void Close()
    {
        IsOpen = false;
        SearchQuery = string.Empty;
    }

    private void LoadTabs()
    {
        TabGroups.Clear();
        
        var profile = _profileManager.ActiveProfile;
        if (profile == null) return;

        foreach (var group in profile.TabGroups.OrderBy(g => g.Order))
        {
            var groupOverview = new TabGroupOverview
            {
                Group = group,
                IsExpanded = !group.IsCollapsed
            };

            foreach (var tab in group.Tabs.OrderBy(t => t.Index))
            {
                groupOverview.Tabs.Add(new TabThumbnail
                {
                    Tab = tab
                    // Thumbnail would be captured from WebView2
                });
            }

            TabGroups.Add(groupOverview);
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        // Filter tabs locally
        IsSearching = !string.IsNullOrWhiteSpace(value);
    }

    [RelayCommand]
    private void ActivateTab(TabThumbnail thumbnail)
    {
        _tabManager.ActivateTab(thumbnail.Tab);
        Close();
    }

    [RelayCommand]
    private void CloseTab(TabThumbnail thumbnail)
    {
        _tabManager.CloseTab(thumbnail.Tab);
    }

    [RelayCommand]
    private void ToggleGroupExpansion(TabGroupOverview group)
    {
        group.IsExpanded = !group.IsExpanded;
        group.Group.IsCollapsed = !group.IsExpanded;
    }

    [RelayCommand]
    private void NewTabInGroup(TabGroupOverview group)
    {
        _tabManager.CreateTab("compass:start", group.Group);
    }

    [RelayCommand]
    private void NewTabGroup()
    {
        // Create new tab group
    }

    [RelayCommand]
    private void CloseTabGroup(TabGroupOverview group)
    {
        // Close all tabs in group and remove group
    }
}