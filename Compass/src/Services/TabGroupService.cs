using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class TabGroupService : ITabGroupService
{
    private readonly ILogger<TabGroupService> _logger;
    private readonly string _dbPath;
    private readonly IProfileManager _profileManager;
    private readonly SemaphoreSlim _dbLock = new(1, 1);
    private readonly ObservableCollection<TabGroup> _groups = new();

    public event EventHandler<TabGroupEventArgs>? GroupAdded;
    public event EventHandler<TabGroupEventArgs>? GroupRemoved;
    public event EventHandler<TabGroupEventArgs>? GroupUpdated;

    public IReadOnlyList<TabGroup> Groups => _groups;

    private static readonly string[] GroupColors = new[]
    {
        "#007AFF", // Blue
        "#AF52DE", // Purple
        "#FF2D55", // Pink
        "#FF3B30", // Red
        "#FF9500", // Orange
        "#FFCC00", // Yellow
        "#34C759", // Green
        "#8E8E93"  // Gray
    };

    public TabGroupService(
        ILogger<TabGroupService> logger,
        IProfileManager profileManager)
    {
        _logger = logger;
        _profileManager = profileManager;
        
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var compassDir = Path.Combine(appData, "Compass");
        Directory.CreateDirectory(compassDir);
        _dbPath = Path.Combine(compassDir, "compass.db");

        InitializeDatabaseAsync().GetAwaiter().GetResult();
        _profileManager.ActiveProfileChanged += OnActiveProfileChanged;
        LoadGroupsAsync().GetAwaiter().GetResult();
    }

    private void OnActiveProfileChanged(object? sender, ProfileChangedEventArgs e)
    {
        LoadGroupsAsync().GetAwaiter().GetResult();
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
                CREATE TABLE IF NOT EXISTS TabGroups (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProfileId INTEGER NOT NULL,
                    Name TEXT NOT NULL,
                    Color TEXT NOT NULL DEFAULT '#007AFF',
                    OrderIndex INTEGER NOT NULL DEFAULT 0,
                    IsCollapsed INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL,
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
                );
                
                CREATE INDEX IF NOT EXISTS IX_TabGroups_ProfileId_Order ON TabGroups(ProfileId, OrderIndex);";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task LoadGroupsAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = _profileManager.ActiveProfile?.Id ?? 1;
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM TabGroups WHERE ProfileId = @profileId ORDER BY OrderIndex";
            cmd.Parameters.AddWithValue("@profileId", profileId);

            _groups.Clear();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                _groups.Add(new TabGroup
                {
                    Id = reader.GetInt64(0),
                    ProfileId = reader.GetInt64(1),
                    Name = reader.GetString(2),
                    Color = reader.GetString(3),
                    Order = reader.GetInt32(4),
                    IsCollapsed = reader.GetBoolean(5),
                    CreatedAt = DateTime.Parse(reader.GetString(6)),
                    UpdatedAt = DateTime.Parse(reader.GetString(7))
                });
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public TabGroup CreateGroup(string name, string? color = null)
    {
        var profile = _profileManager.ActiveProfile ?? throw new InvalidOperationException("No active profile");
        
        var group = new TabGroup
        {
            ProfileId = profile.Id,
            Name = name,
            Color = color ?? GetNextAvailableColor(),
            Order = _groups.Count,
            IsCollapsed = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        SaveGroupAsync(group).GetAwaiter().GetResult();
        _groups.Add(group);
        GroupAdded?.Invoke(this, new TabGroupEventArgs { Group = group });
        
        return group;
    }

    public void DeleteGroup(TabGroup group)
    {
        if (!_groups.Contains(group)) return;
        
        _groups.Remove(group);
        DeleteGroupAsync(group).GetAwaiter().GetResult();
        GroupRemoved?.Invoke(this, new TabGroupEventArgs { Group = group });
    }

    public void UpdateGroup(TabGroup group)
    {
        if (!_groups.Contains(group)) return;
        
        group.UpdatedAt = DateTime.UtcNow;
        UpdateGroupAsync(group).GetAwaiter().GetResult();
        GroupUpdated?.Invoke(this, new TabGroupEventArgs { Group = group });
    }

    public void ReorderGroups(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= _groups.Count || newIndex < 0 || newIndex >= _groups.Count)
            return;

        var group = _groups[oldIndex];
        _groups.RemoveAt(oldIndex);
        _groups.Insert(newIndex, group);

        for (int i = 0; i < _groups.Count; i++)
        {
            _groups[i].Order = i;
            UpdateGroupAsync(_groups[i]).GetAwaiter().GetResult();
        }
    }

    public string GetNextAvailableColor()
    {
        var usedColors = _groups.Select(g => g.Color).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return GroupColors.FirstOrDefault(c => !usedColors.Contains(c)) ?? GroupColors[0];
    }

    public TabGroup? GetGroupById(long id)
    {
        return _groups.FirstOrDefault(g => g.Id == id);
    }

    private async Task SaveGroupAsync(TabGroup group)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO TabGroups (ProfileId, Name, Color, OrderIndex, IsCollapsed, CreatedAt, UpdatedAt)
                VALUES (@profileId, @name, @color, @order, @collapsed, @createdAt, @updatedAt);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@profileId", group.ProfileId);
            cmd.Parameters.AddWithValue("@name", group.Name);
            cmd.Parameters.AddWithValue("@color", group.Color);
            cmd.Parameters.AddWithValue("@order", group.Order);
            cmd.Parameters.AddWithValue("@collapsed", group.IsCollapsed ? 1 : 0);
            cmd.Parameters.AddWithValue("@createdAt", group.CreatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("@updatedAt", group.UpdatedAt.ToString("O"));

            var result = await cmd.ExecuteScalarAsync();
            group.Id = Convert.ToInt64(result);
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task UpdateGroupAsync(TabGroup group)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                UPDATE TabGroups SET 
                    Name = @name, Color = @color, OrderIndex = @order, 
                    IsCollapsed = @collapsed, UpdatedAt = @updatedAt
                WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", group.Id);
            cmd.Parameters.AddWithValue("@profileId", group.ProfileId);
            cmd.Parameters.AddWithValue("@name", group.Name);
            cmd.Parameters.AddWithValue("@color", group.Color);
            cmd.Parameters.AddWithValue("@order", group.Order);
            cmd.Parameters.AddWithValue("@collapsed", group.IsCollapsed ? 1 : 0);
            cmd.Parameters.AddWithValue("@updatedAt", group.UpdatedAt.ToString("O"));

            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task DeleteGroupAsync(TabGroup group)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM TabGroups WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", group.Id);
            cmd.Parameters.AddWithValue("@profileId", group.ProfileId);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }
}

public interface ITabGroupService
{
    IReadOnlyList<TabGroup> Groups { get; }
    event EventHandler<TabGroupEventArgs>? GroupAdded;
    event EventHandler<TabGroupEventArgs>? GroupRemoved;
    event EventHandler<TabGroupEventArgs>? GroupUpdated;

    TabGroup CreateGroup(string name, string? color = null);
    void DeleteGroup(TabGroup group);
    void UpdateGroup(TabGroup group);
    void ReorderGroups(int oldIndex, int newIndex);
    TabGroup? GetGroupById(long id);
}

public class TabGroupEventArgs : EventArgs
{
    public TabGroup Group { get; set; } = null!;
}