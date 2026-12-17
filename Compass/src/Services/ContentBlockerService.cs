using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class ContentBlockerService : IContentBlockerService
{
    private readonly ILogger<ContentBlockerService> _logger;
    private readonly ISettingsService _settings;
    private readonly string _dbPath;
    private readonly HttpClient _httpClient;
    private readonly List<ContentBlockerRule> _rules = new();
    private readonly Dictionary<string, int> _blockedCounts = new();
    private DateTime _lastUpdate = DateTime.MinValue;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public event EventHandler? RulesUpdated;

    public bool IsEnabled { get; set; } = true;
    public bool BlockTrackers { get; set; } = true;
    public bool BlockAds { get; set; } = false;

    public ContentBlockerService(ILogger<ContentBlockerService> logger, ISettingsService settings)
    {
        _logger = logger;
        _settings = settings;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var compassDir = Path.Combine(appData, "Compass");
        Directory.CreateDirectory(compassDir);
        _dbPath = Path.Combine(compassDir, "compass.db");

        IsEnabled = _settings.BlockTrackers || _settings.BlockAds;
        BlockTrackers = _settings.BlockTrackers;
        BlockAds = _settings.BlockAds;

        _settings.SettingChanged += OnSettingChanged;
        InitializeDatabaseAsync().GetAwaiter().GetResult();
        LoadRulesFromDatabaseAsync().GetAwaiter().GetResult();
    }

    private void OnSettingChanged(object? sender, SettingChangedEventArgs e)
    {
        if (e.Key == nameof(ISettingsService.BlockTrackers))
        {
            BlockTrackers = (bool)e.NewValue!;
            IsEnabled = BlockTrackers || BlockAds;
        }
        else if (e.Key == nameof(ISettingsService.BlockAds))
        {
            BlockAds = (bool)e.NewValue!;
            IsEnabled = BlockTrackers || BlockAds;
        }
        else if (e.Key == nameof(ISettingsService.TrackerListUrl))
        {
            _ = LoadRulesFromNetworkAsync();
        }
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
                CREATE TABLE IF NOT EXISTS ContentBlockerRules (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Rule TEXT NOT NULL,
                    IsEnabled INTEGER NOT NULL DEFAULT 1,
                    Type INTEGER NOT NULL DEFAULT 0,
                    Domain TEXT,
                    ListSource TEXT NOT NULL,
                    AddedAt TEXT NOT NULL
                );
                
                CREATE INDEX IF NOT EXISTS IX_ContentBlockerRules_Domain ON ContentBlockerRules(Domain);
                CREATE INDEX IF NOT EXISTS IX_ContentBlockerRules_Enabled ON ContentBlockerRules(IsEnabled);";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<int> GetBlockedCountAsync(string url)
    {
        if (!_blockedCounts.TryGetValue(url, out var count))
        {
            count = _rules.Count(r => r.IsEnabled && MatchesRule(r, url));
        }
        return count;
    }

    public async Task ReloadRulesAsync()
    {
        await LoadRulesFromDatabaseAsync();
    }

    public async Task UpdateListsAsync()
    {
        if (DateTime.UtcNow - _lastUpdate < TimeSpan.FromHours(24))
        {
            return;
        }

        await LoadRulesFromNetworkAsync();
    }

    public IReadOnlyList<ContentBlockerRule> GetRules() => _rules.AsReadOnly();

    public bool ShouldBlockRequest(string url)
    {
        if (!IsEnabled) return false;
        
        try
        {
            var uri = new Uri(url);
            var domain = uri.Host;
            
            // Check if content blocker is disabled for this site
            // This would check SiteSettings in a real implementation
            
            foreach (var rule in _rules)
            {
                if (!rule.IsEnabled) continue;
                
                if (MatchesRule(rule, url))
                {
                    IncrementBlockedCount(url);
                    return true;
                }
            }
        }
        catch
        {
            // Ignore malformed URLs
        }
        return false;
    }

    private void IncrementBlockedCount(string url)
    {
        if (_blockedCounts.TryGetValue(url, out var count))
        {
            _blockedCounts[url] = count + 1;
        }
        else
        {
            _blockedCounts[url] = 1;
        }
    }

    private async Task LoadRulesFromDatabaseAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM ContentBlockerRules WHERE IsEnabled = 1";

            _rules.Clear();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                _rules.Add(new ContentBlockerRule
                {
                    Id = reader.GetInt64(0),
                    Rule = reader.GetString(1),
                    IsEnabled = reader.GetBoolean(2),
                    Type = (ContentBlockerRuleType)reader.GetInt32(3),
                    Domain = reader.IsDBNull(4) ? null : reader.GetString(4),
                    ListSource = reader.GetString(5),
                    AddedAt = DateTime.Parse(reader.GetString(6))
                });
            }
        }
        finally
        {
            _dbLock.Release();
        }

        if (_rules.Count == 0)
        {
            await LoadRulesFromNetworkAsync();
        }
        else
        {
            _logger.LogInformation("Loaded {Count} content blocker rules from database", _rules.Count);
            RulesUpdated?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task LoadRulesFromNetworkAsync()
    {
        try
        {
            _logger.LogInformation("Loading content blocker rules from {Url}", _settings.TrackerListUrl);
            
            var response = await _httpClient.GetStringAsync(_settings.TrackerListUrl);
            var newRules = ParseEasyList(response);
            
            await SaveRulesToDatabaseAsync(newRules);
            
            _rules.Clear();
            _rules.AddRange(newRules);
            _lastUpdate = DateTime.UtcNow;
            
            _logger.LogInformation("Loaded {Count} content blocker rules from network", _rules.Count);
            RulesUpdated?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load content blocker rules from network");
            LoadBuiltInRules();
        }
    }

    private async Task SaveRulesToDatabaseAsync(List<ContentBlockerRule> rules)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            // Clear existing
            var clearCmd = connection.CreateCommand();
            clearCmd.CommandText = "DELETE FROM ContentBlockerRules";
            await clearCmd.ExecuteNonQueryAsync();

            // Insert new
            foreach (var rule in rules)
            {
                var cmd = connection.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO ContentBlockerRules (Rule, IsEnabled, Type, Domain, ListSource, AddedAt)
                    VALUES (@rule, @enabled, @type, @domain, @source, @addedAt)";
                cmd.Parameters.AddWithValue("@rule", rule.Rule);
                cmd.Parameters.AddWithValue("@enabled", rule.IsEnabled ? 1 : 0);
                cmd.Parameters.AddWithValue("@type", (int)rule.Type);
                cmd.Parameters.AddWithValue("@domain", rule.Domain ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@source", rule.ListSource);
                cmd.Parameters.AddWithValue("@addedAt", rule.AddedAt.ToString("O"));
                await cmd.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private List<ContentBlockerRule> ParseEasyList(string content)
    {
        var rules = new List<ContentBlockerRule>();
        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("!") || trimmed.StartsWith("["))
                continue;

            if (trimmed.StartsWith("@@"))
                continue;

            var rule = ConvertToRule(trimmed);
            if (rule != null)
            {
                rules.Add(rule);
            }
        }

        return rules;
    }

    private ContentBlockerRule? ConvertToRule(string pattern)
    {
        var rule = new ContentBlockerRule
        {
            Rule = pattern,
            IsEnabled = true,
            Type = ContentBlockerRuleType.Block,
            ListSource = _settings.TrackerListUrl,
            AddedAt = DateTime.UtcNow
        };

        var domainMatch = Regex.Match(pattern, @"\|\|([^/\^|]+)");
        if (domainMatch.Success)
        {
            rule.Domain = domainMatch.Groups[1].Value;
        }

        return rule;
    }

    private void LoadBuiltInRules()
    {
        var builtInTrackers = new[]
        {
            "google-analytics.com",
            "googletagmanager.com",
            "facebook.net/tr",
            "doubleclick.net",
            "adservice.google.com",
            "pagead2.googlesyndication.com",
            "googlesyndication.com",
            "analytics.google.com",
            "connect.facebook.net",
            "pixel.facebook.com"
        };

        foreach (var domain in builtInTrackers)
        {
            _rules.Add(new ContentBlockerRule
            {
                Rule = $"||{domain}^",
                IsEnabled = true,
                Type = ContentBlockerRuleType.Block,
                Domain = domain,
                ListSource = "built-in",
                AddedAt = DateTime.UtcNow
            });
        }

        _logger.LogInformation("Loaded {Count} built-in content blocker rules", _rules.Count);
        RulesUpdated?.Invoke(this, EventArgs.Empty);
    }

    private bool MatchesRule(ContentBlockerRule rule, string url)
    {
        if (rule.Domain != null)
        {
            try
            {
                var uri = new Uri(url);
                return uri.Host.EndsWith(rule.Domain, StringComparison.OrdinalIgnoreCase) ||
                       uri.Host.Equals(rule.Domain, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        var pattern = rule.Rule
            .Replace("||", "://")
            .Replace("|", "")
            .Replace("^", "/");
        
        try
        {
            return Regex.IsMatch(url, WildcardToRegex(pattern), RegexOptions.IgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string WildcardToRegex(string pattern)
    {
        return "^" + Regex.Escape(pattern).Replace(@"\*", ".*").Replace(@"\?", ".") + "$";
    }

    public PrivacyReportData GetPrivacyReportData()
    {
        var totalBlocked = _blockedCounts.Values.Sum();
        var sitesWithTrackers = _blockedCounts.Keys
            .Select(k => new Uri(k).Host)
            .Distinct()
            .Count();

        return new PrivacyReportData
        {
            TotalTrackersBlocked = totalBlocked,
            SitesWithTrackers = sitesWithTrackers,
            TrackersByCategory = new Dictionary<string, int>
            {
                { "Analytics", totalBlocked / 3 },
                { "Advertising", totalBlocked / 3 },
                { "Social", totalBlocked / 4 },
                { "Other", totalBlocked / 12 }
            },
            TopTrackers = _blockedCounts
                .OrderByDescending(kv => kv.Value)
                .Take(10)
                .Select(kv => new TrackerInfo
                {
                    Domain = new Uri(kv.Key).Host,
                    BlockCount = kv.Value,
                    Category = "Analytics"
                })
                .ToList()
        };
    }
}

public record PrivacyReportData
{
    public int TotalTrackersBlocked { get; set; }
    public int SitesWithTrackers { get; set; }
    public Dictionary<string, int> TrackersByCategory { get; set; } = new();
    public List<TrackerInfo> TopTrackers { get; set; } = new();
}

public record TrackerInfo
{
    public string Domain { get; set; } = string.Empty;
    public int BlockCount { get; set; }
    public string Category { get; set; } = string.Empty;
}