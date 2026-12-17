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
                    ProfileId INTEGER NOT NULL,
                    ParentId INTEGER,
                    Name TEXT NOT NULL,
                    OrderIndex INTEGER NOT NULL DEFAULT 0,
                    IsSpecial INTEGER NOT NULL DEFAULT 0,
                    SpecialType TEXT,
                    CreatedAt TEXT NOT NULL,
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id),
                    FOREIGN KEY(ParentId) REFERENCES BookmarkFolders(Id)
                );

                CREATE TABLE IF NOT EXISTS Bookmarks (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProfileId INTEGER NOT NULL,
                    FolderId INTEGER NOT NULL,
                    Url TEXT NOT NULL,
                    Title TEXT NOT NULL,
                    FaviconUrl TEXT,
                    OrderIndex INTEGER NOT NULL DEFAULT 0,
                    DateAdded TEXT NOT NULL,
                    IsFavorite INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id),
                    FOREIGN KEY(FolderId) REFERENCES BookmarkFolders(Id)
                );

                CREATE INDEX IF NOT EXISTS IX_BookmarkFolders_ProfileId_ParentId ON BookmarkFolders(ProfileId, ParentId);
                CREATE INDEX IF NOT EXISTS IX_Bookmarks_FolderId ON Bookmarks(FolderId);";
            await cmd.ExecuteNonQueryAsync();

            // Create default folders if not exist
            await CreateDefaultFoldersAsync(connection);
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task CreateDefaultFoldersAsync(SqliteConnection connection)
    {
        var profileId = 1L; // TODO: Get from profile manager

        var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = "SELECT COUNT(*) FROM BookmarkFolders WHERE ProfileId = @profileId";
        checkCmd.Parameters.AddWithValue("@profileId", profileId);
        var count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());

        if (count == 0)
        {
            // Create Bookmarks Bar folder
            var barCmd = connection.CreateCommand();
            barCmd.CommandText = @"
                INSERT INTO BookmarkFolders (ProfileId, ParentId, Name, OrderIndex, IsSpecial, SpecialType, CreatedAt)
                VALUES (@profileId, NULL, 'Bookmarks Bar', 0, 1, 'BookmarksBar', @createdAt);
                SELECT last_insert_rowid();";
            barCmd.Parameters.AddWithValue("@profileId", profileId);
            barCmd.Parameters.AddWithValue("@createdAt", DateTime.UtcNow.ToString("O"));
            var barId = Convert.ToInt64(await barCmd.ExecuteScalarAsync());

            // Create Other Bookmarks folder
            var otherCmd = connection.CreateCommand();
            otherCmd.CommandText = @"
                INSERT INTO BookmarkFolders (ProfileId, ParentId, Name, OrderIndex, IsSpecial, SpecialType, CreatedAt)
                VALUES (@profileId, NULL, 'Other Bookmarks', 1, 1, 'OtherBookmarks', @createdAt);
                SELECT last_insert_rowid();";
            otherCmd.Parameters.AddWithValue("@profileId", profileId);
            otherCmd.Parameters.AddWithValue("@createdAt", DateTime.UtcNow.ToString("O"));
            await otherCmd.ExecuteScalarAsync();

            // Create Mobile Bookmarks folder
            var mobileCmd = connection.CreateCommand();
            mobileCmd.CommandText = @"
                INSERT INTO BookmarkFolders (ProfileId, ParentId, Name, OrderIndex, IsSpecial, SpecialType, CreatedAt)
                VALUES (@profileId, NULL, 'Mobile Bookmarks', 2, 1, 'MobileBookmarks', @createdAt);";
            mobileCmd.Parameters.AddWithValue("@profileId", profileId);
            mobileCmd.Parameters.AddWithValue("@createdAt", DateTime.UtcNow.ToString("O"));
            await mobileCmd.ExecuteNonQueryAsync();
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
            folderCmd.CommandText = "SELECT * FROM BookmarkFolders WHERE ProfileId = @profileId ORDER BY OrderIndex";
            folderCmd.Parameters.AddWithValue("@profileId", profileId);

            var folders = new Dictionary<long, BookmarkFolder>();
            await using var folderReader = await folderCmd.ExecuteReaderAsync();
            while (await folderReader.ReadAsync())
            {
                var folder = new BookmarkFolder
                {
                    Id = folderReader.GetInt64(0),
                    ProfileId = folderReader.GetInt64(1),
                    ParentId = folderReader.IsDBNull(2) ? null : folderReader.GetInt64(2),
                    Name = folderReader.GetString(3),
                    Order = folderReader.GetInt32(4),
                    IsSpecial = folderReader.GetBoolean(5),
                    SpecialType = folderReader.IsDBNull(6) ? null : folderReader.GetString(6),
                    CreatedAt = DateTime.Parse(folderReader.GetString(7))
                };
                folders[folder.Id] = folder;
            }

            // Get all bookmarks
            var bookmarkCmd = connection.CreateCommand();
            bookmarkCmd.CommandText = "SELECT * FROM Bookmarks WHERE ProfileId = @profileId ORDER BY OrderIndex";
            bookmarkCmd.Parameters.AddWithValue("@profileId", profileId);

            await using var bookmarkReader = await bookmarkCmd.ExecuteReaderAsync();
            while (await bookmarkReader.ReadAsync())
            {
                var bookmark = new Bookmark
                {
                    Id = bookmarkReader.GetInt64(0),
                    ProfileId = bookmarkReader.GetInt64(1),
                    FolderId = bookmarkReader.GetInt64(2),
                    Url = bookmarkReader.GetString(3),
                    Title = bookmarkReader.GetString(4),
                    FaviconUrl = bookmarkReader.IsDBNull(5) ? null : bookmarkReader.GetString(5),
                    Order = bookmarkReader.GetInt32(6),
                    DateAdded = DateTime.Parse(bookmarkReader.GetString(7)),
                    IsFavorite = bookmarkReader.GetBoolean(8)
                };

                if (folders.TryGetValue(bookmark.FolderId, out var folder))
                {
                    folder.Bookmarks.Add(bookmark);
                }
            }

            // Build tree
            var roots = folders.Values.Where(f => f.ParentId == null).OrderBy(f => f.Order).ToList();
            foreach (var folder in folders.Values)
            {
                if (folder.ParentId.HasValue && folders.TryGetValue(folder.ParentId.Value, out var parent))
                {
                    parent.Children.Add(folder);
                }
            }

            // Sort children
            foreach (var folder in folders.Values)
            {
                folder.Children.Sort((a, b) => a.Order.CompareTo(b.Order));
                folder.Bookmarks.Sort((a, b) => a.Order.CompareTo(b.Order));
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
        var tree = await GetBookmarkTreeAsync();
        return tree.FirstOrDefault(f => f.SpecialType == "BookmarksBar") 
            ?? tree.FirstOrDefault() 
            ?? new BookmarkFolder { Name = "Favorites" };
    }

    public async Task<BookmarkFolder> GetBookmarkBarFolderAsync()
    {
        return await GetFavoritesFolderAsync();
    }

    public async Task<Bookmark> AddBookmarkAsync(Bookmark bookmark)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Bookmarks (ProfileId, FolderId, Url, Title, FaviconUrl, OrderIndex, DateAdded, IsFavorite)
                VALUES (@profileId, @folderId, @url, @title, @faviconUrl, @order, @dateAdded, @isFavorite);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@folderId", bookmark.FolderId);
            cmd.Parameters.AddWithValue("@url", bookmark.Url);
            cmd.Parameters.AddWithValue("@title", bookmark.Title);
            cmd.Parameters.AddWithValue("@faviconUrl", bookmark.FaviconUrl ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@order", bookmark.Order);
            cmd.Parameters.AddWithValue("@dateAdded", bookmark.DateAdded.ToString("O"));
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

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO BookmarkFolders (ProfileId, ParentId, Name, OrderIndex, IsSpecial, SpecialType, CreatedAt)
                VALUES (@profileId, @parentId, @name, @order, @isSpecial, @specialType, @createdAt);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@parentId", folder.ParentId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@name", folder.Name);
            cmd.Parameters.AddWithValue("@order", folder.Order);
            cmd.Parameters.AddWithValue("@isSpecial", folder.IsSpecial ? 1 : 0);
            cmd.Parameters.AddWithValue("@specialType", folder.SpecialType ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@createdAt", folder.CreatedAt.ToString("O"));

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

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE Bookmarks SET 
                    FolderId = @folderId, Url = @url, Title = @title, 
                    FaviconUrl = @faviconUrl, OrderIndex = @order, IsFavorite = @isFavorite
                WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", bookmark.Id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@folderId", bookmark.FolderId);
            cmd.Parameters.AddWithValue("@url", bookmark.Url);
            cmd.Parameters.AddWithValue("@title", bookmark.Title);
            cmd.Parameters.AddWithValue("@faviconUrl", bookmark.FaviconUrl ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@order", bookmark.Order);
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

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE BookmarkFolders SET 
                    ParentId = @parentId, Name = @name, OrderIndex = @order
                WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", folder.Id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@parentId", folder.ParentId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@name", folder.Name);
            cmd.Parameters.AddWithValue("@order", folder.Order);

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
            
            // Delete bookmarks in folder first
            var bookmarkCmd = connection.CreateCommand();
            bookmarkCmd.CommandText = "DELETE FROM Bookmarks WHERE FolderId = @id AND ProfileId = @profileId";
            bookmarkCmd.Parameters.AddWithValue("@id", id);
            bookmarkCmd.Parameters.AddWithValue("@profileId", profileId);
            await bookmarkCmd.ExecuteNonQueryAsync();

            // Delete child folders recursively
            await DeleteChildFoldersAsync(connection, id, profileId);

            // Delete folder
            var folderCmd = connection.CreateCommand();
            folderCmd.CommandText = "DELETE FROM BookmarkFolders WHERE Id = @id AND ProfileId = @profileId";
            folderCmd.Parameters.AddWithValue("@id", id);
            folderCmd.Parameters.AddWithValue("@profileId", profileId);
            await folderCmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task DeleteChildFoldersAsync(SqliteConnection connection, long parentId, long profileId)
    {
        var childCmd = connection.CreateCommand();
        childCmd.CommandText = "SELECT Id FROM BookmarkFolders WHERE ParentId = @parentId AND ProfileId = @profileId";
        childCmd.Parameters.AddWithValue("@parentId", parentId);
        childCmd.Parameters.AddWithValue("@profileId", profileId);

        var childIds = new List<long>();
        await using var reader = await childCmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            childIds.Add(reader.GetInt64(0));
        }

        foreach (var childId in childIds)
        {
            await DeleteChildFoldersAsync(connection, childId, profileId);
            
            var deleteBookmarksCmd = connection.CreateCommand();
            deleteBookmarksCmd.CommandText = "DELETE FROM Bookmarks WHERE FolderId = @id AND ProfileId = @profileId";
            deleteBookmarksCmd.Parameters.AddWithValue("@id", childId);
            deleteBookmarksCmd.Parameters.AddWithValue("@profileId", profileId);
            await deleteBookmarksCmd.ExecuteNonQueryAsync();

            var deleteFolderCmd = connection.CreateCommand();
            deleteFolderCmd.CommandText = "DELETE FROM BookmarkFolders WHERE Id = @id AND ProfileId = @profileId";
            deleteFolderCmd.Parameters.AddWithValue("@id", childId);
            deleteFolderCmd.Parameters.AddWithValue("@profileId", profileId);
            await deleteFolderCmd.ExecuteNonQueryAsync();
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
            var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Bookmarks SET FolderId = @folderId, OrderIndex = @order WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", bookmarkId);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@folderId", targetFolderId);
            cmd.Parameters.AddWithValue("@order", index);
            await cmd.ExecuteNonQueryAsync();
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
            var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE BookmarkFolders SET ParentId = @parentId, OrderIndex = @order WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", folderId);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            cmd.Parameters.AddWithValue("@parentId", targetFolderId);
            cmd.Parameters.AddWithValue("@order", index);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task ImportBookmarksAsync(string htmlPath)
    {
        // Parse Netscape bookmark HTML format
        _logger.LogInformation("Importing bookmarks from {Path}", htmlPath);
    }

    public async Task ExportBookmarksAsync(string htmlPath)
    {
        // Export as Netscape bookmark HTML format
        _logger.LogInformation("Exporting bookmarks to {Path}", htmlPath);
    }
}