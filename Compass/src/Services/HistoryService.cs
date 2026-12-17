using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class HistoryService : IHistoryService
{
    private readonly ILogger<HistoryService> _logger;
    private readonly string _dbPath;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public HistoryService(ILogger<HistoryService> logger)
    {
        _logger = logger;
        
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
                CREATE TABLE IF NOT EXISTS History (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProfileId INTEGER NOT NULL,
                    Url TEXT NOT NULL,
                    Title TEXT NOT NULL,
                    VisitTime TEXT NOT NULL,
                    VisitCount INTEGER NOT NULL DEFAULT 1,
                    TypedCount INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id)
                );
                
                CREATE INDEX IF NOT EXISTS IX_History_ProfileId_VisitTime ON History(ProfileId, VisitTime DESC);
                CREATE INDEX IF NOT EXISTS IX_History_Url ON History(Url);";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private long GetActiveProfileId() => 1; // TODO: Inject IProfileManager

    public async Task<IReadOnlyList<HistoryEntry>> GetHistoryAsync(DateTime? from = null, DateTime? to = null, int limit = 1000)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            
            var sql = "SELECT * FROM History WHERE ProfileId = @profileId";
            var parameters = new List<(string, object)> { ("@profileId", profileId) };

            if (from.HasValue)
            {
                sql += " AND VisitTime >= @from";
                parameters.Add(("@from", from.Value.ToString("O")));
            }
            if (to.HasValue)
            {
                sql += " AND VisitTime <= @to";
                parameters.Add(("@to", to.Value.ToString("O")));
            }

            sql += " ORDER BY VisitTime DESC LIMIT @limit";
            parameters.Add(("@limit", limit));

            cmd.CommandText = sql;
            foreach (var (name, value) in parameters)
            {
                cmd.Parameters.AddWithValue(name, value);
            }

            var results = new List<HistoryEntry>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new HistoryEntry
                {
                    Id = reader.GetInt64(0),
                    ProfileId = reader.GetInt64(1),
                    Url = reader.GetString(2),
                    Title = reader.GetString(3),
                    VisitTime = DateTime.Parse(reader.GetString(4)),
                    VisitCount = reader.GetInt32(5),
                    TypedCount = reader.GetInt32(6)
                });
            }
            return results;
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<IReadOnlyList<HistoryEntry>> SearchHistoryAsync(string query, int limit = 100)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT * FROM History 
                WHERE ProfileId = @profileId 
                AND (Title LIKE @query OR Url LIKE @query)
                ORDER BY VisitTime DESC 
                LIMIT @limit";
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@query", $"%{query}%");
            cmd.Parameters.AddWithValue("@limit", limit);

            var results = new List<HistoryEntry>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new HistoryEntry
                {
                    Id = reader.GetInt64(0),
                    ProfileId = reader.GetInt64(1),
                    Url = reader.GetString(2),
                    Title = reader.GetString(3),
                    VisitTime = DateTime.Parse(reader.GetString(4)),
                    VisitCount = reader.GetInt32(5),
                    TypedCount = reader.GetInt32(6)
                });
            }
            return results;
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task AddVisitAsync(string url, string title, DateTime visitTime, long profileId)
    {
        if (url.StartsWith("compass:") || url.StartsWith("chrome:") || url.StartsWith("edge:") || url.StartsWith("about:"))
            return;

        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            // Check if URL already exists for today
            var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = "SELECT Id, VisitCount FROM History WHERE ProfileId = @profileId AND Url = @url AND date(VisitTime) = date(@visitTime)";
            checkCmd.Parameters.AddWithValue("@profileId", profileId);
            checkCmd.Parameters.AddWithValue("@url", url);
            checkCmd.Parameters.AddWithValue("@visitTime", visitTime.ToString("O"));

            await using var reader = await checkCmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var id = reader.GetInt64(0);
                var count = reader.GetInt32(1);
                await reader.CloseAsync();

                var updateCmd = connection.CreateCommand();
                updateCmd.CommandText = "UPDATE History SET VisitCount = @count, VisitTime = @visitTime WHERE Id = @id";
                updateCmd.Parameters.AddWithValue("@id", id);
                updateCmd.Parameters.AddWithValue("@count", count + 1);
                updateCmd.Parameters.AddWithValue("@visitTime", visitTime.ToString("O"));
                await updateCmd.ExecuteNonQueryAsync();
            }
            else
            {
                await reader.CloseAsync();

                var cmd = connection.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO History (ProfileId, Url, Title, VisitTime, VisitCount, TypedCount)
                    VALUES (@profileId, @url, @title, @visitTime, 1, 0)";
                cmd.Parameters.AddWithValue("@profileId", profileId);
                cmd.Parameters.AddWithValue("@url", url);
                cmd.Parameters.AddWithValue("@title", string.IsNullOrWhiteSpace(title) ? url : title);
                cmd.Parameters.AddWithValue("@visitTime", visitTime.ToString("O"));
                await cmd.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task DeleteHistoryAsync(DateTime? from = null, DateTime? to = null)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            
            var sql = "DELETE FROM History WHERE ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@profileId", profileId);

            if (from.HasValue)
            {
                sql += " AND VisitTime >= @from";
                cmd.Parameters.AddWithValue("@from", from.Value.ToString("O"));
            }
            if (to.HasValue)
            {
                sql += " AND VisitTime <= @to";
                cmd.Parameters.AddWithValue("@to", to.Value.ToString("O"));
            }

            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task DeleteHistoryEntryAsync(long id)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM History WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task ClearAllHistoryAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM History WHERE ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@profileId", profileId);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<int> GetHistoryCountAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM History WHERE ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@profileId", profileId);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }
        finally
        {
            _dbLock.Release();
        }
    }
}