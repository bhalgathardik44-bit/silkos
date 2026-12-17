using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class ContentBlockerService : IContentBlockerService
{
    private readonly ILogger<ContentBlockerService> _logger;
    private readonly ISettingsService _settings;
    private readonly HttpClient _httpClient;
    private readonly List<ContentBlockerRule> _rules = new();
    private readonly Dictionary<string, int> _blockedCounts = new();
    private DateTime _lastUpdate = DateTime.MinValue;

    public event EventHandler? RulesUpdated;

    public bool IsEnabled { get; set; } = true;
    public bool BlockTrackers { get; set; } = true;
    public bool BlockAds { get; set; } = false;

    public ContentBlockerService(ILogger<ContentBlockerService> logger, ISettingsService settings)
    {
        _logger = logger;
        _settings = settings;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        
        IsEnabled = _settings.BlockTrackers || _settings.BlockAds;
        BlockTrackers = _settings.BlockTrackers;
        BlockAds = _settings.BlockAds;

        _settings.SettingChanged += OnSettingChanged;
        LoadRulesAsync().GetAwaiter().GetResult();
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
            _ = LoadRulesAsync();
        }
    }

    public async Task<int> GetBlockedCountAsync(string url)
    {
        if (!_blockedCounts.TryGetValue(url, out var count))
        {
            // Count rules that would match this URL
            count = _rules.Count(r => r.IsEnabled && MatchesRule(r, url));
        }
        return count;
    }

    public async Task ReloadRulesAsync()
    {
        await LoadRulesAsync();
    }

    public async Task UpdateListsAsync()
    {
        if (DateTime.UtcNow - _lastUpdate < TimeSpan.FromHours(24))
        {
            return; // Don't update more than once per day
        }

        await LoadRulesAsync();
    }

    public IReadOnlyList<ContentBlockerRule> GetRules() => _rules.AsReadOnly();

    private async Task LoadRulesAsync()
    {
        try
        {
            _logger.LogInformation("Loading content blocker rules from {Url}", _settings.TrackerListUrl);
            
            var response = await _httpClient.GetStringAsync(_settings.TrackerListUrl);
            var newRules = ParseEasyList(response);
            
            _rules.Clear();
            _rules.AddRange(newRules);
            _lastUpdate = DateTime.UtcNow;
            
            _logger.LogInformation("Loaded {Count} content blocker rules", _rules.Count);
            RulesUpdated?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load content blocker rules");
            // Load built-in fallback rules
            LoadBuiltInRules();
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

            // Skip exception rules (@@)
            if (trimmed.StartsWith("@@"))
                continue;

            // Parse basic domain/URL patterns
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
        // Simplified conversion from EasyList format to internal rule format
        // Real implementation would use a proper adblock parser
        
        var rule = new ContentBlockerRule
        {
            Rule = pattern,
            IsEnabled = true,
            Type = ContentBlockerRuleType.Block,
            ListSource = _settings.TrackerListUrl,
            AddedAt = DateTime.UtcNow
        };

        // Extract domain if present
        var domainMatch = Regex.Match(pattern, @"\|\|([^/\^|]+)");
        if (domainMatch.Success)
        {
            rule.Domain = domainMatch.Groups[1].Value;
        }

        return rule;
    }

    private void LoadBuiltInRules()
    {
        // Minimal built-in tracker domains
        var builtInTrackers = new[]
        {
            "google-analytics.com",
            "googletagmanager.com",
            "facebook.net/tr",
            "doubleclick.net",
            "adservice.google.com",
            "pagead2.googlesyndication.com"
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

        // Simple pattern matching for full rules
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

    public void IncrementBlockedCount(string url)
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
}