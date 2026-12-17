using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class ProfileManager : IProfileManager
{
    private readonly ILogger<ProfileManager> _logger;
    private readonly string _dbPath;
    private readonly ObservableCollection<Profile> _profiles = new();
    private readonly SemaphoreSlim _dbLock = new(1, 1);
    private Profile? _activeProfile;

    public event EventHandler<ProfileChangedEventArgs>? ActiveProfileChanged;

    public IReadOnlyList<Profile> Profiles => _profiles;
    public Profile? ActiveProfile => _activeProfile;

    public ProfileManager(ILogger<ProfileManager> logger)
    {
        _logger = logger;
        
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var compassDir = Path.Combine(appData, "Compass");
        Directory.CreateDirectory(compassDir);
        _dbPath = Path.Combine(compassDir, "compass.db");

        InitializeDatabaseAsync().GetAwaiter().GetResult();
        LoadProfilesAsync().GetAwaiter().GetResult();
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
                CREATE TABLE IF NOT EXISTS Profiles (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    AvatarPath TEXT,
                    IsDefault INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    LastUsedAt TEXT NOT NULL
                );";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task LoadProfilesAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM Profiles ORDER BY IsDefault DESC, LastUsedAt DESC";

            _profiles.Clear();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var profile = new Profile
                {
                    Id = reader.GetInt64(0),
                    Name = reader.GetString(1),
                    AvatarPath = reader.IsDBNull(2) ? null : reader.GetString(2),
                    IsDefault = reader.GetBoolean(3),
                    CreatedAt = DateTime.Parse(reader.GetString(4)),
                    LastUsedAt = DateTime.Parse(reader.GetString(5))
                };
                _profiles.Add(profile);

                if (profile.IsDefault || _activeProfile == null)
                {
                    _activeProfile = profile;
                }
            }

            // Create default profile if none exists
            if (_profiles.Count == 0)
            {
                var defaultProfile = CreateProfile("Default");
                _activeProfile = defaultProfile;
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public Profile CreateProfile(string name, string? avatarPath = null)
    {
        var profile = new Profile
        {
            Name = name,
            AvatarPath = avatarPath,
            IsDefault = _profiles.Count == 0,
            CreatedAt = DateTime.UtcNow,
            LastUsedAt = DateTime.UtcNow
        };

        SaveProfileAsync(profile).GetAwaiter().GetResult();
        _profiles.Add(profile);
        
        if (profile.IsDefault)
        {
            SwitchProfile(profile);
        }

        return profile;
    }

    public void DeleteProfile(Profile profile)
    {
        if (!_profiles.Contains(profile)) return;
        if (_profiles.Count == 1) return; // Can't delete last profile

        var wasActive = _activeProfile == profile;
        _profiles.Remove(profile);
        DeleteProfileAsync(profile).GetAwaiter().GetResult();

        if (wasActive)
        {
            SwitchProfile(_profiles.First());
        }
    }

    public void SwitchProfile(Profile profile)
    {
        if (!_profiles.Contains(profile)) return;
        if (_activeProfile == profile) return;

        var oldProfile = _activeProfile;
        _activeProfile = profile;
        profile.LastUsedAt = DateTime.UtcNow;
        UpdateLastUsedAsync(profile).GetAwaiter().GetResult();

        ActiveProfileChanged?.Invoke(this, new ProfileChangedEventArgs { OldProfile = oldProfile, NewProfile = profile });
    }

    public Profile? GetProfileById(string id)
    {
        if (long.TryParse(id, out var profileId))
        {
            return _profiles.FirstOrDefault(p => p.Id == profileId);
        }
        return null;
    }

    public Profile? GetDefaultProfile()
    {
        return _profiles.FirstOrDefault(p => p.IsDefault) ?? _profiles.FirstOrDefault();
    }

    private async Task SaveProfileAsync(Profile profile)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Profiles (Name, AvatarPath, IsDefault, CreatedAt, LastUsedAt)
                VALUES (@name, @avatarPath, @isDefault, @createdAt, @lastUsedAt);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@name", profile.Name);
            cmd.Parameters.AddWithValue("@avatarPath", profile.AvatarPath ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@isDefault", profile.IsDefault ? 1 : 0);
            cmd.Parameters.AddWithValue("@createdAt", profile.CreatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("@lastUsedAt", profile.LastUsedAt.ToString("O"));

            var result = await cmd.ExecuteScalarAsync();
            profile.Id = Convert.ToInt64(result);
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task UpdateLastUsedAsync(Profile profile)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Profiles SET LastUsedAt = @lastUsedAt WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", profile.Id);
            cmd.Parameters.AddWithValue("@lastUsedAt", profile.LastUsedAt.ToString("O"));
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task DeleteProfileAsync(Profile profile)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM Profiles WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", profile.Id);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }
}