using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.Core;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed class DownloadService : IDownloadService, INotifyPropertyChanged
{
    private readonly ILogger<DownloadService> _logger;
    private readonly string _dbPath;
    private readonly ObservableCollection<DownloadItem> _activeDownloads = new();
    private readonly ObservableCollection<DownloadItem> _recentDownloads = new();
    private readonly Dictionary<long, CoreWebView2DownloadOperation> _operations = new();
    private readonly SemaphoreSlim _dbLock = new(1, 1);
    private long _nextId = 1;

    public event EventHandler<DownloadEventArgs>? DownloadStarted;
    public event EventHandler<DownloadEventArgs>? DownloadProgress;
    public event EventHandler<DownloadEventArgs>? DownloadCompleted;
    public event EventHandler<DownloadEventArgs>? DownloadFailed;
    public event EventHandler<DownloadEventArgs>? DownloadCancelled;
    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<DownloadItem> ActiveDownloads => _activeDownloads;
    public IReadOnlyList<DownloadItem> RecentDownloads => _recentDownloads;
    public bool IsPopoverOpen { get; set; }

    public DownloadService(ILogger<DownloadService> logger)
    {
        _logger = logger;
        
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
                    Url TEXT NOT NULL,
                    FileName TEXT NOT NULL,
                    FilePath TEXT NOT NULL,
                    Referrer TEXT,
                    TotalBytes INTEGER NOT NULL DEFAULT 0,
                    ReceivedBytes INTEGER NOT NULL DEFAULT 0,
                    State INTEGER NOT NULL DEFAULT 0,
                    ErrorMessage TEXT,
                    StartedAt TEXT NOT NULL,
                    CompletedAt TEXT,
                    MimeType TEXT
                );
                
                CREATE INDEX IF NOT EXISTS IX_Downloads_StartedAt ON Downloads(StartedAt DESC);";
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

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT * FROM Downloads ORDER BY StartedAt DESC LIMIT 100";

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = new DownloadItem
                {
                    Id = reader.GetInt64(0),
                    Url = reader.GetString(1),
                    FileName = reader.GetString(2),
                    FilePath = reader.GetString(3),
                    Referrer = reader.IsDBNull(4) ? null : reader.GetString(4),
                    TotalBytes = reader.GetInt64(5),
                    ReceivedBytes = reader.GetInt64(6),
                    State = (DownloadState)reader.GetInt32(7),
                    ErrorMessage = reader.IsDBNull(8) ? null : reader.GetString(8),
                    StartedAt = DateTime.Parse(reader.GetString(9)),
                    CompletedAt = reader.IsDBNull(10) ? null : DateTime.Parse(reader.GetString(10)),
                    MimeType = reader.IsDBNull(11) ? null : reader.GetString(11)
                };

                _recentDownloads.Add(item);
                if (item.State == DownloadState.InProgress || item.State == DownloadState.Paused)
                {
                    _activeDownloads.Add(item);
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
        var settings = (App.Current as App)?.Services.GetService<ISettingsService>();
        var downloadFolder = settings?.DownloadPath ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var downloadsPath = Path.Combine(downloadFolder, "Downloads");
        Directory.CreateDirectory(downloadsPath);

        var fileName = suggestedFileName;
        var filePath = Path.Combine(downloadsPath, fileName);
        
        // Handle duplicates
        var counter = 1;
        var originalPath = filePath;
        while (File.Exists(filePath))
        {
            var ext = Path.GetExtension(originalPath);
            var name = Path.GetFileNameWithoutExtension(originalPath);
            fileName = $"{name} ({counter}){ext}";
            filePath = Path.Combine(downloadsPath, fileName);
            counter++;
        }

        var item = new DownloadItem
        {
            Id = _nextId++,
            Url = url,
            FileName = fileName,
            FilePath = filePath,
            Referrer = referrer,
            State = DownloadState.InProgress,
            StartedAt = DateTime.UtcNow
        };

        _activeDownloads.Add(item);
        _recentDownloads.Insert(0, item);
        if (_recentDownloads.Count > 100) _recentDownloads.RemoveAt(_recentDownloads.Count - 1);

        await SaveDownloadAsync(item);
        DownloadStarted?.Invoke(this, new DownloadEventArgs { Download = item });
        OnPropertyChanged(nameof(ActiveDownloads));
        OnPropertyChanged(nameof(RecentDownloads));

        return item;
    }

    public void RegisterDownloadOperation(long downloadId, CoreWebView2DownloadOperation operation)
    {
        _operations[downloadId] = operation;
        
        operation.StateChanged += async (s, e) =>
        {
            if (_operations.TryGetValue(downloadId, out var op))
            {
                await UpdateFromOperationAsync(downloadId, op);
            }
        };
    }

    private async Task UpdateFromOperationAsync(long downloadId, CoreWebView2DownloadOperation operation)
    {
        var item = _activeDownloads.FirstOrDefault(d => d.Id == downloadId) 
            ?? _recentDownloads.FirstOrDefault(d => d.Id == downloadId);
        
        if (item == null) return;

        item.TotalBytes = operation.TotalBytesToReceive;
        item.ReceivedBytes = operation.BytesReceived;
        item.MimeType = operation.MimeType;

        switch (operation.State)
        {
            case CoreWebView2DownloadState.InProgress:
                item.State = DownloadState.InProgress;
                DownloadProgress?.Invoke(this, new DownloadEventArgs { Download = item });
                break;
            case CoreWebView2DownloadState.Completed:
                item.State = DownloadState.Completed;
                item.CompletedAt = DateTime.UtcNow;
                item.ReceivedBytes = item.TotalBytes;
                _activeDownloads.Remove(item);
                DownloadCompleted?.Invoke(this, new DownloadEventArgs { Download = item });
                break;
            case CoreWebView2DownloadState.Interrupted:
                item.State = DownloadState.Failed;
                item.ErrorMessage = operation.InterruptReason.ToString();
                _activeDownloads.Remove(item);
                DownloadFailed?.Invoke(this, new DownloadEventArgs { Download = item });
                break;
        }

        await SaveDownloadAsync(item);
        OnPropertyChanged(nameof(ActiveDownloads));
        OnPropertyChanged(nameof(RecentDownloads));
    }

    public void PauseDownload(DownloadItem download)
    {
        if (_operations.TryGetValue(download.Id, out var operation))
        {
            operation.Pause();
            download.State = DownloadState.Paused;
            DownloadProgress?.Invoke(this, new DownloadEventArgs { Download = download });
            SaveDownloadAsync(download).GetAwaiter().GetResult();
        }
    }

    public void ResumeDownload(DownloadItem download)
    {
        if (_operations.TryGetValue(download.Id, out var operation))
        {
            operation.Resume();
            download.State = DownloadState.InProgress;
            DownloadProgress?.Invoke(this, new DownloadEventArgs { Download = download });
            SaveDownloadAsync(download).GetAwaiter().GetResult();
        }
    }

    public void CancelDownload(DownloadItem download)
    {
        if (_operations.TryGetValue(download.Id, out var operation))
        {
            operation.Cancel();
            download.State = DownloadState.Cancelled;
            _activeDownloads.Remove(download);
            _operations.Remove(download.Id);
            DownloadCancelled?.Invoke(this, new DownloadEventArgs { Download = download });
            SaveDownloadAsync(download).GetAwaiter().GetResult();
        }
    }

    public void RemoveDownload(DownloadItem download)
    {
        _recentDownloads.Remove(download);
        _activeDownloads.Remove(download);
        DeleteDownloadAsync(download.Id).GetAwaiter().GetResult();
        OnPropertyChanged(nameof(ActiveDownloads));
        OnPropertyChanged(nameof(RecentDownloads));
    }

    public void ClearCompletedDownloads()
    {
        var completed = _recentDownloads.Where(d => d.State == DownloadState.Completed || d.State == DownloadState.Failed || d.State == DownloadState.Cancelled).ToList();
        foreach (var item in completed)
        {
            _recentDownloads.Remove(item);
            DeleteDownloadAsync(item.Id).GetAwaiter().GetResult();
        }
        OnPropertyChanged(nameof(RecentDownloads));
    }

    public void OpenDownload(DownloadItem download)
    {
        if (File.Exists(download.FilePath))
        {
            Windows.System.Launcher.LaunchFileAsync(new Windows.Storage.StorageFile(download.FilePath));
        }
    }

    public void ShowInFolder(DownloadItem download)
    {
        if (File.Exists(download.FilePath))
        {
            Windows.System.Launcher.LaunchFolderPathAsync(Path.GetDirectoryName(download.FilePath)!);
        }
    }

    private async Task SaveDownloadAsync(DownloadItem item)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT OR REPLACE INTO Downloads (Id, Url, FileName, FilePath, Referrer, TotalBytes, ReceivedBytes, State, ErrorMessage, StartedAt, CompletedAt, MimeType)
                VALUES (@id, @url, @fileName, @filePath, @referrer, @totalBytes, @receivedBytes, @state, @errorMessage, @startedAt, @completedAt, @mimeType)";
            cmd.Parameters.AddWithValue("@id", item.Id);
            cmd.Parameters.AddWithValue("@url", item.Url);
            cmd.Parameters.AddWithValue("@fileName", item.FileName);
            cmd.Parameters.AddWithValue("@filePath", item.FilePath);
            cmd.Parameters.AddWithValue("@referrer", item.Referrer ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@totalBytes", item.TotalBytes);
            cmd.Parameters.AddWithValue("@receivedBytes", item.ReceivedBytes);
            cmd.Parameters.AddWithValue("@state", (int)item.State);
            cmd.Parameters.AddWithValue("@errorMessage", item.ErrorMessage ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@startedAt", item.StartedAt.ToString("O"));
            cmd.Parameters.AddWithValue("@completedAt", item.CompletedAt?.ToString("O") ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@mimeType", item.MimeType ?? (object)DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task DeleteDownloadAsync(long id)
    {
        await _dbLock.WaitAsync();
        try
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM Downloads WHERE Id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public bool HasActiveDownloads => _activeDownloads.Count > 0;
    public bool HasCompletedDownloads => _recentDownloads.Any(d => d.State == DownloadState.Completed);
    public int ActiveDownloadCount => _activeDownloads.Count;

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}