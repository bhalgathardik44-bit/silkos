using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class TabStripViewModel : ObservableObject
{
    private readonly ITabManager _tabManager;
    private readonly ISettingsService _settings;
    private readonly IMotionService _motionService;
    private TabContentHost? _tabContentHost;

    public TabStripViewModel(
        ITabManager tabManager,
        ISettingsService settings,
        IMotionService motionService)
    {
        _tabManager = tabManager;
        _settings = settings;
        _motionService = motionService;

        _tabManager.TabAdded += OnTabAdded;
        _tabManager.TabRemoved += OnTabRemoved;
        _tabManager.ActiveTabChanged += OnActiveTabChanged;
        _tabManager.TabUpdated += OnTabUpdated;

        NewTabCommand = new RelayCommand(() => _tabManager.CreateTab("compass:start"));
        CloseTabCommand = new RelayCommand<TabViewModel>(vm => { if (vm != null) _tabManager.CloseTab(vm.Tab); });
        PinTabCommand = new RelayCommand<TabViewModel>(vm => { if (vm != null) { if (vm.Tab.IsPinned) _tabManager.UnpinTab(vm.Tab); else _tabManager.PinTab(vm.Tab); } });
        MuteTabCommand = new RelayCommand<TabViewModel>(vm => { if (vm != null) { if (vm.Tab.IsMuted) _tabManager.UnmuteTab(vm.Tab); else _tabManager.MuteTab(vm.Tab); } });
        DuplicateTabCommand = new RelayCommand<TabViewModel>(vm => { if (vm != null) _tabManager.DuplicateTab(vm.Tab); });
        ReopenClosedTabCommand = new RelayCommand(() => _tabManager.ReopenClosedTab());
        ShowTabOverviewCommand = new RelayCommand(() => { /* Handled by MainViewModel */ });
        MoveTabCommand = new RelayCommand<MoveTabArgs>(args => { if (args != null) _tabManager.MoveTab(args.Tab.Tab, args.TargetIndex); });
    }

    public RelayCommand NewTabCommand { get; }
    public RelayCommand<TabViewModel> CloseTabCommand { get; }
    public RelayCommand<TabViewModel> PinTabCommand { get; }
    public RelayCommand<TabViewModel> MuteTabCommand { get; }
    public RelayCommand<TabViewModel> DuplicateTabCommand { get; }
    public RelayCommand ReopenClosedTabCommand { get; }
    public RelayCommand ShowTabOverviewCommand { get; }
    public RelayCommand<MoveTabArgs> MoveTabCommand { get; }

    [ObservableProperty]
    public partial ObservableCollection<TabViewModel> Tabs { get; set; } = new();

    [ObservableProperty]
    public partial TabViewModel? ActiveTabViewModel { get; set; }

    public IEnumerable<TabViewModel> PinnedTabs => Tabs.Where(t => t.Tab.IsPinned).OrderBy(t => t.Tab.Index);
    public IEnumerable<TabViewModel> RegularTabs => Tabs.Where(t => !t.Tab.IsPinned).OrderBy(t => t.Tab.Index);

    public void Initialize(TabContentHost tabContentHost)
    {
        _tabContentHost = tabContentHost;
        
        foreach (var tab in _tabManager.Tabs)
        {
            AddTab(tab);
        }
    }

    public void UpdateActiveTab(Tab? tab)
    {
        if (tab == null) return;
        ActiveTabViewModel = Tabs.FirstOrDefault(t => t.Tab == tab);
    }

    private void OnTabAdded(object? sender, TabEventArgs e)
    {
        AddTab(e.Tab);
    }

    private void OnTabRemoved(object? sender, TabEventArgs e)
    {
        var tabVm = Tabs.FirstOrDefault(t => t.Tab == e.Tab);
        if (tabVm != null)
        {
            Tabs.Remove(tabVm);
        }
    }

    private void OnActiveTabChanged(object? sender, TabChangedEventArgs e)
    {
        if (ActiveTabViewModel != null)
        {
            ActiveTabViewModel.OnPropertyChanged(nameof(TabViewModel.IsActive));
        }

        ActiveTabViewModel = Tabs.FirstOrDefault(t => t.Tab == e.NewTab);
        
        if (ActiveTabViewModel != null)
        {
            ActiveTabViewModel.OnPropertyChanged(nameof(TabViewModel.IsActive));
        }

        // Update tab content host
        _tabContentHost?.SwitchToTab(e.NewTab);
    }

    private void OnTabUpdated(object? sender, TabEventArgs e)
    {
        // Force UI update for properties like IsLoading, LoadProgress, etc.
        var tabVm = Tabs.FirstOrDefault(t => t.Tab == e.Tab);
        tabVm?.OnPropertyChanged(nameof(TabViewModel.IsLoading));
        tabVm?.OnPropertyChanged(nameof(TabViewModel.LoadProgress));
        tabVm?.OnPropertyChanged(nameof(TabViewModel.HasAudio));
        tabVm?.OnPropertyChanged(nameof(TabViewModel.IsMuted));
    }

    private void AddTab(Tab tab)
    {
        var tabVm = new TabViewModel(tab);
        
        int insertIndex;
        if (tab.IsPinned)
        {
            insertIndex = Tabs.Count(t => t.Tab.IsPinned);
        }
        else
        {
            insertIndex = Tabs.Count;
        }
        
        Tabs.Insert(insertIndex, tabVm);
        
        if (tab.IsActive)
        {
            ActiveTabViewModel = tabVm;
        }

        OnPropertyChanged(nameof(PinnedTabs));
        OnPropertyChanged(nameof(RegularTabs));
    }
}

public partial class TabViewModel : ObservableObject
{
    public Tab Tab { get; }

    public TabViewModel(Tab tab)
    {
        Tab = tab;
        tab.PropertyChanged += OnTabPropertyChanged;
    }

    public string Title => Tab.Title;
    public string? FaviconUrl => Tab.FaviconUrl;
    public byte[]? FaviconData => Tab.FaviconData;
    public bool IsPinned => Tab.IsPinned;
    public bool IsActive => Tab.IsActive;
    public bool IsLoading => Tab.IsLoading;
    public double LoadProgress => Tab.LoadProgress;
    public bool HasAudio => Tab.HasAudio;
    public bool IsMuted => Tab.IsMuted;

    private void OnTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Tab.Title) or nameof(Tab.FaviconUrl) or nameof(Tab.FaviconData) 
            or nameof(Tab.IsPinned) or nameof(Tab.IsActive) or nameof(Tab.IsLoading) 
            or nameof(Tab.LoadProgress) or nameof(Tab.HasAudio) or nameof(Tab.IsMuted))
        {
            OnPropertyChanged(e.PropertyName);
        }
    }
}