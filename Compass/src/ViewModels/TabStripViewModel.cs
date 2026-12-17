using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
    }

    public void Initialize(TabContentHost tabContentHost)
    {
        _tabContentHost = tabContentHost;
        
        // Add existing tabs
        foreach (var tab in _tabManager.Tabs)
        {
            AddTab(tab);
        }
    }

    [ObservableProperty]
    public partial ObservableCollection<TabViewModel> Tabs { get; set; } = new();

    [ObservableProperty]
    public partial TabViewModel? ActiveTabViewModel { get; set; }

    [ObservableProperty]
    public partial bool IsCompactMode { get; set; } = true;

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
    }

    private void AddTab(Tab tab)
    {
        var tabVm = new TabViewModel(tab);
        
        // Insert at correct position (pinned tabs first)
        var insertIndex = Tabs.Count(t => !t.Tab.IsPinned);
        if (tab.IsPinned)
        {
            insertIndex = Tabs.Count(t => t.Tab.IsPinned);
        }
        
        Tabs.Insert(insertIndex, tabVm);
        
        if (tab.IsActive)
        {
            ActiveTabViewModel = tabVm;
        }
    }

    public void UpdateActiveTab(Tab? tab)
    {
        if (tab == null) return;
        
        ActiveTabViewModel = Tabs.FirstOrDefault(t => t.Tab == tab);
    }

    [RelayCommand]
    private void ActivateTab(TabViewModel tabVm)
    {
        _tabManager.ActivateTab(tabVm.Tab);
    }

    [RelayCommand]
    private void CloseTab(TabViewModel tabVm)
    {
        _tabManager.CloseTab(tabVm.Tab);
    }

    [RelayCommand]
    private void PinTab(TabViewModel tabVm)
    {
        if (tabVm.Tab.IsPinned)
            _tabManager.UnpinTab(tabVm.Tab);
        else
            _tabManager.PinTab(tabVm.Tab);
    }

    [RelayCommand]
    private void MuteTab(TabViewModel tabVm)
    {
        if (tabVm.Tab.IsMuted)
            _tabManager.UnmuteTab(tabVm.Tab);
        else
            _tabManager.MuteTab(tabVm.Tab);
    }

    [RelayCommand]
    private void DuplicateTab(TabViewModel tabVm)
    {
        _tabManager.DuplicateTab(tabVm.Tab);
    }

    [RelayCommand]
    private void ReopenClosedTab()
    {
        _tabManager.ReopenClosedTab();
    }

    [RelayCommand]
    private void ShowTabContextMenu(TabViewModel tabVm, object parameter)
    {
        // Show context menu for tab
    }
}