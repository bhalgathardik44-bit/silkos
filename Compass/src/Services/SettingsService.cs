using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class SettingsService : ISettingsService, INotifyPropertyChanged
{
    private readonly ILogger<SettingsService> _logger;
    private readonly string _dbPath;
    private readonly Dictionary<string, object> _cache = new();
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public event EventHandler<SettingChangedEventArgs>? SettingChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public SettingsService(ILogger<SettingsService> logger)
    {
        _logger = logger;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var compassDir = Path.Combine(appData, "Compass");
        Directory.CreateDirectory(compassDir);
        _dbPath = Path.Combine(compassDir, "compass.db");
        InitializeDatabaseAsync().GetAwaiter().GetResult();
        LoadSettingsAsync().GetAwaiter().GetResult();
    }

    private async Task InitializeDatabaseAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Settings (
                    Id INTEGER PRIMARY KEY CHECK (Id = 1),
                    Theme INTEGER NOT NULL DEFAULT 2,
                    UseSystemTheme INTEGER NOT NULL DEFAULT 1,
                    ForceDarkPages INTEGER NOT NULL DEFAULT 0,
                    ToolbarLayout INTEGER NOT NULL DEFAULT 0,
                    ShowFavoritesBar INTEGER NOT NULL DEFAULT 0,
                    SidebarWidth REAL NOT NULL DEFAULT 280,
                    CompactTabs INTEGER NOT NULL DEFAULT 1,
                    DefaultSearchEngine TEXT NOT NULL DEFAULT 'DuckDuckGo',
                    SearchSuggestionsEnabled INTEGER NOT NULL DEFAULT 1,
                    AutoSuspendTabs INTEGER NOT NULL DEFAULT 1,
                    TabSuspendTimeoutMinutes INTEGER NOT NULL DEFAULT 15,
                    WarnBeforeClosingMultipleTabs INTEGER NOT NULL DEFAULT 1,
                    OpenLinksInBackground INTEGER NOT NULL DEFAULT 0,
                    BlockTrackers INTEGER NOT NULL DEFAULT 1,
                    BlockAds INTEGER NOT NULL DEFAULT 0,
                    TrackerListUrl TEXT NOT NULL DEFAULT 'https://easylist.to/easylist/easylist.txt',
                    SendDoNotTrack INTEGER NOT NULL DEFAULT 1,
                    HttpsOnlyMode INTEGER NOT NULL DEFAULT 0,
                    EnableExtensions INTEGER NOT NULL DEFAULT 0,
                    EnableDeveloperTools INTEGER NOT NULL DEFAULT 1,
                    DownloadPath TEXT NOT NULL DEFAULT '',
                    AskWhereToSaveDownloads INTEGER NOT NULL DEFAULT 0,
                    ReducedMotion INTEGER NOT NULL DEFAULT 0,
                    GlobalMotionSpeed REAL NOT NULL DEFAULT 1.0,
                    ShowTabAudioIndicator INTEGER NOT NULL DEFAULT 1,
                    ShowTabCloseButtonOnHover INTEGER NOT NULL DEFAULT 1
                );
                
                INSERT OR IGNORE INTO Settings (Id) VALUES (1);";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task LoadSettingsAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM Settings WHERE Id = 1";
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                _cache["Theme"] = (AppTheme)reader.GetInt32(1);
                _cache["UseSystemTheme"] = reader.GetBoolean(2);
                _cache["ForceDarkPages"] = reader.GetBoolean(3);
                _cache["ToolbarLayout"] = (ToolbarLayout)reader.GetInt32(4);
                _cache["ShowFavoritesBar"] = reader.GetBoolean(5);
                _cache["SidebarWidth"] = reader.GetDouble(6);
                _cache["CompactTabs"] = reader.GetBoolean(7);
                _cache["DefaultSearchEngine"] = reader.GetString(8);
                _cache["SearchSuggestionsEnabled"] = reader.GetBoolean(9);
                _cache["AutoSuspendTabs"] = reader.GetBoolean(10);
                _cache["TabSuspendTimeoutMinutes"] = reader.GetInt32(11);
                _cache["WarnBeforeClosingMultipleTabs"] = reader.GetBoolean(12);
                _cache["OpenLinksInBackground"] = reader.GetBoolean(13);
                _cache["BlockTrackers"] = reader.GetBoolean(14);
                _cache["BlockAds"] = reader.GetBoolean(15);
                _cache["TrackerListUrl"] = reader.GetString(16);
                _cache["SendDoNotTrack"] = reader.GetBoolean(17);
                _cache["HttpsOnlyMode"] = reader.GetBoolean(18);
                _cache["EnableExtensions"] = reader.GetBoolean(19);
                _cache["EnableDeveloperTools"] = reader.GetBoolean(20);
                _cache["DownloadPath"] = reader.GetString(21);
                _cache["AskWhereToSaveDownloads"] = reader.GetBoolean(22);
                _cache["ReducedMotion"] = reader.GetBoolean(23);
                _cache["GlobalMotionSpeed"] = reader.GetDouble(24);
                _cache["ShowTabAudioIndicator"] = reader.GetBoolean(25);
                _cache["ShowTabCloseButtonOnHover"] = reader.GetBoolean(26);
            }
        }
        finally
        {
            _dbLock.Release();
        }

        // Set default download path if empty
        if (string.IsNullOrEmpty((string)_cache.GetValueOrDefault("DownloadPath", "")))
        {
            _cache["DownloadPath"] = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + @"\Downloads";
        }
    }

    public T GetSetting<T>(string key, T defaultValue = default!)
    {
        if (_cache.TryGetValue(key, out var value) && value is T typed)
        {
            return typed;
        }
        return defaultValue;
    }

    public void SetSetting<T>(string key, T value)
    {
        var oldValue = _cache.GetValueOrDefault(key);
        if (EqualityComparer<T>.Default.Equals((T?)oldValue, value))
            return;

        _cache[key] = value!;
        OnPropertyChanged(key);
        SettingChanged?.Invoke(this, new SettingChangedEventArgs { Key = key, OldValue = oldValue, NewValue = value });
        _ = SaveSettingAsync(key, value);
    }

    private async Task SaveSettingAsync(string key, object value)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var columnName = GetColumnName(key);
            if (columnName == null) return;

            var cmd = connection.CreateCommand();
            cmd.CommandText = $"UPDATE Settings SET {columnName} = @value WHERE Id = 1";
            cmd.Parameters.AddWithValue("@value", value);
            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save setting {Key}", key);
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private string? GetColumnName(string key) => key switch
    {
        nameof(Theme) => "Theme",
        nameof(UseSystemTheme) => "UseSystemTheme",
        nameof(ForceDarkPages) => "ForceDarkPages",
        nameof(ToolbarLayout) => "ToolbarLayout",
        nameof(ShowFavoritesBar) => "ShowFavoritesBar",
        nameof(SidebarWidth) => "SidebarWidth",
        nameof(CompactTabs) => "CompactTabs",
        nameof(DefaultSearchEngine) => "DefaultSearchEngine",
        nameof(SearchSuggestionsEnabled) => "SearchSuggestionsEnabled",
        nameof(AutoSuspendTabs) => "AutoSuspendTabs",
        nameof(TabSuspendTimeoutMinutes) => "TabSuspendTimeoutMinutes",
        nameof(WarnBeforeClosingMultipleTabs) => "WarnBeforeClosingMultipleTabs",
        nameof(OpenLinksInBackground) => "OpenLinksInBackground",
        nameof(BlockTrackers) => "BlockTrackers",
        nameof(BlockAds) => "BlockAds",
        nameof(TrackerListUrl) => "TrackerListUrl",
        nameof(SendDoNotTrack) => "SendDoNotTrack",
        nameof(HttpsOnlyMode) => "HttpsOnlyMode",
        nameof(EnableExtensions) => "EnableExtensions",
        nameof(EnableDeveloperTools) => "EnableDeveloperTools",
        nameof(DownloadPath) => "DownloadPath",
        nameof(AskWhereToSaveDownloads) => "AskWhereToSaveDownloads",
        nameof(ReducedMotion) => "ReducedMotion",
        nameof(GlobalMotionSpeed) => "GlobalMotionSpeed",
        nameof(ShowTabAudioIndicator) => "ShowTabAudioIndicator",
        nameof(ShowTabCloseButtonOnHover) => "ShowTabCloseButtonOnHover",
        _ => null
    };

    // Properties for direct binding
    public AppTheme Theme
    {
        get => GetSetting(nameof(Theme), AppTheme.System);
        set => SetSetting(nameof(Theme), value);
    }

    public bool UseSystemTheme
    {
        get => GetSetting(nameof(UseSystemTheme), true);
        set => SetSetting(nameof(UseSystemTheme), value);
    }

    public bool ForceDarkPages
    {
        get => GetSetting(nameof(ForceDarkPages), false);
        set => SetSetting(nameof(ForceDarkPages), value);
    }

    public ToolbarLayout ToolbarLayout
    {
        get => GetSetting(nameof(ToolbarLayout), ToolbarLayout.Compact);
        set => SetSetting(nameof(ToolbarLayout), value);
    }

    public bool ShowFavoritesBar
    {
        get => GetSetting(nameof(ShowFavoritesBar), false);
        set => SetSetting(nameof(ShowFavoritesBar), value);
    }

    public double SidebarWidth
    {
        get => GetSetting(nameof(SidebarWidth), 280.0);
        set => SetSetting(nameof(SidebarWidth), value);
    }

    public bool CompactTabs
    {
        get => GetSetting(nameof(CompactTabs), true);
        set => SetSetting(nameof(CompactTabs), value);
    }

    public string DefaultSearchEngine
    {
        get => GetSetting(nameof(DefaultSearchEngine), "DuckDuckGo");
        set => SetSetting(nameof(DefaultSearchEngine), value);
    }

    public bool SearchSuggestionsEnabled
    {
        get => GetSetting(nameof(SearchSuggestionsEnabled), true);
        set => SetSetting(nameof(SearchSuggestionsEnabled), value);
    }

    public bool AutoSuspendTabs
    {
        get => GetSetting(nameof(AutoSuspendTabs), true);
        set => SetSetting(nameof(AutoSuspendTabs), value);
    }

    public int TabSuspendTimeoutMinutes
    {
        get => GetSetting(nameof(TabSuspendTimeoutMinutes), 15);
        set => SetSetting(nameof(TabSuspendTimeoutMinutes), value);
    }

    public bool WarnBeforeClosingMultipleTabs
    {
        get => GetSetting(nameof(WarnBeforeClosingMultipleTabs), true);
        set => SetSetting(nameof(WarnBeforeClosingMultipleTabs), value);
    }

    public bool OpenLinksInBackground
    {
        get => GetSetting(nameof(OpenLinksInBackground), false);
        set => SetSetting(nameof(OpenLinksInBackground), value);
    }

    public bool BlockTrackers
    {
        get => GetSetting(nameof(BlockTrackers), true);
        set => SetSetting(nameof(BlockTrackers), value);
    }

    public bool BlockAds
    {
        get => GetSetting(nameof(BlockAds), false);
        set => SetSetting(nameof(BlockAds), value);
    }

    public string TrackerListUrl
    {
        get => GetSetting(nameof(TrackerListUrl), "https://easylist.to/easylist/easylist.txt");
        set => SetSetting(nameof(TrackerListUrl), value);
    }

    public bool SendDoNotTrack
    {
        get => GetSetting(nameof(SendDoNotTrack), true);
        set => SetSetting(nameof(SendDoNotTrack), value);
    }

    public bool HttpsOnlyMode
    {
        get => GetSetting(nameof(HttpsOnlyMode), false);
        set => SetSetting(nameof(HttpsOnlyMode), value);
    }

    public bool EnableExtensions
    {
        get => GetSetting(nameof(EnableExtensions), false);
        set => SetSetting(nameof(EnableExtensions), value);
    }

    public bool EnableDeveloperTools
    {
        get => GetSetting(nameof(EnableDeveloperTools), true);
        set => SetSetting(nameof(EnableDeveloperTools), value);
    }

    public string DownloadPath
    {
        get => GetSetting(nameof(DownloadPath), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + @"\Downloads");
        set => SetSetting(nameof(DownloadPath), value);
    }

    public bool AskWhereToSaveDownloads
    {
        get => GetSetting(nameof(AskWhereToSaveDownloads), false);
        set => SetSetting(nameof(AskWhereToSaveDownloads), value);
    }

    public bool ReducedMotion
    {
        get => GetSetting(nameof(ReducedMotion), false);
        set => SetSetting(nameof(ReducedMotion), value);
    }

    public double GlobalMotionSpeed
    {
        get => GetSetting(nameof(GlobalMotionSpeed), 1.0);
        set => SetSetting(nameof(GlobalMotionSpeed), value);
    }

    public bool ShowTabAudioIndicator
    {
        get => GetSetting(nameof(ShowTabAudioIndicator), true);
        set => SetSetting(nameof(ShowTabAudioIndicator), value);
    }

    public bool ShowTabCloseButtonOnHover
    {
        get => GetSetting(nameof(ShowTabCloseButtonOnHover), true);
        set => SetSetting(nameof(ShowTabCloseButtonOnHover), value);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}