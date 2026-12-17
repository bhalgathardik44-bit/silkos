using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class ProfileManager : IProfileManager, INotifyPropertyChanged
{
    private readonly ILogger<ProfileManager> _logger;
    private readonly string _dbPath;
    private readonly ObservableCollection<Profile> _profiles = new();
    private readonly SemaphoreSlim _dbLock = new(1, 1);
    private Profile? _activeProfile;

    public event EventHandler<ProfileChangedEventArgs>? ActiveProfileChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<Profile> Profiles => _profiles;
    public Profile? ActiveProfile
    {
        get => _activeProfile;
        private set
        {
            if (_activeProfile == value) return;
            var old = _activeProfile;
            _activeProfile = value;
            OnPropertyChanged();
            ActiveProfileChanged?.Invoke(this, new ProfileChangedEventArgs { OldProfile = old, NewProfile = value });
        }
    }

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
                    IconPath TEXT,
                    Type INTEGER NOT NULL DEFAULT 2,
                    UserDataFolder TEXT NOT NULL,
                    IsDefault INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    LastUsedAt TEXT NOT NULL
                );
                
                CREATE INDEX IF NOT EXISTS IX_Profiles_IsDefault ON Profiles(IsDefault);";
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
            cmd.CommandText = "SELECT * FROM Profiles ORDER BY IsDefault DESC, CreatedAt";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var profile = new Profile
                {
                    Id = reader.GetInt64(0),
                    Name = reader.GetString(1),
                    IconPath = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Type = (ProfileType)reader.GetInt32(3),
                    UserDataFolder = reader.GetString(4),
                    IsDefault = reader.GetBoolean(5),
                    CreatedAt = DateTime.Parse(reader.GetString(6)),
                    LastUsedAt = DateTime.Parse(reader.GetString(7))
                };
                _profiles.Add(profile);
            }

            // Set active profile to default or first
            ActiveProfile = _profiles.FirstOrDefault(p => p.IsDefault) ?? _profiles.FirstOrDefault();

            // Create default profile if none exist
            if (ActiveProfile == null)
            {
                await CreateDefaultProfileAsync();
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task CreateDefaultProfileAsync()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var userDataFolder = Path.Combine(appData, "Compass", "Profiles", "Default");

        var profile = new Profile
        {
            Name = "Personal",
            Type = ProfileType.Personal,
            UserDataFolder = userDataFolder,
            IsDefault = true,
            CreatedAt = DateTime.UtcNow,
            LastUsedAt = DateTime.UtcNow
        };

        await SaveProfileAsync(profile);
        _profiles.Add(profile);
        ActiveProfile = profile;
    }

    public Profile CreateProfile(string name, string? iconPath = null)
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var userDataFolder = Path.Combine(appData, "Compass", "Profiles", name.Replace(" ", "_") + "_" + Guid.NewGuid().ToString("N")[..8]);

        var profile = new Profile
        {
            Name = name,
            IconPath = iconPath,
            Type = ProfileType.Custom,
            UserDataFolder = userDataFolder,
            IsDefault = false,
            CreatedAt = DateTime.UtcNow,
            LastUsedAt = DateTime.UtcNow
        };

        SaveProfileAsync(profile).GetAwaiter().GetResult();
        _profiles.Add(profile);
        return profile;
    }

    public void DeleteProfile(Profile profile)
    {
        if (profile.IsDefault)
        {
            throw new InvalidOperationException("Cannot delete default profile");
        }

        if (_profiles.Count <= 1)
        {
            throw new InvalidOperationException("Cannot delete the last profile");
        }

        var wasActive = ActiveProfile == profile;
        _profiles.Remove(profile);

        // Delete from database
        DeleteProfileAsync(profile).GetAwaiter().GetResult();

        // Delete user data folder
        try
        {
            if (Directory.Exists(profile.UserDataFolder))
            {
                Directory.Delete(profile.UserDataFolder, true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete profile user data folder: {Folder}", profile.UserDataFolder);
        }

        if (wasActive)
        {
            SwitchProfile(_profiles.First());
        }
    }

    public void SwitchProfile(Profile profile)
    {
        if (!_profiles.Contains(profile)) return;
        if (ActiveProfile == profile) return;

        ActiveProfile = profile;
        profile.LastUsedAt = DateTime.UtcNow;
        _ = UpdateProfileLastUsedAsync(profile);
    }

    public Profile? GetProfileById(string id)
    {
        if (long.TryParse(id, out var profileId))
        {
            return _profiles.FirstOrDefault(p => p.Id == profileId);
        }
        return null;
    }

    public Profile? GetDefaultProfile() => _profiles.FirstOrDefault(p => p.IsDefault);

    private async Task SaveProfileAsync(Profile profile)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            if (profile.Id == 0)
            {
                cmd.CommandText = @"
                    INSERT INTO Profiles (Name, IconPath, Type, UserDataFolder, IsDefault, CreatedAt, LastUsedAt)
                    VALUES (@name, @iconPath, @type, @userDataFolder, @isDefault, @createdAt, @lastUsedAt);
                    SELECT last_insert_rowid();";
            }
            else
            {
                cmd.CommandText = @"
                    UPDATE Profiles SET Name=@name, IconPath=@iconPath, Type=@type, 
                    UserDataFolder=@userDataFolder, IsDefault=@isDefault, LastUsedAt=@lastUsedAt
                    WHERE Id=@id;";
                cmd.Parameters.AddWithValue("@id", profile.Id);
            }

            cmd.Parameters.AddWithValue("@name", profile.Name);
            cmd.Parameters.AddWithValue("@iconPath", profile.IconPath ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@type", (int)profile.Type);
            cmd.Parameters.AddWithValue("@userDataFolder", profile.UserDataFolder);
            cmd.Parameters.AddWithValue("@isDefault", profile.IsDefault ? 1 : 0);
            cmd.Parameters.AddWithValue("@createdAt", profile.CreatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("@lastUsedAt", profile.LastUsedAt.ToString("O"));

            if (profile.Id == 0)
            {
                var result = await cmd.ExecuteScalarAsync();
                profile.Id = Convert.ToInt64(result);
            }
            else
            {
                await cmd.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task UpdateProfileLastUsedAsync(Profile profile)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE Profiles SET LastUsedAt=@lastUsedAt WHERE Id=@id";
            cmd.Parameters.AddWithValue("@lastUsedAt", profile.LastUsedAt.ToString("O"));
            cmd.Parameters.AddWithValue("@id", profile.Id);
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
            cmd.CommandText = "DELETE FROM Profiles WHERE Id=@id";
            cmd.Parameters.AddWithValue("@id", profile.Id);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private void OnPropertyChanged(string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}