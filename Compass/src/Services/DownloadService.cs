using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed partial class DownloadService : ObservableObject, IDownloadService
{
    private readonly ILogger<DownloadService> _logger;
    private readonly string _dbPath;
    private readonly ISettingsService _settings;
    private readonly ObservableCollection<DownloadItem> _activeDownloads = new();
    private readonly ObservableCollection<DownloadItem> _recentDownloads = new();
    private readonly SemaphoreSlim _dbLock = new(1, 1);
    private readonly Dictionary<long, CoreWebView2DownloadOperation> _operations = new();

    public event EventHandler<DownloadEventArgs>? DownloadStarted;
    public event EventHandler<DownloadEventArgs>? DownloadProgress;
    public event EventHandler<DownloadEventArgs>? DownloadCompleted;
    public event EventHandler<DownloadEventArgs>? DownloadFailed;
    public event EventHandler<DownloadEventArgs>? DownloadCancelled;

    public IReadOnlyList<DownloadItem> ActiveDownloads => _activeDownloads;
    public IReadOnlyList<DownloadItem> RecentDownloads => _recentDownloads;

    [ObservableProperty]
    public partial bool IsPopoverOpen { get; set; }

    public DownloadService(ILogger<DownloadService> logger, ISettingsService settings)
    {
        _logger = logger;
        _settings = settings;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var compassDir = Path.Combine(appData, "Compass");
        Directory.CreateDirectory(compassDir);
        _dbPath = Path.Combine(compassDir, "compass.db");
        InitializeDatabaseAsync().GetAwaiter().GetResult();
        LoadRecentDownloadsAsync().GetAwaiter().GetResult();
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
                CREATE TABLE IF NOT EXISTS Downloads (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProfileId INTEGER NOT NULL,
                    Url TEXT NOT NULL,
                    FileName TEXT NOT NULL,
                    FilePath TEXT NOT NULL,
                    MimeType TEXT,
                    TotalBytes INTEGER NOT NULL DEFAULT 0,
                    ReceivedBytes INTEGER NOT NULL DEFAULT 0,
                    State INTEGER NOT NULL DEFAULT 0,
                    Referrer TEXT,
                    StartTime TEXT NOT NULL,
                    EndTime TEXT,
                    ErrorMessage TEXT,
                    IsDangerous INTEGER NOT NULL DEFAULT 0,
                    HasMarkOfWeb INTEGER NOT NULL DEFAULT 1,
                    Etag TEXT,
                    CanResume INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id)
                );
                
                CREATE INDEX IF NOT EXISTS IX_Downloads_ProfileId_StartTime ON Downloads(ProfileId, StartTime DESC);";
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task LoadRecentDownloadsAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM Downloads WHERE ProfileId = @profileId ORDER BY StartTime DESC LIMIT 50";
            cmd.Parameters.AddWithValue("@profileId", profileId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var download = new DownloadItem
                {
                    Id = reader.GetInt64(0),
                    ProfileId = reader.GetInt64(1),
                    Url = reader.GetString(2),
                    FileName = reader.GetString(3),
                    FilePath = reader.GetString(4),
                    MimeType = reader.IsDBNull(5) ? null : reader.GetString(5),
                    TotalBytes = reader.GetInt64(6),
                    ReceivedBytes = reader.GetInt64(7),
                    State = (DownloadState)reader.GetInt32(8),
                    Referrer = reader.IsDBNull(9) ? null : reader.GetString(9),
                    StartTime = DateTime.Parse(reader.GetString(10)),
                    EndTime = reader.IsDBNull(11) ? null : DateTime.Parse(reader.GetString(11)),
                    ErrorMessage = reader.IsDBNull(12) ? null : reader.GetString(12),
                    IsDangerous = reader.GetBoolean(13),
                    HasMarkOfWeb = reader.GetBoolean(14),
                    Etag = reader.IsDBNull(15) ? null : reader.GetString(15),
                    CanResume = reader.GetBoolean(16)
                };

                if (download.State == DownloadState.InProgress || download.State == DownloadState.Pending)
                {
                    download.State = DownloadState.Failed; // Mark interrupted downloads as failed
                    _recentDownloads.Add(download);
                }
                else
                {
                    _recentDownloads.Add(download);
                }
            }
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public async Task<DownloadItem> StartDownloadAsync(string url, string suggestedFileName, string? referrer = null)
    {
        var downloadPath = _settings.DownloadPath;
        var filePath = Path.Combine(downloadPath, suggestedFileName);
        
        // Ensure unique filename
        var counter = 1;
        var originalPath = filePath;
        while (File.Exists(filePath))
        {
            var name = Path.GetFileNameWithoutExtension(originalPath);
            var ext = Path.GetExtension(originalPath);
            filePath = Path.Combine(downloadPath, $"{name} ({counter}){ext}");
            counter++;
        }

        var download = new DownloadItem
        {
            ProfileId = GetActiveProfileId(),
            Url = url,
            FileName = Path.GetFileName(filePath),
            FilePath = filePath,
            State = DownloadState.Pending,
            Referrer = referrer,
            StartTime = DateTime.UtcNow,
            HasMarkOfWeb = true
        };

        _activeDownloads.Add(download);
        DownloadStarted?.Invoke(this, new DownloadEventArgs { Download = download });

        // Save to database
        await SaveDownloadAsync(download);

        // Start actual download via WebView2
        // This would be called from the WebView2 download starting event
        // For now, simulate
        _ = SimulateDownloadAsync(download);

        return download;
    }

    private async Task SimulateDownloadAsync(DownloadItem download)
    {
        download.State = DownloadState.InProgress;
        DownloadProgress?.Invoke(this, new DownloadEventArgs { Download = download });
        await UpdateDownloadAsync(download);

        try
        {
            // Simulate download progress
            for (int i = 0; i <= 100; i += 10)
            {
                await Task.Delay(100);
                download.ReceivedBytes = (long)(download.TotalBytes * i / 100.0);
                DownloadProgress?.Invoke(this, new DownloadEventArgs { Download = download });
                await UpdateDownloadAsync(download);
            }

            download.State = DownloadState.Completed;
            download.EndTime = DateTime.UtcNow;
            download.ReceivedBytes = download.TotalBytes;
            DownloadCompleted?.Invoke(this, new DownloadEventArgs { Download = download });
        }
        catch (Exception ex)
        {
            download.State = DownloadState.Failed;
            download.ErrorMessage = ex.Message;
            download.EndTime = DateTime.UtcNow;
            DownloadFailed?.Invoke(this, new DownloadEventArgs { Download = download });
        }
        finally
        {
            await UpdateDownloadAsync(download);
            MoveToRecent(download);
        }
    }

    public void PauseDownload(DownloadItem download)
    {
        if (download.State != DownloadState.InProgress) return;
        
        download.State = DownloadState.Paused;
        DownloadProgress?.Invoke(this, new DownloadEventArgs { Download = download });
        _ = UpdateDownloadAsync(download);
        
        // Pause WebView2 download operation
        if (_operations.TryGetValue(download.Id, out var operation))
        {
            operation.Pause();
        }
    }

    public void ResumeDownload(DownloadItem download)
    {
        if (download.State != DownloadState.Paused) return;
        
        download.State = DownloadState.InProgress;
        DownloadProgress?.Invoke(this, new DownloadEventArgs { Download = download });
        _ = UpdateDownloadAsync(download);
        
        // Resume WebView2 download operation
        if (_operations.TryGetValue(download.Id, out var operation))
        {
            operation.Resume();
        }
    }

    public void CancelDownload(DownloadItem download)
    {
        if (download.State == DownloadState.Completed || download.State == DownloadState.Cancelled) return;
        
        download.State = DownloadState.Cancelled;
        download.EndTime = DateTime.UtcNow;
        DownloadCancelled?.Invoke(this, new DownloadEventArgs { Download = download });
        _ = UpdateDownloadAsync(download);
        
        // Cancel WebView2 download operation
        if (_operations.TryGetValue(download.Id, out var operation))
        {
            operation.Cancel();
        }
        
        MoveToRecent(download);
    }

    public void RemoveDownload(DownloadItem download)
    {
        _activeDownloads.Remove(download);
        _recentDownloads.Remove(download);
        _ = DeleteDownloadAsync(download.Id);
    }

    public void ClearCompletedDownloads()
    {
        var completed = _recentDownloads.Where(d => d.State == DownloadState.Completed).ToList();
        foreach (var download in completed)
        {
            _recentDownloads.Remove(download);
            _ = DeleteDownloadAsync(download.Id);
        }
    }

    public void OpenDownload(DownloadItem download)
    {
        if (download.State != DownloadState.Completed) return;
        
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = download.FilePath,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open download: {Path}", download.FilePath);
        }
    }

    public void ShowInFolder(DownloadItem download)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{download.FilePath}\"",
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to show in folder: {Path}", download.FilePath);
        }
    }

    public void RegisterDownloadOperation(long downloadId, CoreWebView2DownloadOperation operation)
    {
        _operations[downloadId] = operation;
        
        operation.StateChanged += (sender, args) =>
        {
            var download = _activeDownloads.FirstOrDefault(d => d.Id == downloadId);
            if (download == null) return;

            download.State = operation.State switch
            {
                CoreWebView2DownloadState.InProgress => DownloadState.InProgress,
                CoreWebView2DownloadState.Completed => DownloadState.Completed,
                CoreWebView2DownloadState.Cancelled => DownloadState.Cancelled,
                CoreWebView2DownloadState.Interrupted => DownloadState.Failed,
                _ => download.State
            };

            download.TotalBytes = operation.TotalBytesToReceive;
            download.ReceivedBytes = operation.BytesReceived;
            download.CanResume = operation.CanResume;
            download.MimeType = operation.MimeType;

            if (operation.State == CoreWebView2DownloadState.InProgress)
            {
                DownloadProgress?.Invoke(this, new DownloadEventArgs { Download = download });
            }
            else if (operation.State == CoreWebView2DownloadState.Completed)
            {
                download.EndTime = DateTime.UtcNow;
                DownloadCompleted?.Invoke(this, new DownloadEventArgs { Download = download });
                MoveToRecent(download);
            }
            else if (operation.State == CoreWebView2DownloadState.Interrupted)
            {
                download.EndTime = DateTime.UtcNow;
                download.ErrorMessage = operation.InterruptReason.ToString();
                DownloadFailed?.Invoke(this, new DownloadEventArgs { Download = download });
                MoveToRecent(download);
            }

            _ = UpdateDownloadAsync(download);
        };
    }

    private void MoveToRecent(DownloadItem download)
    {
        _activeDownloads.Remove(download);
        _recentDownloads.Insert(0, download);
        
        // Keep only last 50
        while (_recentDownloads.Count > 50)
        {
            var old = _recentDownloads[^1];
            _recentDownloads.RemoveAt(_recentDownloads.Count - 1);
            _ = DeleteDownloadAsync(old.Id);
        }
    }

    private async Task SaveDownloadAsync(DownloadItem download)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            if (download.Id == 0)
            {
                cmd.CommandText = @"
                    INSERT INTO Downloads (ProfileId, Url, FileName, FilePath, MimeType, TotalBytes, ReceivedBytes, State, Referrer, StartTime, EndTime, ErrorMessage, IsDangerous, HasMarkOfWeb, Etag, CanResume)
                    VALUES (@profileId, @url, @fileName, @filePath, @mimeType, @totalBytes, @receivedBytes, @state, @referrer, @startTime, @endTime, @errorMessage, @isDangerous, @hasMarkOfWeb, @etag, @canResume);
                    SELECT last_insert_rowid();";
            }
            else
            {
                cmd.CommandText = @"
                    UPDATE Downloads SET 
                        TotalBytes = @totalBytes, ReceivedBytes = @receivedBytes, State = @state,
                        EndTime = @endTime, ErrorMessage = @errorMessage, CanResume = @canResume
                    WHERE Id = @id AND ProfileId = @profileId";
                cmd.Parameters.AddWithValue("@id", download.Id);
            }

            cmd.Parameters.AddWithValue("@profileId", download.ProfileId);
            cmd.Parameters.AddWithValue("@url", download.Url);
            cmd.Parameters.AddWithValue("@fileName", download.FileName);
            cmd.Parameters.AddWithValue("@filePath", download.FilePath);
            cmd.Parameters.AddWithValue("@mimeType", download.MimeType ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@totalBytes", download.TotalBytes);
            cmd.Parameters.AddWithValue("@receivedBytes", download.ReceivedBytes);
            cmd.Parameters.AddWithValue("@state", (int)download.State);
            cmd.Parameters.AddWithValue("@referrer", download.Referrer ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@startTime", download.StartTime.ToString("O"));
            cmd.Parameters.AddWithValue("@endTime", download.EndTime?.ToString("O") ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@errorMessage", download.ErrorMessage ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@isDangerous", download.IsDangerous ? 1 : 0);
            cmd.Parameters.AddWithValue("@hasMarkOfWeb", download.HasMarkOfWeb ? 1 : 0);
            cmd.Parameters.AddWithValue("@etag", download.Etag ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@canResume", download.CanResume ? 1 : 0);

            if (download.Id == 0)
            {
                var result = await cmd.ExecuteScalarAsync();
                download.Id = Convert.ToInt64(result);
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

    private async Task UpdateDownloadAsync(DownloadItem download)
    {
        await SaveDownloadAsync(download);
    }

    private async Task DeleteDownloadAsync(long id)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var profileId = GetActiveProfileId();
            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM Downloads WHERE Id = @id AND ProfileId = @profileId";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@profileId", profileId);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private long GetActiveProfileId() => 1; // TODO: Inject IProfileManager
}