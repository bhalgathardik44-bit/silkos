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
                    TypedCount INTEGER,
                    FaviconUrl TEXT,
                    FaviconData BLOB,
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id)
                );
                
                CREATE INDEX IF NOT EXISTS IX_History_ProfileId_VisitTime ON History(ProfileId, VisitTime DESC);
                CREATE INDEX IF NOT EXISTS IX_History_Url ON History(Url);
                
                CREATE VIRTUAL TABLE IF NOT EXISTS History_FTS USING fts5(
                    Url, Title, ProfileId UNINDEXED, content=History, content_rowid=Id
                );
                
                CREATE TRIGGER IF NOT EXISTS History_ai AFTER INSERT ON History BEGIN
                    INSERT INTO History_FTS(rowid, Url, Title, ProfileId) VALUES (new.Id, new.Url, new.Title, new.ProfileId);
                END;
                
                CREATE TRIGGER IF NOT EXISTS History_ad AFTER DELETE ON History BEGIN
                    INSERT INTO History_FTS(History_FTS, rowid, Url, Title, ProfileId) VALUES ('delete', old.Id, old.Url, old.Title, old.ProfileId);
                END;";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<IReadOnlyList<HistoryEntry>> GetHistoryAsync(DateTime? from = null, DateTime? to = null, int limit = 1000)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var sql = "SELECT * FROM History WHERE ProfileId = @profileId";
            var parameters = new List<SqliteParameter> { new("@profileId", profileId) };

            if (from.HasValue)
            {
                sql += " AND VisitTime >= @from";
                parameters.Add(new("@from", from.Value.ToString("O")));
            }
            if (to.HasValue)
            {
                sql += " AND VisitTime <= @to";
                parameters.Add(new("@to", to.Value.ToString("O")));
            }

            sql += " ORDER BY VisitTime DESC LIMIT @limit";
            parameters.Add(new("@limit", limit));

            var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddRange(parameters.ToArray());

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
                    TypedCount = reader.IsDBNull(6) ? null : reader.GetInt64(6),
                    FaviconUrl = reader.IsDBNull(7) ? null : reader.GetString(7),
                    FaviconData = reader.IsDBNull(8) ? null : (byte[])reader.GetValue(8)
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
                SELECT h.* FROM History h
                JOIN History_FTS fts ON h.Id = fts.rowid
                WHERE h.ProfileId = @profileId AND History_FTS MATCH @query
                ORDER BY h.VisitTime DESC
                LIMIT @limit";
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@query", query);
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
                    TypedCount = reader.IsDBNull(6) ? null : reader.GetInt64(6),
                    FaviconUrl = reader.IsDBNull(7) ? null : reader.GetString(7),
                    FaviconData = reader.IsDBNull(8) ? null : (byte[])reader.GetValue(8)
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
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            // Check if URL already exists for this profile
            var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = "SELECT Id, VisitCount FROM History WHERE ProfileId = @profileId AND Url = @url";
            checkCmd.Parameters.AddWithValue("@profileId", profileId);
            checkCmd.Parameters.AddWithValue("@url", url);

            long? existingId = null;
            int visitCount = 1;
            await using (var reader = await checkCmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    existingId = reader.GetInt64(0);
                    visitCount = reader.GetInt32(1) + 1;
                }
            }

            if (existingId.HasValue)
            {
                // Update existing entry
                var updateCmd = connection.CreateCommand();
                updateCmd.CommandText = "UPDATE History SET VisitTime = @visitTime, VisitCount = @visitCount, Title = @title WHERE Id = @id";
                updateCmd.Parameters.AddWithValue("@visitTime", visitTime.ToString("O"));
                updateCmd.Parameters.AddWithValue("@visitCount", visitCount);
                updateCmd.Parameters.AddWithValue("@title", title);
                updateCmd.Parameters.AddWithValue("@id", existingId.Value);
                await updateCmd.ExecuteNonQueryAsync();
            }
            else
            {
                // Insert new entry
                var insertCmd = connection.CreateCommand();
                insertCmd.CommandText = @"
                    INSERT INTO History (ProfileId, Url, Title, VisitTime, VisitCount)
                    VALUES (@profileId, @url, @title, @visitTime, 1)";
                insertCmd.Parameters.AddWithValue("@profileId", profileId);
                insertCmd.Parameters.AddWithValue("@url", url);
                insertCmd.Parameters.AddWithValue("@title", title);
                insertCmd.Parameters.AddWithValue("@visitTime", visitTime.ToString("O"));
                await insertCmd.ExecuteNonQueryAsync();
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
            var sql = "DELETE FROM History WHERE ProfileId = @profileId";
            var parameters = new List<SqliteParameter> { new("@profileId", profileId) };

            if (from.HasValue)
            {
                sql += " AND VisitTime >= @from";
                parameters.Add(new("@from", from.Value.ToString("O")));
            }
            if (to.HasValue)
            {
                sql += " AND VisitTime <= @to";
                parameters.Add(new("@to", to.Value.ToString("O")));
            }

            var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddRange(parameters.ToArray());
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

    private long GetActiveProfileId()
    {
        // This would come from ProfileManager - for now return 1 as default
        // In real implementation, inject IProfileManager
        return 1;
    }
}