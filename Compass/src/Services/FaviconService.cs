using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;

namespace Compass.Services;

public sealed class FaviconService : IFaviconService
{
    private readonly ILogger<FaviconService> _logger;
    private readonly string _dbPath;
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _dbLock = new(1, 1);
    private readonly Dictionary<string, byte[]> _memoryCache = new();

    public FaviconService(ILogger<FaviconService> logger)
    {
        _logger = logger;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var compassDir = Path.Combine(appData, "Compass");
        Directory.CreateDirectory(compassDir);
        _dbPath = Path.Combine(compassDir, "compass.db");
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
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
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Url TEXT NOT NULL UNIQUE,
                    Domain TEXT NOT NULL,
                    Data BLOB NOT NULL,
                    Width INTEGER NOT NULL,
                    Height INTEGER NOT NULL,
                    FetchedAt TEXT NOT NULL,
                    ExpiresAt TEXT NOT NULL
                );
                
                CREATE INDEX IF NOT EXISTS IX_Favicons_Domain ON Favicons(Domain);
                CREATE INDEX IF NOT EXISTS IX_Favicons_ExpiresAt ON Favicons(ExpiresAt);";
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
            var domain = uri.Host;
            
            // Check memory cache first
            if (_memoryCache.TryGetValue(domain, out var cached))
            {
                return cached;
            }

            // Check database
            var data = await GetFaviconFromDatabaseAsync(domain);
            if (data != null)
            {
                _memoryCache[domain] = data;
                return data;
            }

            // Fetch from web
            data = await FetchFaviconAsync(domain);
            if (data != null)
            {
                await SaveFaviconAsync(url, domain, data);
                _memoryCache[domain] = data;
            }

            return data;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get favicon for {Url}", url);
            return null;
        }
    }

    public async Task<byte[]?> GetFaviconForDomainAsync(string domain)
    {
        // Check memory cache first
        if (_memoryCache.TryGetValue(domain, out var cached))
        {
            return cached;
        }

        // Check database
        var data = await GetFaviconFromDatabaseAsync(domain);
        if (data != null)
        {
            _memoryCache[domain] = data;
            return data;
        }

        // Fetch from web
        data = await FetchFaviconAsync(domain);
        if (data != null)
        {
            await SaveFaviconAsync($"https://{domain}/favicon.ico", domain, data);
            _memoryCache[domain] = data;
        }

        return data;
    }

    private async Task<byte[]?> GetFaviconFromDatabaseAsync(string domain)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Data, ExpiresAt FROM Favicons WHERE Domain = @domain ORDER BY FetchedAt DESC LIMIT 1";
            cmd.Parameters.AddWithValue("@domain", domain);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var expiresAt = DateTime.Parse(reader.GetString(1));
                if (expiresAt > DateTime.UtcNow)
                {
                    return (byte[])reader.GetValue(0);
                }
            }
            return null;
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task<byte[]?> FetchFaviconAsync(string domain)
    {
        // Try multiple favicon locations
        var urls = new[]
        {
            $"https://{domain}/favicon.ico",
            $"https://{domain}/favicon.png",
            $"https://www.google.com/s2/favicons?domain={domain}&sz=32",
            $"https://icons.duckduckgo.com/ip3/{domain}.ico"
        };

        foreach (var url in urls)
        {
            try
            {
                var data = await _httpClient.GetByteArrayAsync(url);
                if (data.Length > 0)
                {
                    return data;
                }
            }
            catch
            {
                // Try next URL
            }
        }

        return null;
    }

    private async Task SaveFaviconAsync(string url, string domain, byte[] data)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT OR REPLACE INTO Favicons (Url, Domain, Data, Width, Height, FetchedAt, ExpiresAt)
                VALUES (@url, @domain, @data, @width, @height, @fetchedAt, @expiresAt)";
            cmd.Parameters.AddWithValue("@url", url);
            cmd.Parameters.AddWithValue("@domain", domain);
            cmd.Parameters.AddWithValue("@data", data);
            cmd.Parameters.AddWithValue("@width", 32); // Would detect actual size
            cmd.Parameters.AddWithValue("@height", 32);
            cmd.Parameters.AddWithValue("@fetchedAt", DateTime.UtcNow.ToString("O"));
            cmd.Parameters.AddWithValue("@expiresAt", DateTime.UtcNow.AddDays(30).ToString("O"));

            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public void ClearCache()
    {
        _memoryCache.Clear();
    }
}