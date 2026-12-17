using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.Services;

public sealed class TabManager : ITabManager, INotifyPropertyChanged
{
    private readonly ILogger<TabManager> _logger;
    private readonly IProfileManager _profileManager;
    private readonly ISettingsService _settings;
    private readonly CoreWebView2Environment _webViewEnvironment;
    private readonly CoreWebView2Environment _privateWebViewEnvironment;
    private readonly ObservableCollection<Tab> _tabs = new();
    private readonly List<ClosedTabInfo> _recentlyClosed = new();
    private readonly SemaphoreSlim _suspendLock = new(1, 1);
    private Timer? _suspendTimer;

    public event EventHandler<TabChangedEventArgs>? ActiveTabChanged;
    public event EventHandler<TabEventArgs>? TabAdded;
    public event EventHandler<TabEventArgs>? TabRemoved;
    public event EventHandler<TabEventArgs>? TabUpdated;
    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<Tab> Tabs => _tabs;
    public Tab? ActiveTab => _tabs.FirstOrDefault(t => t.IsActive);

    public TabManager(
        ILogger<TabManager> logger,
        IProfileManager profileManager,
        ISettingsService settings)
    {
        _logger = logger;
        _profileManager = profileManager;
        _settings = settings;

        // Initialize WebView2 environments
        InitializeWebViewEnvironmentsAsync().GetAwaiter().GetResult();

        // Start suspend timer if enabled
        if (_settings.AutoSuspendTabs)
        {
            StartSuspendTimer();
        }

        _settings.SettingChanged += OnSettingChanged;
    }

    private async Task InitializeWebViewEnvironmentsAsync()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var userDataFolder = Path.Combine(appData, "Compass", "WebView2");
        var privateUserDataFolder = Path.Combine(appData, "Compass", "WebView2_Private");

        Directory.CreateDirectory(userDataFolder);
        Directory.CreateDirectory(privateUserDataFolder);

        _webViewEnvironment = await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: userDataFolder,
            options: new CoreWebView2EnvironmentOptions
            {
                AllowSingleSignOnUsingOSPrimaryAccount = false,
                ExclusiveUserDataFolderAccess = true
            });

        _privateWebViewEnvironment = await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: privateUserDataFolder,
            options: new CoreWebView2EnvironmentOptions
            {
                AllowSingleSignOnUsingOSPrimaryAccount = false,
                ExclusiveUserDataFolderAccess = true
            });
    }

    private void OnSettingChanged(object? sender, SettingChangedEventArgs e)
    {
        if (e.Key == nameof(ISettingsService.AutoSuspendTabs) ||
            e.Key == nameof(ISettingsService.TabSuspendTimeoutMinutes))
        {
            if (_settings.AutoSuspendTabs)
            {
                StartSuspendTimer();
            }
            else
            {
                StopSuspendTimer();
            }
        }
    }

    private void StartSuspendTimer()
    {
        StopSuspendTimer();
        _suspendTimer = new Timer(async _ => await SuspendBackgroundTabsAsync(), null,
            TimeSpan.FromMinutes(_settings.TabSuspendTimeoutMinutes),
            TimeSpan.FromMinutes(_settings.TabSuspendTimeoutMinutes));
    }

    private void StopSuspendTimer()
    {
        _suspendTimer?.Dispose();
        _suspendTimer = null;
    }

    public Tab CreateTab(string? url = null, bool isPrivate = false, TabGroup? group = null)
    {
        var profile = _profileManager.ActiveProfile ?? throw new InvalidOperationException("No active profile");
        var environment = isPrivate ? _privateWebViewEnvironment : _webViewEnvironment;

        var tab = new Tab
        {
            ProfileId = profile.Id,
            GroupId = group?.Id,
            IsPrivate = isPrivate,
            Url = url ?? "compass:start",
            Title = "New Tab",
            Index = _tabs.Count(t => t.GroupId == group?.Id),
            CreatedAt = DateTime.UtcNow,
            LastAccessedAt = DateTime.UtcNow
        };

        // Initialize WebView2 for this tab (done lazily when tab becomes active)
        _tabs.Add(tab);
        ReindexTabs(group?.Id);
        TabAdded?.Invoke(this, new TabEventArgs { Tab = tab });
        OnPropertyChanged(nameof(Tabs));

        if (ActiveTab == null || !background)
        {
            ActivateTab(tab);
        }

        return tab;
    }

    public void CloseTab(Tab tab)
    {
        if (!_tabs.Contains(tab)) return;

        var wasActive = tab.IsActive;
        var index = _tabs.IndexOf(tab);
        var groupId = tab.GroupId;

        // Store for undo
        _recentlyClosed.Insert(0, new ClosedTabInfo
        {
            Tab = tab,
            ClosedAt = DateTime.UtcNow,
            TabIndex = index,
            Group = _tabs.FirstOrDefault(t => t.Id == groupId)?.GroupId != null ? 
                new TabGroup { Id = groupId.Value } : null
        });

        if (_recentlyClosed.Count > 10)
        {
            _recentlyClosed.RemoveAt(_recentlyClosed.Count - 1);
        }

        _tabs.Remove(tab);
        ReindexTabs(groupId);
        TabRemoved?.Invoke(this, new TabEventArgs { Tab = tab });
        OnPropertyChanged(nameof(Tabs));

        // Activate adjacent tab if closed tab was active
        if (wasActive)
        {
            var newActive = _tabs.ElementAtOrDefault(index) ?? _tabs.LastOrDefault();
            if (newActive != null)
            {
                ActivateTab(newActive);
            }
        }

        // Dispose WebView2 if created
        DisposeTabWebView(tab);
    }

    public void ActivateTab(Tab tab)
    {
        if (!_tabs.Contains(tab)) return;

        var oldActive = ActiveTab;
        if (oldActive == tab) return;

        if (oldActive != null)
        {
            oldActive.IsActive = false;
            oldActive.LastAccessedAt = DateTime.UtcNow;
        }

        tab.IsActive = true;
        tab.LastAccessedAt = DateTime.UtcNow;

        ActiveTabChanged?.Invoke(this, new TabChangedEventArgs { OldTab = oldActive, NewTab = tab });
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
        OnPropertyChanged(nameof(ActiveTab));
    }

    public void MoveTab(Tab tab, int newIndex)
    {
        if (!_tabs.Contains(tab)) return;

        var currentIndex = _tabs.IndexOf(tab);
        if (currentIndex == newIndex) return;

        var groupId = tab.GroupId;
        var groupTabs = _tabs.Where(t => t.GroupId == groupId).ToList();
        var groupIndex = groupTabs.IndexOf(tab);
        var newGroupIndex = Math.Clamp(newIndex, 0, groupTabs.Count - 1);

        if (groupIndex == newGroupIndex) return;

        groupTabs.RemoveAt(groupIndex);
        groupTabs.Insert(newGroupIndex, tab);
        ReindexTabs(groupId);
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
    }

    public void MoveTabToGroup(Tab tab, TabGroup group)
    {
        if (!_tabs.Contains(tab)) return;

        var oldGroupId = tab.GroupId;
        tab.GroupId = group.Id;
        tab.Index = _tabs.Count(t => t.GroupId == group.Id);

        ReindexTabs(oldGroupId);
        ReindexTabs(group.Id);
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
    }

    public void MoveTabToNewWindow(Tab tab)
    {
        // This would create a new window with the tab
        // Implementation depends on WindowManager
        _logger.LogInformation("Move tab to new window: {TabId}", tab.Id);
    }

    public void PinTab(Tab tab)
    {
        if (!_tabs.Contains(tab) || tab.IsPinned) return;
        tab.IsPinned = true;
        MoveTabToPinnedArea(tab);
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
    }

    public void UnpinTab(Tab tab)
    {
        if (!_tabs.Contains(tab) || !tab.IsPinned) return;
        tab.IsPinned = false;
        MoveTabToUnpinnedArea(tab);
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
    }

    public void MuteTab(Tab tab)
    {
        if (!_tabs.Contains(tab)) return;
        tab.IsMuted = true;
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
    }

    public void UnmuteTab(Tab tab)
    {
        if (!_tabs.Contains(tab)) return;
        tab.IsMuted = false;
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
    }

    public void DuplicateTab(Tab tab)
    {
        if (!_tabs.Contains(tab)) return;
        var newTab = CreateTab(tab.Url, tab.IsPrivate, _tabs.FirstOrDefault(t => t.Id == tab.GroupId) as TabGroup);
        newTab.NavigationHistory = new List<NavigationEntry>(tab.NavigationHistory);
        newTab.NavigationIndex = tab.NavigationIndex;
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = newTab });
    }

    public void ReopenClosedTab()
    {
        if (_recentlyClosed.Count == 0) return;

        var closedInfo = _recentlyClosed[0];
        _recentlyClosed.RemoveAt(0);

        var tab = closedInfo.Tab;
        tab.IsActive = false; // Will be activated by CreateTab logic
        _tabs.Add(tab);
        ReindexTabs(tab.GroupId);
        ActivateTab(tab);
        TabAdded?.Invoke(this, new TabEventArgs { Tab = tab });
    }

    public IReadOnlyList<ClosedTabInfo> GetRecentlyClosedTabs() => _recentlyClosed.AsReadOnly();

    public void ClearRecentlyClosedTabs() => _recentlyClosed.Clear();

    public async Task SuspendBackgroundTabsAsync()
    {
        if (!_settings.AutoSuspendTabs) return;

        await _suspendLock.WaitAsync();
        try
        {
            var activeTab = ActiveTab;
            var tabsToSuspend = _tabs
                .Where(t => t != activeTab && !t.IsPinned && !t.HasAudio && t.State == TabState.Loaded)
                .ToList();

            foreach (var tab in tabsToSuspend)
            {
                await SuspendTabAsync(tab);
            }
        }
        finally
        {
            _suspendLock.Release();
        }
    }

    public void ResumeTab(Tab tab)
    {
        if (tab.State != TabState.Suspended) return;
        tab.State = TabState.Loading;
        tab.SuspendedAt = null;
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
        // WebView2 will be recreated when tab is activated
    }

    private async Task SuspendTabAsync(Tab tab)
    {
        try
        {
            // Try to suspend WebView2
            // Note: WebView2 TrySuspend is called on the CoreWebView2Controller
            // This is a placeholder - actual implementation needs access to the controller
            tab.State = TabState.Suspended;
            tab.SuspendedAt = DateTime.UtcNow;
            TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
            _logger.LogDebug("Suspended tab {TabId}", tab.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to suspend tab {TabId}", tab.Id);
        }
    }

    private void MoveTabToPinnedArea(Tab tab)
    {
        var groupId = tab.GroupId;
        var pinnedTabs = _tabs.Where(t => t.GroupId == groupId && t.IsPinned).ToList();
        var unpinnedTabs = _tabs.Where(t => t.GroupId == groupId && !t.IsPinned).ToList();

        var newOrder = pinnedTabs.Concat(unpinnedTabs).ToList();
        for (int i = 0; i < newOrder.Count; i++)
        {
            newOrder[i].Index = i;
        }
    }

    private void MoveTabToUnpinnedArea(Tab tab)
    {
        var groupId = tab.GroupId;
        var pinnedTabs = _tabs.Where(t => t.GroupId == groupId && t.IsPinned).ToList();
        var unpinnedTabs = _tabs.Where(t => t.GroupId == groupId && !t.IsPinned).ToList();

        var newOrder = pinnedTabs.Concat(unpinnedTabs).ToList();
        for (int i = 0; i < newOrder.Count; i++)
        {
            newOrder[i].Index = i;
        }
    }

    private void ReindexTabs(long? groupId)
    {
        var groupTabs = _tabs.Where(t => t.GroupId == groupId).OrderBy(t => t.Index).ToList();
        for (int i = 0; i < groupTabs.Count; i++)
        {
            groupTabs[i].Index = i;
        }
    }

    private void DisposeTabWebView(Tab tab)
    {
        // Dispose WebView2 controller if exists
        // This would be implemented with a dictionary mapping Tab to CoreWebView2Controller
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    // Helper property for background tab creation
    private bool background = false;
}