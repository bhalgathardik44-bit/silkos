# Database Schema

## Overview
- **Engine**: SQLite 3.x via `Microsoft.Data.Sqlite`
- **File**: `%LocalAppData%\Compass\compass.db`
- **Mode**: WAL (Write-Ahead Logging) for concurrency
- **Migrations**: Versioned, idempotent, run on startup
- **Backup**: Periodic `.bak` files, user-initiated export

---

## Schema Diagram

```
┌─────────────┐       ┌──────────────────┐       ┌─────────────┐
│  Profiles   │◄──────│  TabGroups       │──────►│    Tabs     │
└─────────────┘       └──────────────────┘       └─────────────┘
      │                      │                       │
      │                      │                       │
      ▼                      ▼                       ▼
┌─────────────┐       ┌──────────────────┐       ┌─────────────┐
│ Bookmark    │       │  Bookmark        │       │  History    │
│ Folders     │       │  Bookmarks       │       │  Entries    │
└─────────────┘       └──────────────────┘       └─────────────┘
      │                                              │
      │                                              │
      ▼                                              ▼
┌─────────────┐                              ┌─────────────┐
│ Reading     │                              │  Favicons   │
│ List Items  │                              └─────────────┘
└─────────────┘
      │
      ▼
┌─────────────┐
│ Downloads   │
└─────────────┘
      │
      ▼
┌─────────────┐
│ Site        │
│ Settings    │
└─────────────┘
      │
      ▼
┌─────────────┐
│  Settings   │  (single row, Id=1)
└─────────────┘
      │
      ▼
┌─────────────┐
│  Migrations │
└─────────────┘
```

---

## Table Definitions

### Profiles
```sql
CREATE TABLE Profiles (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    IconPath TEXT,
    Type INTEGER NOT NULL DEFAULT 2,  -- 0=Personal, 1=Work, 2=Custom
    UserDataFolder TEXT NOT NULL,      -- WebView2 user data path
    IsDefault INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL,           -- ISO 8601
    LastUsedAt TEXT NOT NULL           -- ISO 8601
);

CREATE INDEX IX_Profiles_IsDefault ON Profiles(IsDefault);
CREATE INDEX IX_Profiles_LastUsedAt ON Profiles(LastUsedAt DESC);
```

### TabGroups
```sql
CREATE TABLE TabGroups (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProfileId INTEGER NOT NULL,
    Name TEXT NOT NULL,
    Color TEXT NOT NULL DEFAULT '#007AFF',  -- Hex color
    Order INTEGER NOT NULL DEFAULT 0,
    IsCollapsed INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL,
    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
);

CREATE INDEX IX_TabGroups_ProfileId_Order ON TabGroups(ProfileId, Order);
```

### Tabs
```sql
CREATE TABLE Tabs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProfileId INTEGER NOT NULL,
    GroupId INTEGER,  -- NULL = ungrouped
    Index INTEGER NOT NULL DEFAULT 0,
    IsPinned INTEGER NOT NULL DEFAULT 0,
    IsPrivate INTEGER NOT NULL DEFAULT 0,
    IsMuted INTEGER NOT NULL DEFAULT 0,
    IsActive INTEGER NOT NULL DEFAULT 0,
    IsLoading INTEGER NOT NULL DEFAULT 0,
    LoadProgress REAL NOT NULL DEFAULT 0,
    State INTEGER NOT NULL DEFAULT 1,  -- 0=Loading, 1=Loaded, 2=Error, 3=Suspended, 4=Crashed
    Url TEXT NOT NULL,
    Title TEXT NOT NULL,
    FaviconUrl TEXT,
    FaviconData BLOB,
    CanGoBack INTEGER NOT NULL DEFAULT 0,
    CanGoForward INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL,
    LastAccessedAt TEXT NOT NULL,
    SuspendedAt TEXT,
    ErrorMessage TEXT,
    NavigationHistory TEXT,  -- JSON array of {Url, Title, Timestamp}
    NavigationIndex INTEGER NOT NULL DEFAULT -1,
    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE,
    FOREIGN KEY(GroupId) REFERENCES TabGroups(Id) ON DELETE SET NULL
);

CREATE INDEX IX_Tabs_ProfileId_GroupId_Index ON Tabs(ProfileId, GroupId, Index);
CREATE INDEX IX_Tabs_LastAccessedAt ON Tabs(LastAccessedAt DESC);
```

### History
```sql
CREATE TABLE History (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProfileId INTEGER NOT NULL,
    Url TEXT NOT NULL,
    Title TEXT NOT NULL,
    VisitTime TEXT NOT NULL,  -- ISO 8601
    VisitCount INTEGER NOT NULL DEFAULT 1,
    TypedCount INTEGER,  -- NULL if not typed
    FaviconUrl TEXT,
    FaviconData BLOB,
    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
);

CREATE INDEX IX_History_ProfileId_VisitTime ON History(ProfileId, VisitTime DESC);
CREATE INDEX IX_History_Url ON History(Url);

-- Full-Text Search virtual table
CREATE VIRTUAL TABLE History_FTS USING fts5(
    Url, Title, ProfileId UNINDEXED,
    content=History, content_rowid=Id
);

-- Triggers to keep FTS in sync
CREATE TRIGGER History_ai AFTER INSERT ON History BEGIN
    INSERT INTO History_FTS(rowid, Url, Title, ProfileId) 
    VALUES (new.Id, new.Url, new.Title, new.ProfileId);
END;

CREATE TRIGGER History_ad AFTER DELETE ON History BEGIN
    INSERT INTO History_FTS(History_FTS, rowid, Url, Title, ProfileId) 
    VALUES ('delete', old.Id, old.Url, old.Title, old.ProfileId);
END;

CREATE TRIGGER History_au AFTER UPDATE ON History BEGIN
    INSERT INTO History_FTS(History_FTS, rowid, Url, Title, ProfileId) 
    VALUES ('delete', old.Id, old.Url, old.Title, old.ProfileId);
    INSERT INTO History_FTS(rowid, Url, Title, ProfileId) 
    VALUES (new.Id, new.Url, new.Title, new.ProfileId);
END;
```

### BookmarkFolders
```sql
CREATE TABLE BookmarkFolders (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ParentId INTEGER,  -- NULL = root
    ProfileId INTEGER NOT NULL,
    Title TEXT NOT NULL,
    Index INTEGER NOT NULL DEFAULT 0,
    DateAdded TEXT NOT NULL,
    DateModified TEXT,
    IsRoot INTEGER NOT NULL DEFAULT 0,
    IsBookmarkBar INTEGER NOT NULL DEFAULT 0,
    IsFavorites INTEGER NOT NULL DEFAULT 0,
    IsUnfiled INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY(ParentId) REFERENCES BookmarkFolders(Id) ON DELETE CASCADE,
    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
);

CREATE INDEX IX_BookmarkFolders_ProfileId_ParentId ON BookmarkFolders(ProfileId, ParentId);
CREATE INDEX IX_BookmarkFolders_Special ON BookmarkFolders(ProfileId, IsBookmarkBar, IsFavorites, IsUnfiled);
```

### Bookmarks
```sql
CREATE TABLE Bookmarks (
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
    FOREIGN KEY(FolderId) REFERENCES BookmarkFolders(Id) ON DELETE CASCADE,
    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
);

CREATE INDEX IX_Bookmarks_FolderId_Index ON Bookmarks(FolderId, Index);
CREATE INDEX IX_Bookmarks_Url ON Bookmarks(Url);
```

### ReadingList
```sql
CREATE TABLE ReadingList (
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
    OfflinePath TEXT,  -- Path to saved MHTML/PDF
    PreviewImage BLOB,
    WordCount INTEGER NOT NULL DEFAULT 0,
    EstimatedReadingTimeMinutes INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
);

CREATE INDEX IX_ReadingList_ProfileId_DateAdded ON ReadingList(ProfileId, DateAdded DESC);
CREATE INDEX IX_ReadingList_IsRead ON ReadingList(IsRead);
```

### Downloads
```sql
CREATE TABLE Downloads (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProfileId INTEGER NOT NULL,
    Url TEXT NOT NULL,
    FileName TEXT NOT NULL,
    FilePath TEXT NOT NULL,
    MimeType TEXT,
    TotalBytes INTEGER NOT NULL DEFAULT 0,
    ReceivedBytes INTEGER NOT NULL DEFAULT 0,
    State INTEGER NOT NULL DEFAULT 0,  -- 0=Pending, 1=InProgress, 2=Paused, 3=Completed, 4=Failed, 5=Cancelled
    Referrer TEXT,
    StartTime TEXT NOT NULL,
    EndTime TEXT,
    ErrorMessage TEXT,
    IsDangerous INTEGER NOT NULL DEFAULT 0,
    HasMarkOfWeb INTEGER NOT NULL DEFAULT 1,
    Etag TEXT,
    CanResume INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
);

CREATE INDEX IX_Downloads_ProfileId_StartTime ON Downloads(ProfileId, StartTime DESC);
CREATE INDEX IX_Downloads_State ON Downloads(State);
```

### SiteSettings
```sql
CREATE TABLE SiteSettings (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProfileId INTEGER NOT NULL,
    Origin TEXT NOT NULL,  -- e.g., "https://example.com"
    ZoomLevel REAL NOT NULL DEFAULT 1.0,
    CameraPermission INTEGER NOT NULL DEFAULT 2,  -- 0=Allow, 1=Block, 2=Ask
    MicrophonePermission INTEGER NOT NULL DEFAULT 2,
    LocationPermission INTEGER NOT NULL DEFAULT 2,
    NotificationsPermission INTEGER NOT NULL DEFAULT 2,
    PopupsPermission INTEGER NOT NULL DEFAULT 0,  -- 0=Allow, 1=Block
    AutoplayPermission INTEGER NOT NULL DEFAULT 0,
    ContentBlockerEnabled INTEGER NOT NULL DEFAULT 1,
    LastModified TEXT NOT NULL,
    FOREIGN KEY(ProfileId) REFERENCES Profiles(Id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX IX_SiteSettings_ProfileId_Origin ON SiteSettings(ProfileId, Origin);
```

### Favicons
```sql
CREATE TABLE Favicons (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Url TEXT NOT NULL UNIQUE,  -- Full favicon URL
    Domain TEXT NOT NULL,      -- e.g., "example.com"
    Data BLOB NOT NULL,        -- PNG/ICO bytes
    Width INTEGER NOT NULL,
    Height INTEGER NOT NULL,
    FetchedAt TEXT NOT NULL,
    ExpiresAt TEXT NOT NULL    -- FetchedAt + 30 days
);

CREATE INDEX IX_Favicons_Domain ON Favicons(Domain);
CREATE INDEX IX_Favicons_ExpiresAt ON Favicons(ExpiresAt);
```

### Settings
```sql
CREATE TABLE Settings (
    Id INTEGER PRIMARY KEY CHECK (Id = 1),  -- Singleton
    
    -- Appearance
    Theme INTEGER NOT NULL DEFAULT 2,           -- 0=Light, 1=Dark, 2=System
    UseSystemTheme INTEGER NOT NULL DEFAULT 1,
    ForceDarkPages INTEGER NOT NULL DEFAULT 0,
    ToolbarLayout INTEGER NOT NULL DEFAULT 0,   -- 0=Compact, 1=Separate
    ShowFavoritesBar INTEGER NOT NULL DEFAULT 0,
    SidebarWidth REAL NOT NULL DEFAULT 280,
    CompactTabs INTEGER NOT NULL DEFAULT 1,
    
    -- Search
    DefaultSearchEngine TEXT NOT NULL DEFAULT 'DuckDuckGo',
    SearchSuggestionsEnabled INTEGER NOT NULL DEFAULT 1,
    
    -- Behavior
    AutoSuspendTabs INTEGER NOT NULL DEFAULT 1,
    TabSuspendTimeoutMinutes INTEGER NOT NULL DEFAULT 15,
    WarnBeforeClosingMultipleTabs INTEGER NOT NULL DEFAULT 1,
    OpenLinksInBackground INTEGER NOT NULL DEFAULT 0,
    
    -- Privacy
    BlockTrackers INTEGER NOT NULL DEFAULT 1,
    BlockAds INTEGER NOT NULL DEFAULT 0,
    TrackerListUrl TEXT NOT NULL DEFAULT 'https://easylist.to/easylist/easylist.txt',
    SendDoNotTrack INTEGER NOT NULL DEFAULT 1,
    HttpsOnlyMode INTEGER NOT NULL DEFAULT 0,
    
    -- Advanced
    EnableExtensions INTEGER NOT NULL DEFAULT 0,
    EnableDeveloperTools INTEGER NOT NULL DEFAULT 1,
    DownloadPath TEXT NOT NULL DEFAULT '',
    AskWhereToSaveDownloads INTEGER NOT NULL DEFAULT 0,
    
    -- Motion
    ReducedMotion INTEGER NOT NULL DEFAULT 0,
    GlobalMotionSpeed REAL NOT NULL DEFAULT 1.0,
    ShowTabAudioIndicator INTEGER NOT NULL DEFAULT 1,
    ShowTabCloseButtonOnHover INTEGER NOT NULL DEFAULT 1
);

-- Ensure single row exists
INSERT OR IGNORE INTO Settings (Id) VALUES (1);
```

### ContentBlockerRules
```sql
CREATE TABLE ContentBlockerRules (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Rule TEXT NOT NULL,           -- Raw rule (EasyList format)
    IsEnabled INTEGER NOT NULL DEFAULT 1,
    Type INTEGER NOT NULL DEFAULT 0,  -- 0=Block, 1=Allow, 2=Hide, 3=Cookie
    Domain TEXT,                  -- Extracted domain if applicable
    ListSource TEXT NOT NULL,     -- URL of source list
    AddedAt TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE INDEX IX_ContentBlockerRules_Domain ON ContentBlockerRules(Domain);
CREATE INDEX IX_ContentBlockerRules_Enabled ON ContentBlockerRules(IsEnabled);
```

### Migrations
```sql
CREATE TABLE Migrations (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Version INTEGER NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    AppliedAt TEXT NOT NULL DEFAULT (datetime('now')),
    Checksum TEXT NOT NULL  -- SHA256 of migration SQL
);

CREATE INDEX IX_Migrations_Version ON Migrations(Version);
```

---

## Migration System

### Migration Format
```csharp
public sealed record Migration(
    int Version,
    string Name,
    string UpSql,
    string DownSql  // Optional, for rollback
);
```

### Applied Migrations (v1.0)

| Version | Name | Description |
|---------|------|-------------|
| 1 | InitialSchema | All tables above |
| 2 | AddReadingListOffline | OfflinePath, PreviewImage, WordCount |
| 3 | AddContentBlockerRules | Rules table + indexes |
| 4 | AddSiteSettingsZoom | ZoomLevel column |
| 5 | AddTabNavigationHistory | JSON column for back/forward |
| 6 | AddFaviconExpiresAt | Cache expiration |
| 7 | AddDownloadEtagResume | Etag, CanResume columns |
| 8 | AddMigrationTable | This table itself |

### Running Migrations
```csharp
// On startup, in SettingsService.InitializeDatabaseAsync()
var currentVersion = await GetCurrentVersionAsync();
var pending = _allMigrations.Where(m => m.Version > currentVersion).OrderBy(m => m.Version);

foreach (var migration in pending)
{
    using var transaction = connection.BeginTransaction();
    try
    {
        await connection.ExecuteAsync(migration.UpSql);
        await RecordMigrationAsync(migration);
        transaction.Commit();
    }
    catch
    {
        transaction.Rollback();
        throw;
    }
}
```

---

## Transactions & Concurrency

### WAL Mode
```sql
PRAGMA journal_mode = WAL;
PRAGMA synchronous = NORMAL;
PRAGMA busy_timeout = 5000;
PRAGMA temp_store = MEMORY;
PRAGMA cache_size = -32768;  -- 32MB cache
```

### Transaction Patterns
```csharp
// Read: Shared lock (WAL allows concurrent reads)
using var cmd = connection.CreateCommand();
cmd.CommandText = "SELECT * FROM History WHERE ProfileId = @id";
await using var reader = await cmd.ExecuteReaderAsync();

// Write: Exclusive lock (serialized)
await using var transaction = connection.BeginTransaction();
try
{
    await cmd1.ExecuteNonQueryAsync();
    await cmd2.ExecuteNonQueryAsync();
    transaction.Commit();
}
catch
{
    transaction.Rollback();
    throw;
}
```

### Background Operations
- History/Bookmark writes: Fire-and-forget via `Task.Run`
- Download progress: Batched updates (every 10% or 500ms)
- Favicon fetches: Background, cached
- Content blocker updates: Daily, background thread

---

## Backup & Restore

### Automatic Backup
```csharp
// Daily at 3 AM, or on clean shutdown
var backupPath = Path.Combine(backupDir, $"compass_{DateTime.UtcNow:yyyyMMdd_HHmmss}.db");
File.Copy(dbPath, backupPath, true);
// Keep last 7 backups
```

### User Export
```sql
-- Export all user data as JSON
-- Includes: Profiles, TabGroups, Tabs, History, Bookmarks, ReadingList, Settings
-- Excludes: Favicons (regenerated), Downloads (files on disk), Migrations
```

### Restore
```csharp
// 1. Close all connections
// 2. Replace compass.db with backup
// 3. Reopen connections
// 4. Run migrations (idempotent)
// 5. Restart UI services
```

---

## Data Integrity

### Constraints
- Foreign keys with `ON DELETE CASCADE/SET NULL`
- Unique constraints on singleton tables
- Check constraints (e.g., `Settings.Id = 1`)
- NOT NULL on required columns

### Validation
```csharp
// Before INSERT/UPDATE
if (string.IsNullOrWhiteSpace(bookmark.Url) || !Uri.IsWellFormedUriString(bookmark.Url, UriKind.Absolute))
    throw new ArgumentException("Invalid URL");

if (bookmark.Title.Length > 200)
    bookmark.Title = bookmark.Title[..200];
```

### Corruption Recovery
```csharp
// On SQLiteException (corruption)
try
{
    await connection.ExecuteAsync("PRAGMA integrity_check");
}
catch
{
    // 1. Attempt recovery from latest .bak
    // 2. If failed, create fresh DB, import from export
    // 3. Never silently discard user data
}
```

---

## Performance Indexes

| Table | Index | Purpose |
|-------|-------|---------|
| History | `(ProfileId, VisitTime DESC)` | Recent history, pagination |
| History | `Url` | Duplicate detection |
| History_FTS | FTS5 | Full-text search |
| Tabs | `(ProfileId, GroupId, Index)` | Tab strip ordering |
| Tabs | `LastAccessedAt DESC` | MRU for session restore |
| Bookmarks | `(FolderId, Index)` | Folder children ordering |
| BookmarkFolders | `(ProfileId, ParentId)` | Tree traversal |
| Downloads | `(ProfileId, StartTime DESC)` | Recent downloads |
| Downloads | `State` | Active downloads filter |
| SiteSettings | `(ProfileId, Origin)` | Per-site lookup |
| Favicons | `Domain` | Domain-based lookup |
| Favicons | `ExpiresAt` | Cleanup expired |
| ContentBlockerRules | `Domain` | Fast matching |
| ContentBlockerRules | `IsEnabled` | Active rules only |

---

## Estimated Storage

| Data Type | Per Item | 10k Items | Notes |
|-----------|----------|-----------|-------|
| History Entry | ~500 bytes | ~5 MB | +FTS index ~2x |
| Bookmark | ~400 bytes | ~4 MB | |
| Bookmark Folder | ~200 bytes | ~0.2 MB | |
| Tab | ~1 KB | ~10 MB | +Favicon ~2 KB |
| Tab Group | ~300 bytes | ~0.03 MB | |
| Reading List | ~800 bytes | ~8 MB | +Preview image ~20 KB |
| Download | ~600 bytes | ~6 MB | |
| Site Settings | ~400 bytes | ~4 MB | |
| Favicon | ~2 KB | ~20 MB | 10k domains |
| Content Blocker | ~100 bytes | ~5 MB | 50k rules |
| **Total** | | **~65 MB** | Typical user |

---

## Privacy Considerations

- **No Telemetry**: Database never leaves device
- **Encryption**: Optional SQLCipher (future), currently plaintext
- **Deletion**: `DELETE` removes immediately (WAL checkpoint)
- **Export**: User-controlled, includes all personal data
- **Import**: Validates, sanitizes, no code execution