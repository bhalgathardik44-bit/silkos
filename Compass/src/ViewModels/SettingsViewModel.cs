using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Compass.Core;
using Compass.Models;
using Compass.Services;

namespace Compass.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ILogger<SettingsViewModel> _logger;
    private readonly ISettingsService _settings;
    private readonly IProfileManager _profileManager;
    private readonly IBrowserService _browserService;
    private readonly IHistoryService _historyService;
    private readonly IBookmarkService _bookmarkService;
    private readonly IContentBlockerService _contentBlockerService;

    public SettingsViewModel(
        ILogger<SettingsViewModel> logger,
        ISettingsService settings,
        IProfileManager profileManager,
        IBrowserService browserService,
        IHistoryService historyService,
        IBookmarkService bookmarkService,
        IContentBlockerService contentBlockerService)
    {
        _logger = logger;
        _settings = settings;
        _profileManager = profileManager;
        _browserService = browserService;
        _historyService = historyService;
        _bookmarkService = bookmarkService;
        _contentBlockerService = contentBlockerService;
    }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial SettingsSection ActiveSection { get; set; } = SettingsSection.General;

    public enum SettingsSection
    {
        General,
        Appearance,
        Search,
        Privacy,
        Profiles,
        Extensions,
        Advanced
    }

    public ObservableCollection<SettingsSectionItem> Sections { get; } = new()
    {
        new() { Section = SettingsSection.General, Title = "General", Icon = "\uE713" },
        new() { Section = SettingsSection.Appearance, Title = "Appearance", Icon = "\uE771" },
        new() { Section = SettingsSection.Search, Title = "Search", Icon = "\uE721" },
        new() { Section = SettingsSection.Privacy, Title = "Privacy & Security", Icon = "\uE72E" },
        new() { Section = SettingsSection.Profiles, Title = "Profiles", Icon = "\uE716" },
        new() { Section = SettingsSection.Extensions, Title = "Extensions", Icon = "\uE72B" },
        new() { Section = SettingsSection.Advanced, Title = "Advanced", Icon = "\uE718" }
    };

    public partial class SettingsSectionItem : ObservableObject
    {
        public SettingsSection Section { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }

    // General settings
    public string DefaultSearchEngine
    {
        get => _settings.DefaultSearchEngine;
        set => _settings.DefaultSearchEngine = value;
    }

    public bool SearchSuggestionsEnabled
    {
        get => _settings.SearchSuggestionsEnabled;
        set => _settings.SearchSuggestionsEnabled = value;
    }

    public bool WarnBeforeClosingMultipleTabs
    {
        get => _settings.WarnBeforeClosingMultipleTabs;
        set => _settings.WarnBeforeClosingMultipleTabs = value;
    }

    public bool OpenLinksInBackground
    {
        get => _settings.OpenLinksInBackground;
        set => _settings.OpenLinksInBackground = value;
    }

    // Appearance settings
    public AppTheme Theme
    {
        get => _settings.Theme;
        set => _settings.Theme = value;
    }

    public bool UseSystemTheme
    {
        get => _settings.UseSystemTheme;
        set => _settings.UseSystemTheme = value;
    }

    public bool ForceDarkPages
    {
        get => _settings.ForceDarkPages;
        set => _settings.ForceDarkPages = value;
    }

    public ToolbarLayout ToolbarLayout
    {
        get => _settings.ToolbarLayout;
        set => _settings.ToolbarLayout = value;
    }

    public bool ShowFavoritesBar
    {
        get => _settings.ShowFavoritesBar;
        set => _settings.ShowFavoritesBar = value;
    }

    public bool CompactTabs
    {
        get => _settings.CompactTabs;
        set => _settings.CompactTabs = value;
    }

    // Privacy settings
    public bool BlockTrackers
    {
        get => _settings.BlockTrackers;
        set => _settings.BlockTrackers = value;
    }

    public bool BlockAds
    {
        get => _settings.BlockAds;
        set => _settings.BlockAds = value;
    }

    public bool SendDoNotTrack
    {
        get => _settings.SendDoNotTrack;
        set => _settings.SendDoNotTrack = value;
    }

    public bool HttpsOnlyMode
    {
        get => _settings.HttpsOnlyMode;
        set => _settings.HttpsOnlyMode = value;
    }

    // Advanced settings
    public bool AutoSuspendTabs
    {
        get => _settings.AutoSuspendTabs;
        set => _settings.AutoSuspendTabs = value;
    }

    public int TabSuspendTimeoutMinutes
    {
        get => _settings.TabSuspendTimeoutMinutes;
        set => _settings.TabSuspendTimeoutMinutes = value;
    }

    public bool EnableDeveloperTools
    {
        get => _settings.EnableDeveloperTools;
        set => _settings.EnableDeveloperTools = value;
    }

    public string DownloadPath
    {
        get => _settings.DownloadPath;
        set => _settings.DownloadPath = value;
    }

    public bool AskWhereToSaveDownloads
    {
        get => _settings.AskWhereToSaveDownloads;
        set => _settings.AskWhereToSaveDownloads = value;
    }

    public bool ReducedMotion
    {
        get => _settings.ReducedMotion;
        set => _settings.ReducedMotion = value;
    }

    public double GlobalMotionSpeed
    {
        get => _settings.GlobalMotionSpeed;
        set => _settings.GlobalMotionSpeed = value;
    }

    // Profiles
    public ObservableCollection<ProfileViewModel> Profiles { get; } = new();

    public partial class ProfileViewModel : ObservableObject
    {
        public Profile Profile { get; set; } = null!;
        public bool IsActive { get; set; }
        public bool IsDefault { get; set; }
    }

    public void Open()
    {
        IsOpen = true;
        LoadProfiles();
    }

    public void Close()
    {
        IsOpen = false;
    }

    private void LoadProfiles()
    {
        Profiles.Clear();
        foreach (var profile in _profileManager.Profiles)
        {
            Profiles.Add(new ProfileViewModel
            {
                Profile = profile,
                IsActive = _profileManager.ActiveProfile == profile,
                IsDefault = profile.IsDefault
            });
        }
    }

    [RelayCommand]
    private void SetActiveSection(SettingsSection section)
    {
        ActiveSection = section;
        foreach (var s in Sections)
        {
            s.IsSelected = s.Section == section;
        }
    }

    [RelayCommand]
    private void AddProfile()
    {
        var profile = _profileManager.CreateProfile($"Profile {_profileManager.Profiles.Count + 1}");
        LoadProfiles();
    }

    [RelayCommand]
    private void SwitchProfile(ProfileViewModel profileVm)
    {
        _profileManager.SwitchProfile(profileVm.Profile);
        LoadProfiles();
    }

    [RelayCommand]
    private void DeleteProfile(ProfileViewModel profileVm)
    {
        if (profileVm.IsDefault) return;
        _profileManager.DeleteProfile(profileVm.Profile);
        LoadProfiles();
    }

    [RelayCommand]
    private async Task ClearHistoryAsync()
    {
        await _historyService.ClearAllHistoryAsync();
    }

    [RelayCommand]
    private async Task ClearCookiesAsync()
    {
        // Clear cookies via WebView2
    }

    [RelayCommand]
    private async Task ImportBookmarksAsync()
    {
        // Show file picker and import
    }

    [RelayCommand]
    private async Task ExportBookmarksAsync()
    {
        // Show file picker and export
    }

    [RelayCommand]
    private void SetAsDefaultBrowser()
    {
        // Register as default browser
    }

    [RelayCommand]
    private void CheckForUpdates()
    {
        // Check for updates
    }
}