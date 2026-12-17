# Compass Architecture

## Overview

Compass is a native Windows 11 browser built on **WinUI 3** + **WebView2** (Chromium), written in **C# 14 / .NET 10**. It follows **MVVM** with **Dependency Injection**, separating the native chrome from web content.

```
┌─────────────────────────────────────────────────────────────┐
│                    Compass Application                       │
├─────────────────────────────────────────────────────────────┤
│  Presentation Layer (WinUI 3 / XAML)                        │
│  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌────────────────┐  │
│  │ Window   │ │ Toolbar  │ │ Sidebar  │ │ Tab Strip      │  │
│  │ Chrome   │ │ Smart    │ │ Sections │ │ Tab Content    │  │
│  │          │ │ Search   │ │          │ │ Host           │  │
│  └──────────┘ └──────────┘ └──────────┘ └────────────────┘  │
├─────────────────────────────────────────────────────────────┤
│  ViewModel Layer (CommunityToolkit.Mvvm)                    │
│  ┌──────────────┐ ┌──────────────┐ ┌────────────────────┐   │
│  │ MainVM       │ │ ToolbarVM    │ │ SidebarVM          │   │
│  │ TabStripVM   │ │ SmartSearchVM│ │ StartPageVM        │   │
│  │ TabOverviewVM│ │ SettingsVM   │ │ ...                │   │
│  └──────────────┘ └──────────────┘ └────────────────────┘   │
├─────────────────────────────────────────────────────────────┤
│  Service Layer (Interfaces + Implementations)               │
│  ┌──────────────┐ ┌──────────────┐ ┌────────────────────┐   │
│  │ ITabManager  │ │ IProfileMgr  │ │ ISettingsService   │   │
│  │ IHistorySvc  │ │ IBookmarkSvc │ │ IDownloadService   │   │
│  │ IContentBlkr │ │ IFaviconSvc  │ │ IMotionService     │   │
│  │ IWindowMgr   │ │ IBrowserSvc  │ │ INotificationSvc   │   │
│  └──────────────┘ └──────────────┘ └────────────────────┘   │
├─────────────────────────────────────────────────────────────┤
│  Data Layer (SQLite + Microsoft.Data.Sqlite)                │
│  ┌────────────────────────────────────────────────────────┐  │
│  │ compass.db (WAL mode, migrations, transactions)        │  │
│  └────────────────────────────────────────────────────────┘  │
├─────────────────────────────────────────────────────────────┤
│  Engine Layer (WebView2)                                    │
│  ┌────────────────────────────────────────────────────────┐  │
│  │ CoreWebView2Environment (per profile)                  │  │
│  │ CoreWebView2Controller (per tab)                       │  │
│  │ CoreWebView2 (per tab)                                 │  │
│  └────────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

---

## Project Structure

```
Compass/
├── src/
│   ├── Compass.csproj
│   ├── Program.cs                 # App entry, DI setup
│   ├── App.xaml / App.xaml.cs     # Resources, startup
│   ├── MainWindow.xaml / .cs      # Shell window
│   │
│   ├── Core/                      # Interfaces, base classes
│   │   ├── IBrowserService.cs
│   │   └── ...
│   │
│   ├── Models/                    # Data models (ObservableObject)
│   │   └── BrowserModels.cs
│   │
│   ├── Services/                  # Business logic implementations
│   │   ├── SettingsService.cs
│   │   ├── TabManager.cs
│   │   ├── ProfileManager.cs
│   │   ├── HistoryService.cs
│   │   ├── BookmarkService.cs
│   │   ├── DownloadService.cs
│   │   ├── ContentBlockerService.cs
│   │   ├── FaviconService.cs
│   │   ├── WindowManager.cs
│   │   └── NotificationService.cs
│   │
│   ├── ViewModels/                # MVVM ViewModels
│   │   ├── MainViewModel.cs
│   │   ├── ToolbarViewModel.cs
│   │   ├── SidebarViewModel.cs
│   │   ├── TabStripViewModel.cs
│   │   ├── SmartSearchViewModel.cs
│   │   ├── StartPageViewModel.cs
│   │   ├── TabOverviewViewModel.cs
│   │   └── SettingsViewModel.cs
│   │
│   ├── Views/                     # XAML Views
│   │   ├── MainWindow.xaml
│   │   └── Pages/                 # Internal pages (compass: URLs)
│   │       ├── StartPage.xaml
│   │       ├── SettingsPage.xaml
│   │       ├── HistoryPage.xaml
│   │       ├── BookmarksPage.xaml
│   │       ├── ReadingListPage.xaml
│   │       ├── DownloadsPage.xaml
│   │       └── PrivacyReportPage.xaml
│   │
│   ├── Controls/                  # Reusable UI Controls
│   │   ├── UnifiedToolbar.xaml
│   │   ├── Sidebar.xaml
│   │   ├── TabContentHost.xaml
│   │   ├── TabOverviewOverlay.xaml
│   │   ├── ToastContainer.xaml
│   │   ├── DownloadPopover.xaml
│   │   └── ContextMenuHost.xaml
│   │
│   ├── Converters/                # XAML Value Converters
│   │   └── Converters.cs
│   │
│   ├── Styles/                    # Resource Dictionaries
│   │   ├── Colors.xaml
│   │   ├── Brushes.xaml
│   │   ├── Typography.xaml
│   │   ├── Controls.xaml
│   │   ├── Animations.xaml
│   │   └── ThemeResources.xaml
│   │
│   ├── Motion/                    # Shared Motion Engine
│   │   └── MotionService.cs
│   │
│   └── InternalPages/             # Embedded HTML/CSS/JS for internal pages
│       ├── start.html
│       ├── settings.html
│       └── ...
│
├── docs/                          # Documentation
│   ├── REFERENCE_AUDIT.md
│   ├── DESIGN_SYSTEM.md
│   ├── FEATURE_MATRIX.md
│   ├── ARCHITECTURE.md
│   ├── DATABASE_SCHEMA.md
│   ├── SECURITY_MODEL.md
│   ├── MOTION_SPEC.md
│   ├── TESTING_PLAN.md
│   └── DEVELOPMENT_ROADMAP.md
│
├── tests/                         # Test Projects
│   ├── Compass.UnitTests/
│   ├── Compass.IntegrationTests/
│   └── Compass.UITests/
│
├── assets/                        # Icons, images
│   └── ...
│
└── scripts/                       # Build scripts
    ├── build.ps1
    ├── publish.ps1
    └── run-tests.ps1
```

---

## Key Architectural Decisions

### 1. One WebView2 per Tab
- **Rationale**: Isolation, suspension, crash recovery
- **Implementation**: `TabContentHost` manages `Dictionary<Tab, WebView2>`
- **Memory**: Background tabs suspended via `CoreWebView2Controller.TrySuspend()`

### 2. Shared WebView2 Environment per Profile
- **Rationale**: Cookie/storage isolation, performance
- **Implementation**: `ProfileManager` creates `CoreWebView2Environment` per profile
- **Private Mode**: Separate environment with `InPrivate` flag

### 3. Virtual Host for Internal Pages
- **Scheme**: `compass:` (e.g., `compass:start`, `compass:settings`)
- **Implementation**: `CoreWebView2.SetVirtualHostNameToFolderMapping`
- **Security**: Strict CSP, no filesystem access, no web content navigation

### 4. SQLite with WAL Mode
- **Location**: `%LocalAppData%\Compass\compass.db`
- **Migrations**: Versioned, idempotent, run on startup
- **Backup**: Periodic `.bak` files, export/restore UI

### 5. MVVM with CommunityToolkit.Mvvm
- **Source Generators**: `[ObservableProperty]`, `[RelayCommand]`
- **DI**: `Microsoft.Extensions.DependencyInjection`
- **Navigation**: Frame-based for internal pages, WebView2 for web

### 6. Motion Engine (Shared)
- **Single Ticker**: `DispatcherTimer` at 60fps, stops when idle
- **Spring Physics**: Stiffness/Damping/Mass, configurable presets
- **FLIP**: First/Last/Invert/Play for layout transitions
- **Reduced Motion**: Global flag, OS setting + app override

---

## Data Flow

### Tab Navigation
```
User Action (address bar, link click, bookmark)
    → SmartSearchViewModel.SubmitQuery()
    → TabManager.ActiveTab.Navigate(url)
    → TabContentHost.WebView2.CoreWebView2.Navigate(url)
    → NavigationStarting → Tab.IsLoading = true
    → NavigationCompleted → Tab.IsLoading = false, update title/URL
    → HistoryService.AddVisitAsync()
    → FaviconService.GetFaviconAsync()
```

### Tab Creation
```
User: Ctrl+T / New Tab Button / Tab Overview click
    → MainViewModel.NewTabCommand
    → TabManager.CreateTab("compass:start")
    → TabAdded event → TabStripViewModel.AddTab()
    → TabContentHost creates WebView2 (lazy)
    → Tab activated → SwitchToTab() shows WebView2
```

### Settings Change
```
UI: ToggleSwitch / ComboBox / Slider
    → SettingsViewModel property setter
    → SettingsService.SetSetting()
    → SQLite UPDATE + cache update
    → SettingChanged event
    → Subscribers react (Theme, Motion, ContentBlocker, etc.)
```

### Download
```
WebView2.DownloadStarting event
    → DownloadService.StartDownloadAsync()
    → SQLite INSERT (Pending)
    → Register CoreWebView2DownloadOperation
    → StateChanged events → Progress UI
    → Completed → SQLite UPDATE, move to Recent
    → Toast notification
```

---

## Security Boundaries

```
┌────────────────────────────────────────────────────────────┐
│                    Native Process (Compass.exe)             │
│  ┌─────────────┐  ┌─────────────┐  ┌────────────────────┐  │
│  │ UI Thread   │  │ Services    │  │ SQLite             │  │
│  │ (WinUI 3)   │  │ (C#)        │  │ (Local DB)         │  │
│  └──────┬──────┘  └──────┬──────┘  └────────────────────┘  │
│         │                │                                    │
│         │ WebView2 IPC   │                                    │
│         ▼                ▼                                    │
│  ┌────────────────────────────────────────────────────────┐  │
│  │            WebView2 Renderer Processes (Chromium)       │  │
│  │  ┌─────────┐ ┌─────────┐ ┌─────────┐ ┌─────────────┐   │  │
│  │  │ Tab 1   │ │ Tab 2   │ │ Tab 3   │ │ Internal    │   │  │
│  │  │ (Web)   │ │ (Web)   │ │ (Private)│ │ Pages       │   │  │
│  │  └─────────┘ └─────────┘ └─────────┘ └─────────────┘   │  │
│  │  • Site Isolation  • Sandbox  • Same-Origin Policy     │  │
│  └────────────────────────────────────────────────────────┘  │
└────────────────────────────────────────────────────────────┘
```

### Bridge: Native ↔ Web Content
- **Internal Pages Only**: `compass:` scheme, served from virtual host
- **Message Channel**: `CoreWebView2.WebMessageReceived` + `PostWebMessageAsJson`
- **Allow-list**: Only predefined message types (`{ type: "action", payload: {} }`)
- **Origin Check**: Messages only from `compass:` origins
- **Rate Limit**: Max 100 messages/second per tab

---

## Startup Sequence

```csharp
// Program.cs
1. Application.Start() → App constructor
2. App.OnLaunched()
   a. Host.CreateDefaultBuilder().Build()
   b. Services = Host.Services
   c. MainWindow = Services.GetRequiredService<MainWindow>()
   d. MainWindow.Activate()
3. MainWindow.InitializeWindow()
   a. Get AppWindow, OverlappedPresenter
   b. ExtendsContentIntoTitleBar = true
   c. SystemBackdrop = MicaBackdrop
4. MainWindow.InitializeViewModel()
   a. ViewModel.Initialize(window, tabHost, sidebar, toolbar)
   b. ViewModel creates initial tab if empty
5. TabManager.CreateTab("compass:start")
   a. TabContentHost creates WebView2 (async)
   b. WebView2.Navigate("compass:start")
6. StartPage loads → StartPageViewModel.LoadAsync()
   a. Load favorites, reading list, privacy report
7. App ready → Startup overlay fades (if any)
```

---

## Shutdown Sequence

```csharp
1. Window.Closed / App.Exit
2. MainViewModel.Shutdown()
   a. TabManager: Save session (all tabs → SQLite)
   b. Services: Dispose WebView2 controllers
   c. MotionService: StopAllAnimations()
   d. SettingsService: Flush cache
3. Host.StopAsync() → Dispose DI container
4. Process exit
```

---

## Performance Considerations

| Area | Strategy |
|------|----------|
| **Cold Start** | Lazy WebView2 init, minimal UI first frame |
| **Tab Switch** | Keep WebView2 alive, just swap visual parent |
| **Background Tabs** | `TrySuspend()` after configurable timeout |
| **History/Bookmarks** | Virtualized ListView, FTS5 search |
| **Favicons** | Memory + SQLite cache, 30-day TTL |
| **Thumbnails** | Capture on tab switch/hide, not continuous |
| **Motion** | Single ticker, stops when no springs active |
| **SQLite** | WAL mode, background thread, connection pooling |

---

## Testing Architecture

```
tests/
├── Compass.UnitTests/           # xUnit, pure C# logic
│   ├── Services/                # Settings, TabManager, ProfileManager
│   ├── Models/                  # Validation, serialization
│   └── Motion/                  # Spring, easing, FLIP math
│
├── Compass.IntegrationTests/    # xUnit, with WebView2 + SQLite
│   ├── Database/                # Migrations, queries, transactions
│   ├── WebView2/                # Navigation, downloads, permissions
│   └── Services/                # Full service workflows
│
└── Compass.UITests/             # WinAppDriver / Appium
    ├── Startup/                 # Cold start, overlay, retry
    ├── Navigation/              # Back/forward, tabs, URLs
    ├── UI/                      # Toolbar, sidebar, tabs, modals
    ├── Motion/                  # Animation completion, reduced motion
    └── Accessibility/           # Narrator, high contrast, keyboard
```

---

## Build & Deployment

### Build Commands
```powershell
# Debug build
dotnet build -c Debug

# Release build (self-contained)
dotnet publish -c Release -r win10-x64 --self-contained true -o ./publish

# MSIX Package
dotnet publish -c Release -r win10-x64 /p:PackageType=Msix /p:AppxPackageSigningEnabled=false

# Portable ZIP
Compress-Archive -Path ./publish/* -DestinationPath Compass-portable.zip
```

### CI Pipeline (GitHub Actions)
```yaml
- Build: dotnet build
- Test: dotnet test (unit + integration)
- UI Test: WinAppDriver on windows-latest
- Package: dotnet publish (self-contained + MSIX)
- Artifacts: portable.zip, .msixbundle, symbols
```

---

## Future Architecture Considerations

| Area | Current | Future |
|------|---------|--------|
| **Extensions** | WebView2 limited | MV3 polyfill + native host |
| **Sync** | None | Encrypted local-first, optional cloud |
| **ARM64** | x64 only | `dotnet publish -r win10-arm64` |
| **PWA** | Not installed | WebApp manifest → Start Menu |
| **AI** | None | Local LLM for summaries, privacy |