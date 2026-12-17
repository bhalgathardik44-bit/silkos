using Microsoft.Extensions.Logging;
using Microsoft.Data.Sqlite;
using System.Net.Http;
using System.Text.Json;

namespace Compass.Services;

public sealed class FaviconService : IFaviconService
{
    private readonly ILogger<FaviconService> _logger;
    private readonly string _dbPath;
    private readonly HttpClient _httpClient;
    private readonly Dictionary<string, byte[]> _memoryCache = new();
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public FaviconService(ILogger<FaviconService> logger)
    {
        _logger = logger;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var compassDir = Path.Combine(appData, "Compass");
        Directory.CreateDirectory(compassDir);
        _dbPath = Path.Combine(compassDir, "compass.db");

        InitializeDatabaseAsync().GetAwaiter().GetResult();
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
                CREATE TABLE IF NOT EXISTS Favicons (
                    Domain TEXT PRIMARY KEY,
                    Data BLOB NOT NULL,
                    UpdatedAt TEXT NOT NULL,
                    Size INTEGER NOT NULL
                );";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<byte[]?> GetFaviconAsync(string url)
    {
        try
        {
            var uri = new Uri(url);
            return await GetFaviconForDomainAsync(uri.Host);
        }
        catch
        {
            return null;
        }
    }

    public async Task<byte[]?> GetFaviconForDomainAsync(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain)) return null;

        domain = domain.ToLowerInvariant();

        // Check memory cache
        if (_memoryCache.TryGetValue(domain, out var cached))
        {
            return cached;
        }

        // Check database
        var data = await GetFromDatabaseAsync(domain);
        if (data != null)
        {
            _memoryCache[domain] = data;
            return data;
        }

        // Fetch from Google favicon service
        data = await FetchFromGoogleAsync(domain);
        if (data != null)
        {
            await SaveToDatabaseAsync(domain, data);
            _memoryCache[domain] = data;
            return data;
        }

        // Try direct fetch from /favicon.ico
        data = await FetchDirectAsync(domain);
        if (data != null)
        {
            await SaveToDatabaseAsync(domain, data);
            _memoryCache[domain] = data;
            return data;
        }

        return null;
    }

    private async Task<byte[]?> GetFromDatabaseAsync(string domain)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Data FROM Favicons WHERE Domain = @domain AND UpdatedAt > @cutoff";
            cmd.Parameters.AddWithValue("@domain", domain);
            cmd.Parameters.AddWithValue("@cutoff", DateTime.UtcNow.AddDays(-30).ToString("O"));

            var result = await cmd.ExecuteScalarAsync();
            return result as byte[];
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task SaveToDatabaseAsync(string domain, byte[] data)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT OR REPLACE INTO Favicons (Domain, Data, UpdatedAt, Size)
                VALUES (@domain, @data, @updatedAt, @size)";
            cmd.Parameters.AddWithValue("@domain", domain);
            cmd.Parameters.AddWithValue("@data", data);
            cmd.Parameters.AddWithValue("@updatedAt", DateTime.UtcNow.ToString("O"));
            cmd.Parameters.AddWithValue("@size", data.Length);

            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task<byte[]?> FetchFromGoogleAsync(string domain)
    {
        try
        {
            var url = $"https://www.google.com/s2/favicons?domain={domain}&sz=64";
            var response = await _httpClient.GetAsync(url);
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadAsByteArrayAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to fetch favicon from Google for {Domain}", domain);
        }
        return null;
    }

    private async Task<byte[]?> FetchDirectAsync(string domain)
    {
        try
        {
            var urls = new[]
            {
                $"https://{domain}/favicon.ico",
                $"https://{domain}/favicon.png",
                $"http://{domain}/favicon.ico"
            };

            foreach (var url in urls)
            {
                try
                {
                    var response = await _httpClient.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        var data = await response.Content.ReadAsByteArrayAsync();
                        if (data.Length > 0 && data.Length < 100_000) // Sanity check
                        {
                            return data;
                        }
                    }
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to fetch favicon directly for {Domain}", domain);
        }
        return null;
    }

    public void ClearCache()
    {
        _memoryCache.Clear();
    }
}