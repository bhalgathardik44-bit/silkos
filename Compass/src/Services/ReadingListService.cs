using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class ReadingListService : IReadingListService
{
    private readonly ILogger<ReadingListService> _logger;
    private readonly string _dbPath;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public ReadingListService(ILogger<ReadingListService> logger)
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
                CREATE TABLE IF NOT EXISTS ReadingList (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProfileId INTEGER NOT NULL,
                    Url TEXT NOT NULL,
                    Title TEXT NOT NULL,
                    Excerpt TEXT,
                    Author TEXT,
                    DateAdded TEXT NOT NULL,
                    DateRead TEXT,
                    IsRead INTEGER NOT NULL DEFAULT 0,
                    IsOffline INTEGER NOT NULL DEFAULT 0,
                    OfflinePath TEXT,
                    PreviewImage BLOB,
                    WordCount INTEGER NOT NULL DEFAULT 0,
                    EstimatedReadingTimeMinutes INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id)
                );
                
                CREATE INDEX IF NOT EXISTS IX_ReadingList_ProfileId_DateAdded ON ReadingList(ProfileId, DateAdded DESC);
                CREATE INDEX IF NOT EXISTS IX_ReadingList_IsRead ON ReadingList(IsRead);";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private long GetActiveProfileId() => 1; // TODO: Inject IProfileManager

    public async Task<IReadOnlyList<ReadingListItem>> GetReadingListAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM ReadingList WHERE ProfileId = @profileId ORDER BY DateAdded DESC";
            cmd.Parameters.AddWithValue("@profileId", profileId);

            var results = new List<ReadingListItem>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new ReadingListItem
                {
                    Id = reader.GetInt64(0),
                    ProfileId = reader.GetInt64(1),
                    Url = reader.GetString(2),
                    Title = reader.GetString(3),
                    Excerpt = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Author = reader.IsDBNull(5) ? null : reader.GetString(5),
                    DateAdded = DateTime.Parse(reader.GetString(6)),
                    DateRead = reader.IsDBNull(7) ? null : DateTime.Parse(reader.GetString(7)),
                    IsRead = reader.GetBoolean(8),
                    IsOffline = reader.GetBoolean(9),
                    OfflinePath = reader.IsDBNull(10) ? null : reader.GetString(10),
                    PreviewImage = reader.IsDBNull(11) ? null : (byte[])reader.GetValue(11),
                    WordCount = reader.GetInt64(12),
                    EstimatedReadingTimeMinutes = reader.GetInt32(13)
                });
            }
            return results;
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<ReadingListItem> AddToReadingListAsync(string url, string title, string? excerpt = null)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            
            // Check if already exists
            var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = "SELECT Id FROM ReadingList WHERE ProfileId = @profileId AND Url = @url";
            checkCmd.Parameters.AddWithValue("@profileId", profileId);
            checkCmd.Parameters.AddWithValue("@url", url);
            
            var existingId = await checkCmd.ExecuteScalarAsync();
            if (existingId != null)
            {
                // Update existing
                var updateCmd = connection.CreateCommand();
                updateCmd.CommandText = "UPDATE ReadingList SET Title = @title, Excerpt = @excerpt, DateAdded = @dateAdded WHERE Id = @id";
                updateCmd.Parameters.AddWithValue("@id", existingId);
                updateCmd.Parameters.AddWithValue("@title", title);
                updateCmd.Parameters.AddWithValue("@excerpt", excerpt ?? (object)DBNull.Value);
                updateCmd.Parameters.AddWithValue("@dateAdded", DateTime.UtcNow.ToString("O"));
                await updateCmd.ExecuteNonQueryAsync();
                
                return await GetReadingListItemAsync(Convert.ToInt64(existingId));
            }

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO ReadingList (ProfileId, Url, Title, Excerpt, DateAdded)
                VALUES (@profileId, @url, @title, @excerpt, @dateAdded);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@url", url);
            cmd.Parameters.AddWithValue("@title", title);
            cmd.Parameters.AddWithValue("@excerpt", excerpt ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@dateAdded", DateTime.UtcNow.ToString("O"));

            var result = await cmd.ExecuteScalarAsync();
            var id = Convert.ToInt64(result);
            
            return await GetReadingListItemAsync(id);
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task UpdateReadingListItemAsync(ReadingListItem item)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE ReadingList SET 
                    Title = @title, Excerpt = @excerpt, Author = @author,
                    DateRead = @dateRead, IsRead = @isRead, IsOffline = @isOffline,
                    OfflinePath = @offlinePath, PreviewImage = @previewImage,
                    WordCount = @wordCount, EstimatedReadingTimeMinutes = @readingTime
                WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", item.Id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@title", item.Title);
            cmd.Parameters.AddWithValue("@excerpt", item.Excerpt ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@author", item.Author ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@dateRead", item.DateRead?.ToString("O") ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@isRead", item.IsRead ? 1 : 0);
            cmd.Parameters.AddWithValue("@isOffline", item.IsOffline ? 1 : 0);
            cmd.Parameters.AddWithValue("@offlinePath", item.OfflinePath ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@previewImage", item.PreviewImage ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@wordCount", item.WordCount);
            cmd.Parameters.AddWithValue("@readingTime", item.EstimatedReadingTimeMinutes);

            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task DeleteReadingListItemAsync(long id)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM ReadingList WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task MarkAsReadAsync(long id, bool isRead)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE ReadingList SET IsRead = @isRead, DateRead = @dateRead WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@isRead", isRead ? 1 : 0);
            cmd.Parameters.AddWithValue("@dateRead", isRead ? DateTime.UtcNow.ToString("O") : (object)DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<ReadingListItem?> GetReadingListItemAsync(long id)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM ReadingList WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@profileId", profileId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new ReadingListItem
                {
                    Id = reader.GetInt64(0),
                    ProfileId = reader.GetInt64(1),
                    Url = reader.GetString(2),
                    Title = reader.GetString(3),
                    Excerpt = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Author = reader.IsDBNull(5) ? null : reader.GetString(5),
                    DateAdded = DateTime.Parse(reader.GetString(6)),
                    DateRead = reader.IsDBNull(7) ? null : DateTime.Parse(reader.GetString(7)),
                    IsRead = reader.GetBoolean(8),
                    IsOffline = reader.GetBoolean(9),
                    OfflinePath = reader.IsDBNull(10) ? null : reader.GetString(10),
                    PreviewImage = reader.IsDBNull(11) ? null : (byte[])reader.GetValue(11),
                    WordCount = reader.GetInt64(12),
                    EstimatedReadingTimeMinutes = reader.GetInt32(13)
                };
            }
            return null;
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task SaveOfflineCopyAsync(long id)
    {
        var item = await GetReadingListItemAsync(id);
        if (item == null) return;

        try
        {
            // In a real implementation, this would use WebView2 to save as MHTML/PDF
            // For now, just mark as offline
            item.IsOffline = true;
            item.OfflinePath = $"offline_{id}.mhtml";
            await UpdateReadingListItemAsync(item);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save offline copy for {Id}", id);
        }
    }
}