# Testing Plan

## Test Strategy

Compass follows a **pyramid testing strategy** with emphasis on automated testing at all levels:

```
                    ┌─────────────┐
                    │   Manual    │  ← Exploratory, visual, a11y, perf
                    │  Exploratory│
                   ┌┴─────────────┴┐
                  ┌┴───────────────┴┐
                 ┌┴─────────────────┴┐
                ┌┴───────────────────┴┐
               ┌┴─────────────────────┴┐
              ┌┴───────────────────────┴┐
             ┌┴─────────────────────────┴┐
            ┌┴───────────────────────────┴┐
           ┌┴─────────────────────────────┴┐
          ┌┴───────────────────────────────┴┐
         ┌┴─────────────────────────────────┴┐
        ┌┴───────────────────────────────────┴┐
       ┌┴─────────────────────────────────────┴┐
      ┌┴───────────────────────────────────────┴┐
     ┌┴─────────────────────────────────────────┴┐
    ┌┴───────────────────────────────────────────┴┐
   ┌┴─────────────────────────────────────────────┴┐
  ┌┴───────────────────────────────────────────────┴┐
 ┌┴─────────────────────────────────────────────────┴┐
┌┴───────────────────────────────────────────────────┴┐
│ Unit → Integration → UI → Performance → Security   │
└─────────────────────────────────────────────────────┘
```

---

## 1. Unit Tests (xUnit)

### Coverage Targets
- **Services**: 90%+ (Settings, TabManager, ProfileManager, History, Bookmarks, Downloads, ContentBlocker, Favicon)
- **ViewModels**: 80%+ (commands, state transitions, property changes)
- **Motion**: 95%+ (spring physics, easing, FLIP, stagger math)
- **Converters**: 100% (all value converters)
- **Models**: 100% (validation, serialization)

### Test Organization
```
Compass.UnitTests/
├── Services/
│   ├── SettingsServiceTests.cs
│   ├── TabManagerTests.cs
│   ├── ProfileManagerTests.cs
│   ├── HistoryServiceTests.cs
│   ├── BookmarkServiceTests.cs
│   ├── DownloadServiceTests.cs
│   ├── ContentBlockerServiceTests.cs
│   └── FaviconServiceTests.cs
├── ViewModels/
│   ├── MainViewModelTests.cs
│   ├── ToolbarViewModelTests.cs
│   ├── SidebarViewModelTests.cs
│   ├── TabStripViewModelTests.cs
│   ├── SmartSearchViewModelTests.cs
│   ├── StartPageViewModelTests.cs
│   ├── TabOverviewViewModelTests.cs
│   └── SettingsViewModelTests.cs
├── Motion/
│   ├── SpringAnimationTests.cs
│   ├── EasingAnimationTests.cs
│   ├── FlipAnimationTests.cs
│   └── StaggeredAnimationTests.cs
├── Models/
│   └── BrowserModelTests.cs
└── Converters/
    └── ConverterTests.cs
```

### Key Test Scenarios

#### TabManager
- [ ] CreateTab adds to collection, fires TabAdded
- [ ] CloseTab removes, fires TabRemoved, activates neighbor
- [ ] ActivateTab updates IsActive, fires ActiveTabChanged
- [ ] MoveTab reorders within group
- [ ] PinTab moves to pinned area, updates indices
- [ ] SuspendBackgroundTabs respects pinned/audio/private
- [ ] ReopenClosedTab restores from _recentlyClosed

#### SettingsService
- [ ] GetSetting returns default when not set
- [ ] SetSetting updates cache, fires SettingChanged, persists
- [ ] Theme change updates SystemBackdrop
- [ ] SidebarWidth persists and clamps
- [ ] Migration runs on version change

#### HistoryService
- [ ] AddVisitAsync increments VisitCount for existing URL
- [ ] SearchHistoryAsync uses FTS5, returns ranked results
- [ ] DeleteHistoryAsync with date range
- [ ] ClearAllHistoryAsync removes all for profile

#### MotionService
- [ ] SpringAnimation settles at target within tolerance
- [ ] SpringAnimation respects stiffness/damping/mass
- [ ] GlobalSpeedMultiplier scales duration
- [ ] ReducedMotion uses fade durations
- [ ] Ticker stops when no active springs

---

## 2. Integration Tests (xUnit + WebView2 + SQLite)

### Test Infrastructure
- **Test Database**: `:memory:` or temp file per test
- **WebView2**: Headless `CoreWebView2Environment` in test mode
- **Test Web Server**: `Microsoft.AspNetCore.TestHost` for local fixtures
- **Fixtures**: Slow load, redirects, popups, downloads, auth, cert errors, media, large page

```
Compass.IntegrationTests/
├── Database/
│   ├── MigrationTests.cs
│   ├── TransactionTests.cs
│   ├── WALModeTests.cs
│   └── BackupRestoreTests.cs
├── WebView2/
│   ├── NavigationTests.cs
│   ├── DownloadTests.cs
│   ├── PermissionTests.cs
│   ├── FindOnPageTests.cs
│   └── PrintTests.cs
├── Services/
│   ├── TabManagerIntegrationTests.cs
│   ├── ProfileManagerIntegrationTests.cs
│   ├── ContentBlockerIntegrationTests.cs
│   └── FaviconIntegrationTests.cs
└── InternalPages/
    ├── StartPageTests.cs
    ├── SettingsPageTests.cs
    └── ReaderModeTests.cs
```

### Key Test Scenarios

#### Navigation
- [ ] Navigate to HTTP → HTTPS upgrade (if enabled)
- [ ] Navigate to `compass:start` → loads StartPage
- [ ] Back/Forward/Reload/Stop commands
- [ ] NavigationStarting → IsLoading=true, progress updates
- [ ] NavigationCompleted → IsLoading=false, title/URL updated
- [ ] Certificate error → shows error page, proceed option
- [ ] Redirect chain → history entries correct

#### Downloads
- [ ] DownloadStarting → DownloadService creates item
- [ ] Progress events → ReceivedBytes updates
- [ ] Completed → State=Completed, file exists, MOTW applied
- [ ] Cancelled → State=Cancelled, partial file cleaned
- [ ] Dangerous file → warning toast, user confirmation

#### Permissions
- [ ] Camera request → prompt shown, Allow/Block/Ask
- [ ] Geolocation → uses site settings
- [ ] Notifications → prompt, persistence
- [ ] Popups → blocked by default, allow per-site

#### Content Blocker
- [ ] EasyList rules loaded on startup
- [ ] WebResourceResponseReceived cancels matching requests
- [ ] Privacy Report counts match blocked requests
- [ ] Per-site toggle respects SiteSettings

---

## 3. UI Tests (WinAppDriver / Appium)

### Test Infrastructure
- **Driver**: WinAppDriver (Windows Application Driver)
- **Framework**: xUnit + Selenium.WebDriver
- **Selectors**: `AutomationId`, `Name`, XPath
- **Parallel**: Max 2 concurrent (WebView2 limitation)

```
Compass.UITests/
├── Startup/
│   ├── ColdStartTests.cs
│   ├── StartupOverlayTests.cs
│   ├── RetryOnErrorTests.cs
│   └── SessionRestoreTests.cs
├── Navigation/
│   ├── BackForwardTests.cs
│   ├── TabTests.cs
│   ├── TabGroupTests.cs
│   ├── PrivateWindowTests.cs
│   └── SessionRestoreTests.cs
├── UI/
│   ├── ToolbarTests.cs
│   ├── SidebarTests.cs
│   ├── TabStripTests.cs
│   ├── SmartSearchTests.cs
│   ├── TabOverviewTests.cs
│   ├── SettingsTests.cs
│   ├── StartPageTests.cs
│   └── ContextMenuTests.cs
├── Motion/
│   ├── AnimationCompletionTests.cs
│   ├── ReducedMotionTests.cs
│   └── GestureTests.cs
├── Accessibility/
│   ├── NarratorTests.cs
│   ├── HighContrastTests.cs
│   ├── KeyboardNavigationTests.cs
│   └── FocusManagementTests.cs
└── Functional/
    ├── BookmarkTests.cs
    ├── HistoryTests.cs
    ├── ReadingListTests.cs
    ├── DownloadTests.cs
    ├── FindOnPageTests.cs
    ├── PrintTests.cs
    └── DeveloperToolsTests.cs
```

### Key Test Scenarios

#### Startup
- [ ] Cold start: Window appears < 2s, interactive < 3s
- [ ] Startup overlay shows, fades on ready
- [ ] Script error → error screen, "Try Again" reloads
- [ ] CSS missing → error screen
- [ ] No WebView2 runtime → clear warning
- [ ] Session restore: tabs, positions, active tab

#### Tab Management
- [ ] Ctrl+T creates new tab at end
- [ ] Ctrl+W closes tab, activates left
- [ ] Ctrl+Shift+T reopens closed tab
- [ ] Drag reorder: visual feedback, drop commits
- [ ] Tear off: drag out → new window
- [ ] Pin tab: moves left, favicon only
- [ ] Audio indicator: appears on playing tab
- [ ] Tab Overview: grid opens, search filters, click activates

#### Smart Search
- [ ] Focus → shows full URL
- [ ] Blur → shows domain
- [ ] Type → suggestions appear (history, bookmarks, tabs, search)
- [ ] Arrow keys navigate suggestions
- [ ] Enter navigates
- [ ] Security indicator: lock (HTTPS), warning (HTTP)
- [ ] Reader button appears on article

#### Motion Verification
- [ ] Theme toggle: circular wipe from button
- [ ] Tab close: scale X collapse, neighbors reflow
- [ ] Sidebar toggle: width animate, content reflow
- [ ] Toggle switch: knob squash, track color morph
- [ ] Toast: slide in from right, stack
- [ ] Reduced motion: all spatial → fade, features work

#### Accessibility
- [ ] Tab order: logical, no traps
- [ ] Focus visible: 2px ring, ring glide
- [ ] Narrator: reads toolbar buttons, tab titles, suggestions
- [ ] High contrast: borders, focus 3px
- [ ] Keyboard shortcuts: all documented work
- [ ] Live regions: toasts announced, search results count

---

## 4. Performance Tests

### Benchmarks (Run on CI + Local)

| Metric | Target | Measurement |
|--------|--------|-------------|
| **Cold Start** | < 2.5s | Process start → `silkos-desktop-ready` equivalent |
| **New Tab** | < 150ms | Ctrl+T → tab interactive |
| **Tab Switch** | < 50ms | Click tab → content visible |
| **Memory/Tab (active)** | < 150MB | `Process.GetProcessMemoryInfo` |
| **Memory/Tab (suspended)** | < 30MB | After `TrySuspend()` |
| **Smart Search Latency** | < 16ms/keystroke | Input → suggestions render |
| **Animation FPS** | 60fps | `CompositionTarget.Rendering` |
| **Idle CPU** | < 1% | No animations, no tabs loading |

### Test Scripts
```powershell
# scripts/perf.ps1
param($Iterations = 10)

# Cold start
Measure-Command { dotnet run --no-build } | Select Average

# New tab
$sw = [Diagnostics.Stopwatch]::StartNew()
for ($i=0; $i -lt $Iterations; $i++) { SendKeys("^t") }
$sw.Stop()
$sw.ElapsedMilliseconds / $Iterations

# Tab switch
# Requires 10 tabs open
```

### Memory Profiling
```csharp
// In tests
var process = Process.GetCurrentProcess();
var before = process.WorkingSet64;
// ... operation ...
var after = process.WorkingSet64;
Assert.True(after - before < 50_000_000); // < 50MB growth
```

---

## 5. Security Tests

### Automated
```
Compass.SecurityTests/
├── BridgeTests.cs           # Malformed JSON, wrong origin, rate limit
├── DownloadTests.cs         # MOTW, SmartScreen, auto-execute
├── CertificateTests.cs      # Expired, self-signed, wrong host
├── PermissionTests.cs       # Prompt spoofing, auto-allow
├── SQLInjectionTests.cs     # Bookmark title, URL, search
├── XSSTests.cs              # Internal pages CSP
└── ProtocolHandlerTests.cs  # mailto, custom schemes
```

### Manual
- [ ] EICAR test file download → SmartScreen warning
- [ ] Certificate error pages → proceed logs warning
- [ ] Lookalike domain → warning toast
- [ ] External protocol → confirmation dialog
- [ ] SQL injection in bookmark title → sanitized
- [ ] XSS in Start Page search → CSP blocks

---

## 6. Visual Regression Tests

### Tooling
- **Tool**: Playwright + pixelmatch or custom WinUI screenshot comparison
- **Baseline**: Safari reference screenshots (from audit)
- **Tolerance**: 0.1% pixel difference

### Viewports
| Size | Scale | Theme |
|------|-------|-------|
| 1280×720 | 100% | Light |
| 1280×720 | 100% | Dark |
| 1600×900 | 100% | Light |
| 1600×900 | 125% | Dark |
| 1920×1080 | 100% | Light |
| 1920×1080 | 150% | Dark |
| 2256×1504 | 100% | Light |
| 2256×1504 | 150% | Dark |

### Pages to Capture
- [ ] Main window (empty, with tabs, with sidebar)
- [ ] Start Page
- [ ] Settings (each section)
- [ ] Tab Overview (empty, with tabs, with groups)
- [ ] History / Bookmarks / Reading List / Downloads
- [ ] Reader Mode (light/dark/sepia)
- [ ] Privacy Report
- [ ] Toasts (info, success, warning, error, undo)
- [ ] Context menus (tab, bookmark, link, page)
- [ ] Popovers (downloads, page settings, share)
- [ ] Modals (settings dialog, confirmations)
- [ ] Error pages (cert, network, crash)
- [ ] Private window styling

---

## 7. Interaction Failure Scenarios (Must Not Break UI)

Per the AGENTS.md requirements, these scenarios must be tested and handled gracefully:

| Scenario | Expected Behavior |
|----------|-------------------|
| Rapid toggle spam | No duplicate animations, final state correct |
| Hold to Confirm released halfway | Progress ring drains, action cancelled |
| Pointer leaves Magnetic Button | Attraction stops, button returns to rest |
| Fast tab switching during glide | No orphan animations, correct tab shown |
| Network response during skeleton | Skeleton → content cross-fade |
| Responses arriving out of order | Last request wins, no flicker |
| Download failing midway | Progress → error state, retry button |
| Closing menu mid-animation | Menu fades out, trigger restored |
| Window resize during Search Expand | Search adapts width, no layout break |
| Drag dropped on invalid target | Item returns to origin (spring back) |
| Dismissing toast while others enter | Stack reflows smoothly |
| Deleting item while list updates | Correct item removed, no index mismatch |
| Rapid Liquid Heart toggling | No visual glitch, state matches |
| Changing theme mid-animation | Wipe restarts from new trigger |

---

## 8. Test Data Management

### Isolation
- **Unit Tests**: In-memory SQLite (`:memory:`), new instance per test
- **Integration Tests**: Temp file per test class, cleaned in `Dispose`
- **UI Tests**: `--self-test` flag → separate `%LocalAppData%\Compass_Test\`
- **Never Touch**: Real user data in `%LocalAppData%\Compass\`

### Fixtures
```
tests/fixtures/
├── slow-load.html          # 5s delay
├── redirect-chain.html     # 302 → 302 → 200
├── popup.html              # window.open
├── download.html           # <a download>
├── auth.html               # HTTP Basic Auth
├── cert-error.html         # Self-signed cert
├── media.html              # <video>, <audio>
├── large-page.html         # 10MB HTML
├── article.html            # Reader-mode compatible
├── lookalike-domain.html   # paypa1.com
└── malformed-json.json     # Bridge fuzzing
```

---

## 8. CI/CD Pipeline

```yaml
# .github/workflows/test.yml
jobs:
  unit-tests:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4
      - run: dotnet test Compass.UnitTests --configuration Release
      
  integration-tests:
    runs-on: windows-latest
    needs: unit-tests
    steps:
      - uses: actions/checkout@v4
      - run: dotnet test Compass.IntegrationTests --configuration Release
      
  ui-tests:
    runs-on: windows-latest
    needs: integration-tests
    steps:
      - uses: actions/checkout@v4
      - name: Install WinAppDriver
        run: choco install winappdriver
      - run: dotnet test Compass.UITests --configuration Release
      
  perf-tests:
    runs-on: windows-latest
    needs: ui-tests
    if: github.event_name == 'schedule' || github.event_name == 'workflow_dispatch'
    steps:
      - uses: actions/checkout@v4
      - run: ./scripts/perf.ps1
      - name: Upload results
        uses: actions/upload-artifact@v4
        with:
          name: perf-results
          path: perf-results.json
          
  security-tests:
    runs-on: windows-latest
    needs: unit-tests
    steps:
      - uses: actions/checkout@v4
      - run: dotnet test Compass.SecurityTests --configuration Release
      
  visual-regression:
    runs-on: windows-latest
    needs: ui-tests
    steps:
      - uses: actions/checkout@v4
      - name: Capture screenshots
        run: ./scripts/capture-screenshots.ps1
      - name: Compare with baseline
        run: ./scripts/compare-screenshots.ps1
      - name: Upload diffs
        uses: actions/upload-artifact@v4
        with:
          name: visual-diffs
          path: diffs/
```

---

## 9. Test Reporting

### Required Outputs
| Report | Format | Location |
|--------|--------|----------|
| Unit Test Results | TRX + HTML | `TestResults/unit/` |
| Integration Results | TRX + HTML | `TestResults/integration/` |
| UI Test Results | TRX + HTML + Screenshots | `TestResults/ui/` |
| Performance Numbers | JSON | `TestResults/perf/benchmarks.json` |
| Security Findings | SARIF | `TestResults/security/` |
| Visual Diffs | PNG + HTML report | `TestResults/visual/` |
| Coverage Report | Cobertura + HTML | `TestResults/coverage/` |

### Quality Gates
```yaml
# Minimum thresholds
code_coverage: 80%
unit_tests_pass: 100%
integration_tests_pass: 100%
ui_tests_pass: 95%  # Flaky allowance
perf_regression: < 10% slower than baseline
security_critical: 0
visual_regression: 0 unexpected diffs
```

---

## 10. Manual Testing Checklist (Per Release)

### Platforms
- [ ] Windows 11 22H2+ (100%, 125%, 150% scaling)
- [ ] Touchscreen laptop (13-14")
- [ ] Mouse + keyboard
- [ ] Pen input (Surface)
- [ ] External monitor (4K, ultrawide)

### Scenarios
- [ ] Daily browsing (news, docs, video, shopping)
- [ ] Heavy tabs (20+ tabs, mixed active/suspended)
- [ ] Private window isolation
- [ ] Profile switch (Personal → Work)
- [ ] Session restore after crash/kill
- [ ] Offline → online transition
- [ ] Battery saver mode
- [ ] High contrast mode
- [ ] Narrator + keyboard only

### Features
- [ ] Post notice from Store / Wi-Fi change
- [ ] Toggle DND, open clock centre
- [ ] Full + region screenshot (files, clipboard, Finder)
- [ ] Switch audio output/input in Sound pane
- [ ] Join hidden Wi-Fi network
- [ ] Finder hide/rename/move/Trash cycle

---

## 11. Untested Platforms (Documented)

| Platform | Status | Reason |
|----------|--------|--------|
| **Linux** | Not tested | WebView2 not available |
| **macOS** | Not tested | WebView2 not available |
| **ARM64 Windows** | Not tested | CI lacks ARM runners |
| **Windows 10** | Not tested | Target is Windows 11 only |
| **VM (no GPU)** | Limited | Software rendering only |
| **Multi-monitor DPI** | Partial | Manual only |

---

## 12. Continuous Improvement

### Metrics to Track
- Test execution time (target: < 10 min total)
- Flaky test rate (target: < 1%)
- Coverage trend (target: ↑)
- Performance trend (target: stable)
- Visual regression count (target: 0)

### Retrospective Actions
- Monthly: Review flaky tests, add retries or fix
- Quarterly: Update Safari reference screenshots
- Per release: Add tests for new features
- Per bug: Add regression test before fix