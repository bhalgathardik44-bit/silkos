using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class BookmarkService : IBookmarkService
{
    private readonly ILogger<BookmarkService> _logger;
    private readonly string _dbPath;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public BookmarkService(ILogger<BookmarkService> logger)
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
                CREATE TABLE IF NOT EXISTS BookmarkFolders (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ParentId INTEGER,
                    ProfileId INTEGER NOT NULL,
                    Title TEXT NOT NULL,
                    Index INTEGER NOT NULL DEFAULT 0,
                    DateAdded TEXT NOT NULL,
                    DateModified TEXT,
                    IsRoot INTEGER NOT NULL DEFAULT 0,
                    IsBookmarkBar INTEGER NOT NULL DEFAULT 0,
                    IsFavorites INTEGER NOT NULL DEFAULT 0,
                    IsUnfiled INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(ParentId) REFERENCES BookmarkFolders(Id),
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id)
                );
                
                CREATE TABLE IF NOT EXISTS Bookmarks (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FolderId INTEGER NOT NULL,
                    ProfileId INTEGER NOT NULL,
                    Title TEXT NOT NULL,
                    Url TEXT NOT NULL,
                    Index INTEGER NOT NULL DEFAULT 0,
                    DateAdded TEXT NOT NULL,
                    DateModified TEXT,
                    FaviconUrl TEXT,
                    FaviconData BLOB,
                    Description TEXT,
                    IsFavorite INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(FolderId) REFERENCES BookmarkFolders(Id),
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id)
                );
                
                CREATE INDEX IF NOT EXISTS IX_BookmarkFolders_ProfileId_ParentId ON BookmarkFolders(ProfileId, ParentId);
                CREATE INDEX IF NOT EXISTS IX_Bookmarks_FolderId ON Bookmarks(FolderId);
                
                -- Ensure root folders exist for each profile
                INSERT OR IGNORE INTO BookmarkFolders (Id, ProfileId, Title, Index, DateAdded, IsRoot) VALUES (1, 1, 'Root', 0, datetime('now'), 1);
                INSERT OR IGNORE INTO BookmarkFolders (Id, ProfileId, Title, Index, DateAdded, IsBookmarkBar) VALUES (2, 1, 'Bookmark Bar', 0, datetime('now'), 0);
                INSERT OR IGNORE INTO BookmarkFolders (Id, ProfileId, Title, Index, DateAdded, IsFavorites) VALUES (3, 1, 'Favorites', 0, datetime('now'), 0);
                INSERT OR IGNORE INTO BookmarkFolders (Id, ProfileId, Title, Index, DateAdded, IsUnfiled) VALUES (4, 1, 'Unfiled', 0, datetime('now'), 0);";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private long GetActiveProfileId() => 1; // TODO: Inject IProfileManager

    public async Task<IReadOnlyList<BookmarkFolder>> GetBookmarkTreeAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            
            // Get all folders
            var folderCmd = connection.CreateCommand();
            folderCmd.CommandText = "SELECT * FROM BookmarkFolders WHERE ProfileId = @profileId ORDER BY ParentId, Index";
            folderCmd.Parameters.AddWithValue("@profileId", profileId);
            
            var folders = new Dictionary<long, BookmarkFolder>();
            await using (var reader = await folderCmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var folder = new BookmarkFolder
                    {
                        Id = reader.GetInt64(0),
                        ParentId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
                        ProfileId = reader.GetInt64(2),
                        Title = reader.GetString(3),
                        Index = reader.GetInt32(4),
                        DateAdded = DateTime.Parse(reader.GetString(5)),
                        DateModified = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6)),
                        IsRoot = reader.GetBoolean(7),
                        IsBookmarkBar = reader.GetBoolean(8),
                        IsFavorites = reader.GetBoolean(9),
                        IsUnfiled = reader.GetBoolean(10)
                    };
                    folders[folder.Id] = folder;
                }
            }

            // Get all bookmarks
            var bookmarkCmd = connection.CreateCommand();
            bookmarkCmd.CommandText = "SELECT * FROM Bookmarks WHERE ProfileId = @profileId ORDER BY FolderId, Index";
            bookmarkCmd.Parameters.AddWithValue("@profileId", profileId);
            
            await using (var reader = await bookmarkCmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var bookmark = new Bookmark
                    {
                        Id = reader.GetInt64(0),
                        FolderId = reader.GetInt64(1),
                        ProfileId = reader.GetInt64(2),
                        Title = reader.GetString(3),
                        Url = reader.GetString(4),
                        Index = reader.GetInt32(5),
                        DateAdded = DateTime.Parse(reader.GetString(6)),
                        DateModified = reader.IsDBNull(7) ? null : DateTime.Parse(reader.GetString(7)),
                        FaviconUrl = reader.IsDBNull(8) ? null : reader.GetString(8),
                        FaviconData = reader.IsDBNull(9) ? null : (byte[])reader.GetValue(9),
                        Description = reader.IsDBNull(10) ? null : reader.GetString(10),
                        IsFavorite = reader.GetBoolean(11)
                    };

                    if (folders.TryGetValue(bookmark.FolderId, out var folder))
                    {
                        folder.Bookmarks.Add(bookmark);
                    }
                }
            }

            // Build tree
            var roots = folders.Values.Where(f => f.ParentId == null || f.IsRoot).OrderBy(f => f.Index).ToList();
            foreach (var folder in folders.Values.Where(f => f.ParentId.HasValue))
            {
                if (folders.TryGetValue(folder.ParentId.Value, out var parent))
                {
                    parent.Children.Add(folder);
                }
            }

            // Sort children by index
            foreach (var folder in folders.Values)
            {
                folder.Children = folder.Children.OrderBy(c => c.Index).ToList();
                folder.Bookmarks = folder.Bookmarks.OrderBy(b => b.Index).ToList();
            }

            return roots;
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<BookmarkFolder> GetFavoritesFolderAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM BookmarkFolders WHERE ProfileId = @profileId AND IsFavorites = 1";
            cmd.Parameters.AddWithValue("@profileId", profileId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new BookmarkFolder
                {
                    Id = reader.GetInt64(0),
                    ParentId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
                    ProfileId = reader.GetInt64(2),
                    Title = reader.GetString(3),
                    Index = reader.GetInt32(4),
                    DateAdded = DateTime.Parse(reader.GetString(5)),
                    DateModified = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6)),
                    IsRoot = reader.GetBoolean(7),
                    IsBookmarkBar = reader.GetBoolean(8),
                    IsFavorites = reader.GetBoolean(9),
                    IsUnfiled = reader.GetBoolean(10)
                };
            }
            throw new InvalidOperationException("Favorites folder not found");
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<BookmarkFolder> GetBookmarkBarFolderAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM BookmarkFolders WHERE ProfileId = @profileId AND IsBookmarkBar = 1";
            cmd.Parameters.AddWithValue("@profileId", profileId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new BookmarkFolder
                {
                    Id = reader.GetInt64(0),
                    ParentId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
                    ProfileId = reader.GetInt64(2),
                    Title = reader.GetString(3),
                    Index = reader.GetInt32(4),
                    DateAdded = DateTime.Parse(reader.GetString(5)),
                    DateModified = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6)),
                    IsRoot = reader.GetBoolean(7),
                    IsBookmarkBar = reader.GetBoolean(8),
                    IsFavorites = reader.GetBoolean(9),
                    IsUnfiled = reader.GetBoolean(10)
                };
            }
            throw new InvalidOperationException("Bookmark bar folder not found");
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<Bookmark> AddBookmarkAsync(Bookmark bookmark)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Bookmarks (FolderId, ProfileId, Title, Url, Index, DateAdded, FaviconUrl, FaviconData, Description, IsFavorite)
                VALUES (@folderId, @profileId, @title, @url, @index, @dateAdded, @faviconUrl, @faviconData, @description, @isFavorite);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@folderId", bookmark.FolderId);
            cmd.Parameters.AddWithValue("@profileId", bookmark.ProfileId);
            cmd.Parameters.AddWithValue("@title", bookmark.Title);
            cmd.Parameters.AddWithValue("@url", bookmark.Url);
            cmd.Parameters.AddWithValue("@index", bookmark.Index);
            cmd.Parameters.AddWithValue("@dateAdded", bookmark.DateAdded.ToString("O"));
            cmd.Parameters.AddWithValue("@faviconUrl", bookmark.FaviconUrl ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@faviconData", bookmark.FaviconData ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@description", bookmark.Description ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@isFavorite", bookmark.IsFavorite ? 1 : 0);

            var result = await cmd.ExecuteScalarAsync();
            bookmark.Id = Convert.ToInt64(result);
            return bookmark;
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<BookmarkFolder> AddFolderAsync(BookmarkFolder folder)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO BookmarkFolders (ParentId, ProfileId, Title, Index, DateAdded, DateModified)
                VALUES (@parentId, @profileId, @title, @index, @dateAdded, @dateModified);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@parentId", folder.ParentId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@profileId", folder.ProfileId);
            cmd.Parameters.AddWithValue("@title", folder.Title);
            cmd.Parameters.AddWithValue("@index", folder.Index);
            cmd.Parameters.AddWithValue("@dateAdded", folder.DateAdded.ToString("O"));
            cmd.Parameters.AddWithValue("@dateModified", folder.DateModified?.ToString("O") ?? (object)DBNull.Value);

            var result = await cmd.ExecuteScalarAsync();
            folder.Id = Convert.ToInt64(result);
            return folder;
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task UpdateBookmarkAsync(Bookmark bookmark)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE Bookmarks SET 
                    FolderId = @folderId, Title = @title, Url = @url, Index = @index,
                    DateModified = @dateModified, FaviconUrl = @faviconUrl, 
                    FaviconData = @faviconData, Description = @description, IsFavorite = @isFavorite
                WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", bookmark.Id);
            cmd.Parameters.AddWithValue("@folderId", bookmark.FolderId);
            cmd.Parameters.AddWithValue("@profileId", bookmark.ProfileId);
            cmd.Parameters.AddWithValue("@title", bookmark.Title);
            cmd.Parameters.AddWithValue("@url", bookmark.Url);
            cmd.Parameters.AddWithValue("@index", bookmark.Index);
            cmd.Parameters.AddWithValue("@dateModified", DateTime.UtcNow.ToString("O"));
            cmd.Parameters.AddWithValue("@faviconUrl", bookmark.FaviconUrl ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@faviconData", bookmark.FaviconData ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@description", bookmark.Description ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@isFavorite", bookmark.IsFavorite ? 1 : 0);

            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task UpdateFolderAsync(BookmarkFolder folder)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE BookmarkFolders SET 
                    ParentId = @parentId, Title = @title, Index = @index, DateModified = @dateModified
                WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", folder.Id);
            cmd.Parameters.AddWithValue("@parentId", folder.ParentId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@profileId", folder.ProfileId);
            cmd.Parameters.AddWithValue("@title", folder.Title);
            cmd.Parameters.AddWithValue("@index", folder.Index);
            cmd.Parameters.AddWithValue("@dateModified", DateTime.UtcNow.ToString("O"));

            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task DeleteBookmarkAsync(long id)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM Bookmarks WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task DeleteFolderAsync(long id)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            
            // Delete bookmarks in folder first
            cmd.CommandText = "DELETE FROM Bookmarks WHERE FolderId = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            await cmd.ExecuteNonQueryAsync();

            // Delete subfolders recursively (simplified - in production use CTE)
            cmd.CommandText = "DELETE FROM BookmarkFolders WHERE ParentId = @id AND ProfileId = @profileId";
            await cmd.ExecuteNonQueryAsync();

            // Delete folder itself
            cmd.CommandText = "DELETE FROM BookmarkFolders WHERE Id = @id AND ProfileId = @profileId";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task MoveBookmarkAsync(long bookmarkId, long targetFolderId, int index)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            
            // Shift existing bookmarks in target folder
            var shiftCmd = connection.CreateCommand();
            shiftCmd.CommandText = @"
                UPDATE Bookmarks SET Index = Index + 1 
                WHERE FolderId = @targetFolderId AND Index >= @index AND ProfileId = @profileId";
            shiftCmd.Parameters.AddWithValue("@targetFolderId", targetFolderId);
            shiftCmd.Parameters.AddWithValue("@index", index);
            shiftCmd.Parameters.AddWithValue("@profileId", profileId);
            await shiftCmd.ExecuteNonQueryAsync();

            // Move bookmark
            var moveCmd = connection.CreateCommand();
            moveCmd.CommandText = @"
                UPDATE Bookmarks SET FolderId = @targetFolderId, Index = @index, DateModified = @dateModified
                WHERE Id = @bookmarkId AND ProfileId = @profileId";
            moveCmd.Parameters.AddWithValue("@bookmarkId", bookmarkId);
            moveCmd.Parameters.AddWithValue("@targetFolderId", targetFolderId);
            moveCmd.Parameters.AddWithValue("@index", index);
            moveCmd.Parameters.AddWithValue("@dateModified", DateTime.UtcNow.ToString("O"));
            moveCmd.Parameters.AddWithValue("@profileId", profileId);
            await moveCmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task MoveFolderAsync(long folderId, long targetFolderId, int index)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            
            // Shift existing folders in target folder
            var shiftCmd = connection.CreateCommand();
            shiftCmd.CommandText = @"
                UPDATE BookmarkFolders SET Index = Index + 1 
                WHERE ParentId = @targetFolderId AND Index >= @index AND ProfileId = @profileId";
            shiftCmd.Parameters.AddWithValue("@targetFolderId", targetFolderId);
            shiftCmd.Parameters.AddWithValue("@index", index);
            shiftCmd.Parameters.AddWithValue("@profileId", profileId);
            await shiftCmd.ExecuteNonQueryAsync();

            // Move folder
            var moveCmd = connection.CreateCommand();
            moveCmd.CommandText = @"
                UPDATE BookmarkFolders SET ParentId = @targetFolderId, Index = @index, DateModified = @dateModified
                WHERE Id = @folderId AND ProfileId = @profileId";
            moveCmd.Parameters.AddWithValue("@folderId", folderId);
            moveCmd.Parameters.AddWithValue("@targetFolderId", targetFolderId);
            moveCmd.Parameters.AddWithValue("@index", index);
            moveCmd.Parameters.AddWithValue("@dateModified", DateTime.UtcNow.ToString("O"));
            moveCmd.Parameters.AddWithValue("@profileId", profileId);
            await moveCmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task ImportBookmarksAsync(string htmlPath)
    {
        // TODO: Implement HTML bookmark import (Netscape format)
        _logger.LogInformation("Importing bookmarks from {Path}", htmlPath);
        await Task.CompletedTask;
    }

    public async Task ExportBookmarksAsync(string htmlPath)
    {
        // TODO: Implement HTML bookmark export (Netscape format)
        _logger.LogInformation("Exporting bookmarks to {Path}", htmlPath);
        await Task.CompletedTask;
    }
}