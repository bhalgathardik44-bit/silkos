using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class TabOverviewViewModel : ObservableObject
{
    private readonly ILogger<TabOverviewViewModel> _logger;
    private readonly ITabManager _tabManager;
    private readonly ITabGroupService _tabGroupService;
    private readonly IMotionService _motionService;
    private readonly INotificationService _notificationService;
    private bool _isOpen = false;

    public TabOverviewViewModel(
        ILogger<TabOverviewViewModel> logger,
        ITabManager tabManager,
        ITabGroupService tabGroupService,
        IMotionService motionService,
        INotificationService notificationService)
    {
        _logger = logger;
        _tabManager = tabManager;
        _tabGroupService = tabGroupService;
        _motionService = motionService;
        _notificationService = notificationService;

        _tabManager.TabAdded += (s, e) => UpdateTabs();
        _tabManager.TabRemoved += (s, e) => UpdateTabs();
        _tabManager.ActiveTabChanged += (s, e) => UpdateTabs();
        _tabGroupService.GroupAdded += (s, e) => UpdateTabs();
        _tabGroupService.GroupRemoved += (s, e) => UpdateTabs();
        _tabGroupService.GroupUpdated += (s, e) => UpdateTabs();
    }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<TabOverviewGroup> Groups { get; set; } = new();

    [ObservableProperty]
    public partial Tab? HoveredTab { get; set; }

    public void Initialize()
    {
        UpdateTabs();
    }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        if (IsOpen)
        {
            UpdateTabs();
            _motionService?.CreateSpring(new SpringConfig { Stiffness = 280, Damping = 30, Mass = 1 });
        }
    }

    public void Close()
    {
        IsOpen = false;
    }

    private void UpdateTabs()
    {
        var groups = new List<TabOverviewGroup>();

        // Get all tab groups
        var tabGroups = _tabGroupService.Groups.OrderBy(g => g.Order).ToList();

        // Create a group for each tab group
        foreach (var tabGroup in tabGroups)
        {
            var tabsInGroup = _tabManager.Tabs
                .Where(t => t.GroupId == tabGroup.Id)
                .OrderBy(t => t.Index)
                .Select(t => new TabOverviewItem(t))
                .ToList();

            if (tabsInGroup.Count > 0)
            {
                groups.Add(new TabOverviewGroup
                {
                    Group = tabGroup,
                    Tabs = new ObservableCollection<TabOverviewItem>(tabsInGroup),
                    IsCollapsed = tabGroup.IsCollapsed
                });
            }
        }

        // Add ungrouped tabs
        var ungroupedTabs = _tabManager.Tabs
            .Where(t => t.GroupId == null)
            .OrderBy(t => t.Index)
            .Select(t => new TabOverviewItem(t))
            .ToList();

        if (ungroupedTabs.Count > 0)
        {
            groups.Insert(0, new TabOverviewGroup
            {
                Group = null,
                Tabs = new ObservableCollection<TabOverviewItem>(ungroupedTabs),
                IsCollapsed = false
            });
        }

        Groups.Clear();
        foreach (var g in groups)
        {
            Groups.Add(g);
        }
    }

    [RelayCommand]
    private void ActivateTab(TabOverviewItem item)
    {
        if (item?.Tab != null)
        {
            _tabManager.ActivateTab(item.Tab);
            Close();
        }
    }

    [RelayCommand]
    private void CloseTab(TabOverviewItem item)
    {
        if (item?.Tab != null)
        {
            _tabManager.CloseTab(item.Tab);
        }
    }

    [RelayCommand]
    private void CloseGroup(TabOverviewGroup group)
    {
        if (group?.Group != null)
        {
            var tabsToClose = group.Tabs.Select(t => t.Tab).ToList();
            foreach (var tab in tabsToClose)
            {
                _tabManager.CloseTab(tab);
            }
        }
    }

    [RelayCommand]
    private void ToggleGroupCollapse(TabOverviewGroup group)
    {
        if (group?.Group != null)
        {
            group.Group.IsCollapsed = !group.Group.IsCollapsed;
            group.IsCollapsed = group.Group.IsCollapsed;
            _tabGroupService.UpdateGroup(group.Group);
        }
    }

    [RelayCommand]
    private void NewTabInGroup(TabOverviewGroup group)
    {
        _tabManager.CreateTab("compass:start", false, group.Group);
        Close();
    }

    [RelayCommand]
    private void PinTab(TabOverviewItem item)
    {
        if (item?.Tab != null)
        {
            if (item.Tab.IsPinned)
                _tabManager.UnpinTab(item.Tab);
            else
                _tabManager.PinTab(item.Tab);
        }
    }

    [RelayCommand]
    private void ReopenClosedTab()
    {
        _tabManager.ReopenClosedTab();
    }

    [RelayCommand]
    private void CreateNewGroup()
    {
        _tabGroupService.CreateGroup("New Group");
    }
}

public partial class TabOverviewGroup : ObservableObject
{
    public TabGroup? Group { get; set; }
    public ObservableCollection<TabOverviewItem> Tabs { get; set; } = new();
    
    [ObservableProperty]
    public partial bool IsCollapsed { get; set; }

    public string DisplayName => Group?.Name ?? "Ungrouped";
    public string? Color => Group?.Color;
    public int TabCount => Tabs.Count;
}

public partial class TabOverviewItem : ObservableObject
{
    public Tab Tab { get; }

    public TabOverviewItem(Tab tab)
    {
        Tab = tab;
        tab.PropertyChanged += OnTabPropertyChanged;
    }

    public string Title => Tab.Title;
    public string? Url => Tab.Url;
    public bool IsActive => Tab.IsActive;
    public bool IsPinned => Tab.IsPinned;
    public bool IsLoading => Tab.IsLoading;
    public double LoadProgress => Tab.LoadProgress;
    public bool HasAudio => Tab.HasAudio;
    public bool IsMuted => Tab.IsMuted;
    public byte[]? FaviconData => Tab.FaviconData;

    private void OnTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Tab.Title) or nameof(Tab.Url) or nameof(Tab.IsActive) 
            or nameof(Tab.IsPinned) or nameof(Tab.IsLoading) or nameof(Tab.LoadProgress)
            or nameof(Tab.HasAudio) or nameof(Tab.IsMuted) or nameof(Tab.FaviconData))
        {
            OnPropertyChanged(e.PropertyName);
        }
    }
}