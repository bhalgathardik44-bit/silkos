using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using Microsoft.Data.Sqlite;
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
    private readonly Dictionary<long, CoreWebView2Controller> _controllers = new();
    private Timer? _suspendTimer;
    private Timer? _sessionSaveTimer;
    private long _nextTabId = 1;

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

        InitializeWebViewEnvironmentsAsync().GetAwaiter().GetResult();

        if (_settings.AutoSuspendTabs)
        {
            StartSuspendTimer();
        }

        StartSessionSaveTimer();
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

    private void StartSessionSaveTimer()
    {
        _sessionSaveTimer = new Timer(async _ => await SaveSessionAsync(), null,
            TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
    }

    public Tab CreateTab(string? url = null, bool isPrivate = false, TabGroup? group = null)
    {
        var profile = _profileManager.ActiveProfile ?? throw new InvalidOperationException("No active profile");
        var environment = isPrivate ? _privateWebViewEnvironment : _webViewEnvironment;

        var tab = new Tab
        {
            Id = _nextTabId++,
            ProfileId = profile.Id,
            GroupId = group?.Id,
            IsPrivate = isPrivate,
            Url = url ?? "compass:start",
            Title = "New Tab",
            Index = _tabs.Count(t => t.GroupId == group?.Id),
            CreatedAt = DateTime.UtcNow,
            LastAccessedAt = DateTime.UtcNow
        };

        _tabs.Add(tab);
        ReindexTabs(group?.Id);
        TabAdded?.Invoke(this, new TabEventArgs { Tab = tab });
        OnPropertyChanged(nameof(Tabs));

        if (ActiveTab == null)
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

        _recentlyClosed.Insert(0, new ClosedTabInfo
        {
            Tab = tab,
            ClosedAt = DateTime.UtcNow,
            TabIndex = index,
            Group = groupId.HasValue ? new TabGroup { Id = groupId.Value } : null
        });

        if (_recentlyClosed.Count > 10)
        {
            _recentlyClosed.RemoveAt(_recentlyClosed.Count - 1);
        }

        _tabs.Remove(tab);
        ReindexTabs(groupId);
        TabRemoved?.Invoke(this, new TabEventArgs { Tab = tab });
        OnPropertyChanged(nameof(Tabs));

        DisposeTabWebView(tab);

        if (wasActive)
        {
            var newActive = _tabs.ElementAtOrDefault(index) ?? _tabs.LastOrDefault();
            if (newActive != null)
            {
                ActivateTab(newActive);
            }
        }

        _ = SaveSessionAsync();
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

        if (tab.State == TabState.Suspended)
        {
            ResumeTab(tab);
        }

        ActiveTabChanged?.Invoke(this, new TabChangedEventArgs { OldTab = oldActive, NewTab = tab });
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
        OnPropertyChanged(nameof(ActiveTab));

        _ = SaveSessionAsync();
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

        _ = SaveSessionAsync();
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

        _ = SaveSessionAsync();
    }

    public void MoveTabToNewWindow(Tab tab)
    {
        _logger.LogInformation("Move tab to new window: {TabId}", tab.Id);
    }

    public void PinTab(Tab tab)
    {
        if (!_tabs.Contains(tab) || tab.IsPinned) return;
        tab.IsPinned = true;
        MoveTabToPinnedArea(tab);
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
        _ = SaveSessionAsync();
    }

    public void UnpinTab(Tab tab)
    {
        if (!_tabs.Contains(tab) || !tab.IsPinned) return;
        tab.IsPinned = false;
        MoveTabToUnpinnedArea(tab);
        TabUpdated?.Invoke(this, new TabEventArgs { Tab = tab });
        _ = SaveSessionAsync();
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
        tab.IsActive = false;
        _tabs.Add(tab);
        ReindexTabs(tab.GroupId);
        ActivateTab(tab);
        TabAdded?.Invoke(this, new TabEventArgs { Tab = tab });

        _ = SaveSessionAsync();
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
    }

    private async Task SuspendTabAsync(Tab tab)
    {
        try
        {
            if (_controllers.TryGetValue(tab.Id, out var controller))
            {
                controller.TrySuspend();
            }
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

    public void RegisterController(Tab tab, CoreWebView2Controller controller)
    {
        _controllers[tab.Id] = controller;
    }

    public CoreWebView2Environment GetEnvironment(bool isPrivate)
    {
        return isPrivate ? _privateWebViewEnvironment : _webViewEnvironment;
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
        if (_controllers.TryGetValue(tab.Id, out var controller))
        {
            controller.Dispose();
            _controllers.Remove(tab.Id);
        }
    }

    private async Task SaveSessionAsync()
    {
        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var compassDir = Path.Combine(appData, "Compass");
            var sessionFile = Path.Combine(compassDir, "session.json");

            var sessionData = new SessionData
            {
                Tabs = _tabs.Select(t => new SessionTab
                {
                    Id = t.Id,
                    ProfileId = t.ProfileId,
                    GroupId = t.GroupId,
                    Index = t.Index,
                    IsPinned = t.IsPinned,
                    IsPrivate = t.IsPrivate,
                    IsMuted = t.IsMuted,
                    Url = t.Url,
                    Title = t.Title,
                    FaviconUrl = t.FaviconUrl,
                    NavigationHistory = t.NavigationHistory,
                    NavigationIndex = t.NavigationIndex
                }).ToList(),
                ActiveTabId = ActiveTab?.Id
            };

            var json = JsonSerializer.Serialize(sessionData, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(sessionFile, json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save session");
        }
    }

    public async Task RestoreSessionAsync()
    {
        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var sessionFile = Path.Combine(appData, "Compass", "session.json");

            if (!File.Exists(sessionFile)) return;

            var json = await File.ReadAllTextAsync(sessionFile);
            var sessionData = JsonSerializer.Deserialize<SessionData>(json);

            if (sessionData?.Tabs == null || sessionData.Tabs.Count == 0) return;

            foreach (var sessionTab in sessionData.Tabs.OrderBy(t => t.Index))
            {
                var tab = new Tab
                {
                    Id = _nextTabId++,
                    ProfileId = sessionTab.ProfileId,
                    GroupId = sessionTab.GroupId,
                    Index = sessionTab.Index,
                    IsPinned = sessionTab.IsPinned,
                    IsPrivate = sessionTab.IsPrivate,
                    IsMuted = sessionTab.IsMuted,
                    Url = sessionTab.Url,
                    Title = sessionTab.Title,
                    FaviconUrl = sessionTab.FaviconUrl,
                    NavigationHistory = sessionTab.NavigationHistory ?? new(),
                    NavigationIndex = sessionTab.NavigationIndex,
                    CreatedAt = DateTime.UtcNow,
                    LastAccessedAt = DateTime.UtcNow,
                    State = TabState.Loaded
                };

                _tabs.Add(tab);
            }

            ReindexTabs(null);

            foreach (var tab in _tabs)
            {
                TabAdded?.Invoke(this, new TabEventArgs { Tab = tab });
            }

            if (sessionData.ActiveTabId.HasValue)
            {
                var activeTab = _tabs.FirstOrDefault(t => t.Id == sessionData.ActiveTabId.Value);
                if (activeTab != null)
                {
                    ActivateTab(activeTab);
                }
            }
            else if (_tabs.Count > 0)
            {
                ActivateTab(_tabs[0]);
            }

            OnPropertyChanged(nameof(Tabs));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to restore session, creating new tab");
            CreateTab("compass:start");
        }
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Shutdown()
    {
        _suspendTimer?.Dispose();
        _sessionSaveTimer?.Dispose();
        _settings.SettingChanged -= OnSettingChanged;
        
        foreach (var controller in _controllers.Values)
        {
            controller.Dispose();
        }
        _controllers.Clear();

        SaveSessionAsync().GetAwaiter().GetResult();
    }
}

public record SessionData
{
    public List<SessionTab> Tabs { get; set; } = new();
    public long? ActiveTabId { get; set; }
}

public record SessionTab
{
    public long Id { get; set; }
    public long ProfileId { get; set; }
    public long? GroupId { get; set; }
    public int Index { get; set; }
    public bool IsPinned { get; set; }
    public bool IsPrivate { get; set; }
    public bool IsMuted { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? FaviconUrl { get; set; }
    public List<NavigationEntry> NavigationHistory { get; set; } = new();
    public int NavigationIndex { get; set; } = -1;
}