using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class SettingsService : ISettingsService
{
    private readonly ILogger<SettingsService> _logger;
    private readonly string _dbPath;
    private readonly Dictionary<string, object> _settings = new();
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public event EventHandler<SettingChangedEventArgs>? SettingChanged;

    // Appearance
    public AppTheme Theme { get => GetSetting(nameof(Theme), AppTheme.System); set => SetSetting(nameof(Theme), value); }
    public bool UseSystemTheme { get => GetSetting(nameof(UseSystemTheme), true); set => SetSetting(nameof(UseSystemTheme), value); }
    public bool ForceDarkPages { get => GetSetting(nameof(ForceDarkPages), false); set => SetSetting(nameof(ForceDarkPages), value); }
    public ToolbarLayout ToolbarLayout { get => GetSetting(nameof(ToolbarLayout), ToolbarLayout.Unified); set => SetSetting(nameof(ToolbarLayout), value); }
    public bool ShowFavoritesBar { get => GetSetting(nameof(ShowFavoritesBar), false); set => SetSetting(nameof(ShowFavoritesBar), value); }
    public double SidebarWidth { get => GetSetting(nameof(SidebarWidth), 280.0); set => SetSetting(nameof(SidebarWidth), value); }
    public bool CompactTabs { get => GetSetting(nameof(CompactTabs), false); set => SetSetting(nameof(CompactTabs), value); }

    // Behavior
    public string DefaultSearchEngine { get => GetSetting(nameof(DefaultSearchEngine), "DuckDuckGo"); set => SetSetting(nameof(DefaultSearchEngine), value); }
    public bool SearchSuggestionsEnabled { get => GetSetting(nameof(SearchSuggestionsEnabled), true); set => SetSetting(nameof(SearchSuggestionsEnabled), value); }
    public bool AutoSuspendTabs { get => GetSetting(nameof(AutoSuspendTabs), true); set => SetSetting(nameof(AutoSuspendTabs), value); }
    public int TabSuspendTimeoutMinutes { get => GetSetting(nameof(TabSuspendTimeoutMinutes), 15); set => SetSetting(nameof(TabSuspendTimeoutMinutes), value); }
    public bool WarnBeforeClosingMultipleTabs { get => GetSetting(nameof(WarnBeforeClosingMultipleTabs), true); set => SetSetting(nameof(WarnBeforeClosingMultipleTabs), value); }
    public bool OpenLinksInBackground { get => GetSetting(nameof(OpenLinksInBackground), false); set => SetSetting(nameof(OpenLinksInBackground), value); }

    // Privacy
    public bool BlockTrackers { get => GetSetting(nameof(BlockTrackers), true); set => SetSetting(nameof(BlockTrackers), value); }
    public bool BlockAds { get => GetSetting(nameof(BlockAds), false); set => SetSetting(nameof(BlockAds), value); }
    public string TrackerListUrl { get => GetSetting(nameof(TrackerListUrl), "https://easylist.to/easylist/easylist.txt"); set => SetSetting(nameof(TrackerListUrl), value); }
    public bool SendDoNotTrack { get => GetSetting(nameof(SendDoNotTrack), true); set => SetSetting(nameof(SendDoNotTrack), value); }
    public bool HttpsOnlyMode { get => GetSetting(nameof(HttpsOnlyMode), true); set => SetSetting(nameof(HttpsOnlyMode), value); }

    // Advanced
    public bool EnableExtensions { get => GetSetting(nameof(EnableExtensions), false); set => SetSetting(nameof(EnableExtensions), value); }
    public bool EnableDeveloperTools { get => GetSetting(nameof(EnableDeveloperTools), true); set => SetSetting(nameof(EnableDeveloperTools), value); }
    public string DownloadPath { get => GetSetting(nameof(DownloadPath), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)); set => SetSetting(nameof(DownloadPath), value); }
    public bool AskWhereToSaveDownloads { get => GetSetting(nameof(AskWhereToSaveDownloads), false); set => SetSetting(nameof(AskWhereToSaveDownloads), value); }

    // Motion
    public bool ReducedMotion { get => GetSetting(nameof(ReducedMotion), false); set => SetSetting(nameof(ReducedMotion), value); }
    public double GlobalMotionSpeed { get => GetSetting(nameof(GlobalMotionSpeed), 1.0); set => SetSetting(nameof(GlobalMotionSpeed), value); }
    public bool ShowTabAudioIndicator { get => GetSetting(nameof(ShowTabAudioIndicator), true); set => SetSetting(nameof(ShowTabAudioIndicator), value); }
    public bool ShowTabCloseButtonOnHover { get => GetSetting(nameof(ShowTabCloseButtonOnHover), true); set => SetSetting(nameof(ShowTabCloseButtonOnHover), value); }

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
                    Key TEXT PRIMARY KEY,
                    Value TEXT NOT NULL,
                    Type TEXT NOT NULL
                );";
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
            cmd.CommandText = "SELECT Key, Value, Type FROM Settings";

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var key = reader.GetString(0);
                var value = reader.GetString(1);
                var type = reader.GetString(2);

                _settings[key] = ParseValue(value, type);
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private object ParseValue(string value, string type)
    {
        return type switch
        {
            "bool" => bool.Parse(value),
            "int" => int.Parse(value),
            "double" => double.Parse(value),
            "string" => value,
            "enum" => value, // Will be parsed by the property getter
            _ => value
        };
    }

    private string GetTypeName<T>()
    {
        var type = typeof(T);
        if (type == typeof(bool)) return "bool";
        if (type == typeof(int)) return "int";
        if (type == typeof(double)) return "double";
        if (type == typeof(string)) return "string";
        if (type.IsEnum) return "enum";
        return "string";
    }

    private string SerializeValue(object value)
    {
        return value switch
        {
            bool b => b.ToString().ToLowerInvariant(),
            int i => i.ToString(),
            double d => d.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
            Enum e => e.ToString(),
            _ => value?.ToString() ?? string.Empty
        };
    }

    public T GetSetting<T>(string key, T defaultValue = default!)
    {
        if (_settings.TryGetValue(key, out var value))
        {
            if (value is T typed)
                return typed;
            
            // Handle enum conversion
            if (typeof(T).IsEnum && value is string str)
            {
                if (Enum.TryParse(typeof(T), str, out var enumValue))
                    return (T)enumValue;
            }
        }
        return defaultValue!;
    }

    public void SetSetting<T>(string key, T value)
    {
        var oldValue = _settings.TryGetValue(key, out var existing) ? existing : default(T);
        
        if (EqualityComparer<T>.Default.Equals((T?)oldValue, value))
            return;

        _settings[key] = value!;
        
        SaveSettingAsync(key, value!).GetAwaiter().GetResult();
        
        SettingChanged?.Invoke(this, new SettingChangedEventArgs 
        { 
            Key = key, 
            OldValue = oldValue, 
            NewValue = value 
        });
    }

    private async Task SaveSettingAsync(string key, object value)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT OR REPLACE INTO Settings (Key, Value, Type)
                VALUES (@key, @value, @type)";
            cmd.Parameters.AddWithValue("@key", key);
            cmd.Parameters.AddWithValue("@value", SerializeValue(value));
            cmd.Parameters.AddWithValue("@type", GetTypeName(value.GetType()));
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public void ResetToDefaults()
    {
        var defaults = new Dictionary<string, object>
        {
            [nameof(Theme)] = AppTheme.System,
            [nameof(UseSystemTheme)] = true,
            [nameof(ForceDarkPages)] = false,
            [nameof(ToolbarLayout)] = ToolbarLayout.Unified,
            [nameof(ShowFavoritesBar)] = false,
            [nameof(SidebarWidth)] = 280.0,
            [nameof(CompactTabs)] = false,
            [nameof(DefaultSearchEngine)] = "DuckDuckGo",
            [nameof(SearchSuggestionsEnabled)] = true,
            [nameof(AutoSuspendTabs)] = true,
            [nameof(TabSuspendTimeoutMinutes)] = 15,
            [nameof(WarnBeforeClosingMultipleTabs)] = true,
            [nameof(OpenLinksInBackground)] = false,
            [nameof(BlockTrackers)] = true,
            [nameof(BlockAds)] = false,
            [nameof(TrackerListUrl)] = "https://easylist.to/easylist/easylist.txt",
            [nameof(SendDoNotTrack)] = true,
            [nameof(HttpsOnlyMode)] = true,
            [nameof(EnableExtensions)] = false,
            [nameof(EnableDeveloperTools)] = true,
            [nameof(DownloadPath)] = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            [nameof(AskWhereToSaveDownloads)] = false,
            [nameof(ReducedMotion)] = false,
            [nameof(GlobalMotionSpeed)] = 1.0,
            [nameof(ShowTabAudioIndicator)] = true,
            [nameof(ShowTabCloseButtonOnHover)] = true
        };

        foreach (var (key, value) in defaults)
        {
            _settings[key] = value;
            SaveSettingAsync(key, value).GetAwaiter().GetResult();
        }

        SettingChanged?.Invoke(this, new SettingChangedEventArgs 
        { 
            Key = "*", 
            OldValue = null, 
            NewValue = null 
        });
    }
}