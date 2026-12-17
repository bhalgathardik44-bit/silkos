# Development Roadmap

## Milestone Overview

| Milestone | Focus | Duration | Dependencies |
|-----------|-------|----------|--------------|
| **M0** | Research & Documentation | 1 week | None |
| **M1** | Shell: Window, Chrome, Toolbar, Sidebar, Theme, WebView2 Tab | 2 weeks | M0 |
| **M2** | Tabs: Strip, Manager, Pinned, Session Restore, Suspension | 2 weeks | M1 |
| **M3** | Smart Search: Autocomplete, Suggestions, Security, Progress | 2 weeks | M1 |
| **M4** | Data: SQLite, History, Bookmarks, Reading List, Downloads, Settings | 2 weeks | M1 |
| **M5** | Tab Groups, Tab Overview, Profiles, Private Windows | 2 weeks | M2, M4 |
| **M6** | Motion Foundation: Engine, Config, Reduced Motion, Interaction Lab | 2 weeks | M1 |
| **M7** | Core 20 Interactions Integrated | 3 weeks | M6 |
| **M8** | Additional Interactions Integrated | 2 weeks | M7 |
| **M9** | Reader, Content Blocker, Privacy Report, Passwords, Permissions, Find, Print | 3 weeks | M4, M5 |
| **M10** | Advanced Features (Split View, Vertical Tabs, Command Bar, Workspaces, etc.) | 4 weeks | M9 |
| **M11** | Visual Polish, Accessibility, Performance | 2 weeks | M10 |
| **M12** | Release: Build, Installer, Portable, Tested on Clean Windows 11 | 1 week | M11 |

**Total Estimated**: ~26 weeks (~6.5 months)

---

## Milestone Details

### M0: Research & Documentation ✅ COMPLETE
**Deliverables:**
- [x] `REFERENCE_AUDIT.md` - Safari audit with measurements
- [x] `DESIGN_SYSTEM.md` - Colors, typography, spacing, components, motion tokens
- [x] `FEATURE_MATRIX.md` - Every feature classified (Reference/MVP/Advanced/Future)
- [x] `ARCHITECTURE.md` - Project structure, data flow, security boundaries
- [x] `DATABASE_SCHEMA.md` - Tables, indexes, migrations, backup
- [x] `SECURITY_MODEL.md` - Threat model, controls, compliance
- [x] `MOTION_SPEC.md` - Animation catalog, spring configs, reduced motion
- [x] `TESTING_PLAN.md` - Unit, integration, UI, perf, security, visual
- [x] `DEVELOPMENT_ROADMAP.md` - This document

**Validation:**
- [x] All documents reviewed for completeness
- [x] Feature matrix covers all Part 7/8 interactions
- [x] Architecture matches WinUI 3 + WebView2 reality
- [x] Database schema supports all features

---

### M1: Shell (Weeks 1-2)
**Goal**: Working WinUI 3 window with custom chrome, toolbar, sidebar, theme tokens, and one WebView2 tab navigating to a page.

**Tasks:**
- [ ] Create `Compass.csproj` with WinUI 3, WebView2, SQLite, DI, MVVM packages
- [ ] `Program.cs` / `App.xaml` / `MainWindow.xaml` with DI container
- [ ] Custom title bar: `ExtendsContentIntoTitleBar`, traffic lights, drag regions
- [ ] `SystemBackdrop`: Mica (light/dark), fallback to Acrylic/solid
- [ ] `UnifiedToolbar` control: sidebar toggle, back/forward, tab group, Smart Search, reload, share, new tab, tab overview, downloads, overflow
- [ ] `Sidebar` control: section tabs (Tab Groups, Bookmarks, Reading List, History), resizable (200-400px), collapsible
- [ ] `TabContentHost` control: hosts WebView2, internal pages Frame, loading/error overlays, find bar
- [ ] Theme system: Light/Dark/System, `ThemeResources.xaml`, dynamic switching
- [ ] `TabManager` service: CreateTab, basic WebView2 initialization per tab
- [ ] `SettingsService`: SQLite singleton table, all settings persisted
- [ ] `MotionService`: Ticker, spring configs, reduced motion detection
- [ ] `MainViewModel`: Coordinates toolbar, sidebar, tab strip, smart search
- [ ] `SmartSearchViewModel`: Basic query binding, focus/blur domain display
- [ ] Internal page routing: `compass:start` → StartPage
- [ ] StartPage: Basic layout with greeting, placeholder favorites

**Definition of Done:**
- [ ] App launches, shows window with custom toolbar
- [ ] Toolbar buttons have hover/pressed states
- [ ] Sidebar opens/closes, resizes smoothly
- [ ] Theme toggle (Light/Dark/System) works instantly
- [ ] One tab loads `https://example.com` in WebView2
- [ ] Back/Forward/Reload work
- [ ] Settings persist across restart
- [ ] No compiler warnings (treat as errors)
- [ ] Unit tests pass for SettingsService, MotionService

**Validation Commands:**
```powershell
dotnet build -c Debug
dotnet test Compass.UnitTests --filter "SettingsService|MotionService"
dotnet run
```

---

### M2: Tabs (Weeks 3-4)
**Goal**: Full tab strip with pinned tabs, drag reorder, tear-off, session restore, background suspension.

**Tasks:**
- [ ] `TabStripViewModel` / `TabViewModel`: ObservableCollection, active tab binding
- [ ] Tab UI: Favicon, title, audio indicator, close button (hover reveal), pinned styling
- [ ] Drag reorder: `DragDrop` events, drag lift animation, drop indicator line
- [ ] Tear-off: Drag out of tab strip → new `MainWindow` with that tab
- [ ] Pin/Unpin: Moves to/from pinned area, persists
- [ ] Mute/Unmute: Audio indicator toggle
- [ ] Duplicate Tab: Ctrl+Shift+D or context menu
- [ ] Session Restore: On startup, restore all tabs from SQLite (URL, title, history, scroll)
- [ ] Periodic Save: Timer + on structural change (add/close/move/pin)
- [ ] Background Suspension: `TrySuspend()` after configurable timeout (default 15 min)
- [ ] Suspension Rules: Never suspend pinned, playing audio, private, active
- [ ] Resume: Instant, shows spinner if not ready
- [ ] Keyboard: Ctrl+Tab / Ctrl+Shift+Tab, Ctrl+1-9 for position
- [ ] Reopen Closed Tab: Ctrl+Shift+T, up to 10 recent

**Definition of Done:**
- [ ] Tab strip renders, matches Safari compact style
- [ ] Drag reorder smooth with lift animation
- [ ] Tear-off creates new window, original tab removed
- [ ] Pinned tabs stay left, favicon only
- [ ] Session restore: cold start → all tabs loaded, active tab correct
- [ ] Background tabs suspend after timeout, resume instantly
- [ ] Keyboard shortcuts all work
- [ ] Unit tests: TabManager (create, close, move, pin, suspend, session)

**Validation:**
```powershell
dotnet test Compass.UnitTests --filter "TabManager"
dotnet test Compass.IntegrationTests --filter "SessionRestore"
```

---

### M3: Smart Search (Weeks 5-6)
**Goal**: Full Smart Search field with autocomplete, suggestions, security indicator, progress bar.

**Tasks:**
- [ ] `SmartSearchViewModel`: Query binding, focus/blur domain↔full URL
- [ ] Suggestions dropdown: History, Bookmarks, Open Tabs, Reading List, Search Engine
- [ ] Debounced fetch: 150ms debounce, cancel previous
- [ ] Search engine selection: DDG, Google, Bing, Brave, custom
- [ ] URL vs query detection: Heuristic + TLD list
- [ ] Punycode/lookalike warning: Homograph detection, toast warning
- [ ] Security indicator: Lock (HTTPS), Warning (HTTP), Info (internal)
- [ ] Reader button: Appears when `Readability` detects article
- [ ] Page Settings button: Opens site permissions flyout
- [ ] Progress bar: Bottom edge, 2px, driven by `NavigationStarting/Completed`
- [ ] Reload/Stop morph: Same button, icon swaps
- [ ] Keyboard: Ctrl+L focus, Esc blur, Enter submit, Down navigate suggestions
- [ ] Touch: Tap to focus, suggestions auto-show

**Definition of Done:**
- [ ] Focus shows full URL, blur shows domain
- [ ] Suggestions appear for history/bookmarks/tabs/reading list/search
- [ ] Security icon updates on navigation
- [ ] Progress bar animates during load
- [ ] Reader button appears on article pages
- [ ] Punycode domains show warning toast
- [ ] Keyboard navigation fully functional
- [ ] Unit tests: SmartSearchViewModel (suggestions, URL detection, focus)

**Validation:**
```powershell
dotnet test Compass.UnitTests --filter "SmartSearchViewModel"
# Manual: Navigate to http://example.com, https://example.com, punycode test
```

---

### M4: Data Layer (Weeks 7-8)
**Goal**: SQLite-backed History, Bookmarks, Reading List, Downloads, Settings with full CRUD.

**Tasks:**
- [ ] `HistoryService`: AddVisit, GetHistory (date range), Search (FTS5), Delete (range/entry/all)
- [ ] `BookmarkService`: Tree (folders + bookmarks), Favorites/Bar/Unfiled roots, Add/Update/Move/Delete, Import/Export HTML
- [ ] `ReadingListService`: Add, Update, Delete, MarkRead, SaveOffline (MHTML/PDF)
- [ ] `DownloadService`: Start, Pause/Resume/Cancel, Open/ShowInFolder, ClearCompleted, Popover UI
- [ ] `ContentBlockerService`: EasyList fetch, parse, match, per-site toggle, Privacy Report counts
- [ ] `FaviconService`: Multi-source fetch (ico, png, Google, DDG), SQLite cache, 30-day TTL
- [ ] `SiteSettings`: Per-origin zoom, permissions, content blocker toggle
- [ ] `PasswordService`: Windows Credential Locker / DPAPI, save/update/reveal, autofill bridge
- [ ] Migrations: Versioned, idempotent, run on startup
- [ ] Backup: Daily `.bak`, export/restore UI
- [ ] WAL mode, indexes, transactions, foreign keys

**Definition of Done:**
- [ ] History: Search returns results < 100ms, grouped by day in sidebar
- [ ] Bookmarks: Tree view, drag reorder, import Chrome/Edge HTML works
- [ ] Reading List: Add from toolbar, mark read, offline save
- [ ] Downloads: Popover shows progress, pause/resume, open folder, clear completed
- [ ] Content Blocker: EasyList loads, blocks trackers, Privacy Report shows real counts
- [ ] Favicons: Appear in tabs, bookmarks, history within 2s
- [ ] Settings: All persist, theme applies instantly
- [ ] Unit + Integration tests pass for all services

**Validation:**
```powershell
dotnet test Compass.UnitTests --filter "Service"
dotnet test Compass.IntegrationTests --filter "Database|Service"
```

---

### M5: Tab Groups, Tab Overview, Profiles, Private (Weeks 9-10)
**Goal**: Tab Groups with colors, Tab Overview grid, multiple Profiles, Private windows.

**Tasks:**
- [ ] `TabGroup` model: Name, color (8 presets), order, collapsed
- [ ] Sidebar Tab Groups section: Expand/collapse, drag tabs between groups
- [ ] Tab Group indicator in toolbar: Color dot + name, click → switcher
- [ ] Tab Overview: `Ctrl+Shift+\`, grid of live thumbnails, grouped by group
- [ ] Tab Overview: Search filters, click activates, drag reorder, close
- [ ] Profiles: Personal/Work/Custom, separate WebView2 user data folders
- [ ] Profile switcher: Avatar fan-out animation, badge in toolbar
- [ ] Private Window: Separate `CoreWebView2Environment` with InPrivate
- [ ] Private styling: Dark toolbar badge, no history/cookies persisted
- [ ] Profile isolation: Cookies, history, bookmarks, settings separate
- [ ] Default profile: Created on first run, marked default

**Definition of Done:**
- [ ] Tab Groups: Create, rename, color, drag tabs, persist
- [ ] Tab Overview: Thumbnails captured, search works, click → activate
- [ ] Profiles: Switch instantly, data isolated
- [ ] Private Window: No history, no cookies, visible indicator
- [ ] Unit tests: TabGroup, ProfileManager, TabOverviewViewModel

**Validation:**
```powershell
dotnet test Compass.UnitTests --filter "TabGroup|ProfileManager|TabOverview"
```

---

### M6: Motion Foundation (Weeks 11-12)
**Goal**: Complete shared motion engine with Interaction Lab page.

**Tasks:**
- [ ] `MotionService`: Single ticker (60fps), stops when idle
- [ ] Spring: Stiffness/Damping/Mass, presets (Default, Gentle, Snappy)
- [ ] Easing: Cubic, Quadratic, Exponential, Circular, Back, Elastic
- [ ] FLIP: First/Last/Invert/Play for layout transitions
- [ ] Stagger: Configurable delay per item
- [ ] Gesture: Velocity estimation, drag threshold, swipe threshold
- [ ] Config: Durations, springs, thresholds, max rotation, magnetic distance
- [ ] Global Speed Multiplier: 0.5x - 2.0x
- [ ] Reduced Motion: OS setting + app override, behavior mapping
- [ ] Interaction Lab Page: `compass:motion-lab` demonstrating all components
- [ ] Lab: Each interaction as reusable component with state-driven demo
- [ ] Documentation: `MOTION_SPEC.md` matched to implementation

**Definition of Done:**
- [ ] Ticker starts/stops correctly, 60fps sustained
- [ ] Spring physics match Safari reference (stiffness 170, damping 26)
- [ ] FLIP transitions work for sidebar collapse, tab reorder
- [ ] Stagger runs sequences with configurable delay
- [ ] Reduced motion: spatial → fade, features work
- [ ] Interaction Lab page shows all 20 core + additional interactions
- [ ] Components reusable (not hardcoded to lab)

**Validation:**
```powershell
dotnet test Compass.UnitTests --filter "Motion"
# Manual: Navigate to compass:motion-lab, test all demos
```

---

### M7: Core 20 Interactions (Weeks 13-15)
**Goal**: All Part 7 interactions integrated into real browser features.

**Mapping:**
| # | Interaction | Browser Integration | Component |
|---|-------------|---------------------|-----------|
| 1 | Dark Mode Wipe | Theme toggle (Settings, Toolbar) | `ThemeWipeControl` |
| 2 | Number Odometer | Privacy Report, tab count, find matches | `OdometerControl` |
| 3 | Text Decode | Start Page greeting, Privacy Report headline | `TextDecodeControl` |
| 4 | Drag Lift | Tabs, bookmarks, Favorites, Reading List, Tab Groups | `DragLiftBehavior` |
| 5 | Avatar Fan-Out | Profile switcher | `AvatarFanOutControl` |
| 6 | Toast Stack | All notifications | `ToastContainer` (done) |
| 7 | Swipe Actions | History, Reading List, Downloads rows | `SwipeActionBehavior` |
| 8 | Checkmark Draw | Bookmark, download, password, Reading List | `CheckmarkControl` |
| 9 | Carousel Depth | Favorites, Reading List carousel | `CarouselControl` |
| 10 | Delete Collapse | Close tab, delete bookmark/history | `DeleteCollapseBehavior` |
| 11 | Toggle Squash | All settings switches | `ToggleSquashControl` |
| 12 | Hold to Confirm | Clear data, delete profile, remove passwords | `HoldToConfirmBehavior` |
| 13 | Magnetic Button | Start Page CTAs, onboarding | `MagneticButton` |
| 14 | Tab Pill Glide | Sidebar sections, Reader themes, Settings tabs | `TabPillGlideControl` |
| 15 | Skeleton Handoff | Start Page, History search, Reader loading | `SkeletonControl` |
| 16 | Button to Progress | Download, Save as PDF, Export | `ProgressButtonControl` |
| 17 | Origin-Aware Menu | Share, page settings, downloads, context menus | `OriginMenuBehavior` |
| 18 | Search Expand | Find, sidebar search, Tab Overview search | `SearchExpandBehavior` |
| 19 | Velocity Tilt | Tab Overview drag, tear-off | `VelocityTiltBehavior` |
| 20 | Liquid Heart | Favorite button (bookmark to Favorites) | `LiquidHeartControl` |

**Tasks:**
- [ ] Create reusable control for each interaction
- [ ] Wire into real features (not lab only)
- [ ] State-driven: animations reflect actual browser state
- [ ] Reduced motion variants for each
- [ ] Accessibility: keyboard, screen reader, focus
- [ ] Interaction Lab updated with real feature demos

**Definition of Done:**
- [ ] All 20 interactions working in real browser UI
- [ ] No "demo only" animations
- [ ] Reduced motion tested for each
- [ ] Unit tests for each control's logic
- [ ] Visual regression: matches Safari reference

---

### M8: Additional Interactions (Weeks 16-17)
**Goal**: All applicable Part 8 interactions integrated.

**Priority Interactions (Browser-Relevant):**
| # | Interaction | Browser Use | Status |
|---|-------------|-------------|--------|
| 1 | Shared Element Transition | Tab Overview thumbnail → page | 🔄 |
| 2 | Sidebar Collapse Reflow | Sidebar + content | ✅ (M1) |
| 3 | Sticky Header Morph | History, Settings pages | 🔄 |
| 4 | Blur-on-Scroll Toolbar | Web content scroll | 🔄 |
| 5 | Bottom Sheet | Tab Groups, Downloads (narrow) | 🔄 |
| 6 | Card Stack Switcher | Touch tab switcher alt | 🔄 |
| 7 | Dock Magnification | Favorites bar | 🔄 |
| 8 | Floating Labels | Settings, login, bookmark edit | 🔄 |
| 9 | Character Counter Ring | Bookmark title/note | 🔄 |
| 10 | Caret Glow | Smart Search, inputs | 🔄 |
| 11 | Autocomplete Expand | Smart Search suggestions | 🔄 |
| 12 | Inline Validation Morph | URL, import paths | 🔄 |
| 13 | Password Reveal | Dots → chars | 🔄 |
| 14 | Shake on Error | Invalid URL, wrong password | 🔄 |
| 15 | Rubber-band Overscroll | Internal lists, Tab Overview | 🔄 |
| 16 | Pull to Refresh | Internal pages | 🔄 |
| 17 | Ripple/Press Glow | Touch feedback | 🔄 |
| 18 | Confetti Burst | Milestones (opt-in) | 🔄 |
| 19 | Undo Morph | Closed tab → toast | 🔄 |
| 20 | Shimmer Text | "Preparing Reader..." | 🔄 |
| 21 | Morphing Icons | Reload↔Stop, menu↔close | 🔄 |
| 22 | Count-up on Scroll | Privacy Report totals | 🔄 |
| 23 | Reorder Gap | Tabs, bookmarks drag | 🔄 |
| 24 | Accordion Stagger | Settings, folders | 🔄 |
| 25 | Pin/Fly-to | Pin tab, add bookmark | 🔄 |
| 26 | Aurora Background | Start Page (opt-in) | 🔄 |
| 27 | Focus Ring Glide | Keyboard nav | 🔄 |
| 28 | Press Scale | Cards, thumbnails | 🔄 |
| 29 | Context Menu Blur | Dim background | 🔄 |
| 30 | Live Waveform | Audio tabs | 🔄 |

**Definition of Done:**
- [ ] All browser-relevant interactions implemented
- [ ] Non-applicable documented as skipped (e.g., Emoji reactions)
- [ ] Each tied to real feature, not decorative
- [ ] Reduced motion variants

---

### M9: Reader, Content Blocker, Privacy, Passwords, Permissions, Find, Print (Weeks 18-20)
**Goal**: Core browsing features complete.

**Tasks:**
- [ ] **Reader Mode**: `Readability` port (MPL 2.0), font/size/theme/width controls, `Ctrl+Shift+R`, toolbar button
- [ ] **Content Blocker**: EasyList/EasyPrivacy, `WebResourceResponseReceived` cancellation, per-site toggle
- [ ] **Privacy Report**: Per-site + weekly aggregate, tracker categories, top trackers, count-up on scroll
- [ ] **Password Manager**: Credential Locker, save/update/reveal, autofill bridge, import/export
- [ ] **Permissions**: Camera/Mic/Location/Notifications/Popups/Autoplay, per-site, prompt UI
- [ ] **Find on Page**: `Ctrl+F`, match count, next/prev, highlight, find bar
- [ ] **Print/Save as PDF**: `Ctrl+P`, system dialog, WebView2 `PrintToPdf`, page setup
- [ ] **View Source**: `compass:view-source:url`, syntax highlight
- [ ] **Developer Tools**: `F12`, context menu, gated by settings

**Definition of Done:**
- [ ] Reader extracts article, controls work, keyboard shortcut
- [ ] Content blocker blocks trackers/ads, Privacy Report accurate
- [ ] Passwords saved, revealed, autofilled
- [ ] Permissions prompt, persist per-site
- [ ] Find works, highlights matches
- [ ] Print/PDF generates correct output
- [ ] Integration tests for each

---

### M10: Advanced Features (Weeks 21-24)
**Goal**: "Better than Safari" differentiators.

**Features:**
| Feature | Description | Effort |
|---------|-------------|--------|
| **Split View** | Two tabs side-by-side, draggable divider | 1 week |
| **Vertical Tabs** | Collapsible rail, tree view, toggle in toolbar | 1 week |
| **Command Bar** | `Ctrl+K` fuzzy palette (tabs, bookmarks, history, commands, settings) | 1 week |
| **Workspaces** | Tab groups + profile + theme + pinned tabs bundle | 1 week |
| **Memory Saver** | Per-tab RAM view, one-click suspend background | 3 days |
| **Reading List Offline** | Full page save as PDF/MHTML | 3 days |
| **Per-Site Themes** | Custom CSS injection per domain | 3 days |
| **Page Markup** | Pen/Highlighter/Eraser, InkCanvas, serialize strokes | 1 week |
| **Picture-in-Picture** | WebView2 PiP API | 2 days |
| **Customizable Start Page** | Drag sections, add/remove widgets | 3 days |
| **Local History Search** | SQLite FTS5 + BM25 ranking | 2 days |
| **Import Chrome/Edge/Firefox** | Bookmarks + history, user consent | 1 week |

**Definition of Done:**
- [ ] Each feature working, tested, documented
- [ ] Settings to enable/disable
- [ ] Performance impact measured
- [ ] No regression on core features

---

### M11: Visual Polish, Accessibility, Performance (Weeks 25-26)
**Goal**: Production quality.

**Visual Polish:**
- [ ] Compare every screen to Safari reference at 100/125/150% scaling, light/dark
- [ ] Fix all visual diffs > 0.1%
- [ ] Motion: all interactions smooth 60fps on Intel UHD 620
- [ ] Icons: consistent weight, size, alignment
- [ ] Typography: correct weights, line heights, letter spacing
- [ ] Spacing: consistent 4px grid
- [ ] Loading states: skeletons, spinners, progress
- [ ] Empty states: illustrations, helpful text
- [ ] Error states: clear messages, recovery actions

**Accessibility:**
- [ ] Full keyboard operation, logical tab order
- [ ] Visible focus (2px ring, ring glide)
- [ ] Screen reader: names, roles, states, live regions
- [ ] High contrast mode: borders, focus 3px, no transparency
- [ ] Touch targets ≥ 40px
- [ ] Reduced motion: OS + app, spatial → fade
- [ ] No state conveyed by animation alone
- [ ] Narrator tested on all major flows

**Performance:**
- [ ] Cold start < 2.5s (measured)
- [ ] New tab < 150ms
- [ ] Tab switch < 50ms
- [ ] Memory/tab: active < 150MB, suspended < 30MB
- [ ] Smart Search latency < 16ms/keystroke
- [ ] Animation 60fps sustained
- [ ] Idle CPU < 1%
- [ ] Profile results documented in `TESTING_PLAN.md`

---

### M12: Release (Week 27)
**Goal**: Ship v1.0.

**Deliverables:**
- [ ] Self-contained x64 build: `dotnet publish -r win10-x64 --self-contained`
- [ ] Portable ZIP: Extract & run, no admin
- [ ] MSIX Installer: `dotnet publish /p:PackageType=Msix`, signed (if cert)
- [ ] `README.md`: Install, build, recovery, known limitations
- [ ] `CHANGELOG.md`: All versions
- [ ] Screenshots: Light/dark, all major screens
- [ ] Performance numbers: Documented
- [ ] Test results: Unit, integration, UI, perf, security
- [ ] Known limitations: Chromium engine, no iCloud, no extensions (v1)
- [ ] macOS/WebKit port notes: What would be needed

**Validation:**
- [ ] Clean Windows 11 VM: Install, launch, browse 10 sites
- [ ] Portable ZIP: Extract, run, persist settings
- [ ] Upgrade: Install over previous version, data preserved
- [ ] Uninstall: Clean removal, no orphan files
- [ ] Default browser registration works
- [ ] Protocol handlers: `http:`, `https:`, `compass:`
- [ ] CLI args: `--new-window`, `--private`, URLs

---

## Resource Requirements

### Team (Suggested)
| Role | Allocation |
|------|------------|
| Desktop Architect / Tech Lead | 100% |
| WinUI 3 Engineer | 100% |
| WebView2 / Browser Integration | 100% |
| Motion / Interaction Designer | 50% |
| Security Engineer | 25% |
| Database Engineer | 25% |
| Performance Engineer | 25% |
| QA Automation | 50% |

### Infrastructure
- **CI**: GitHub Actions (windows-latest, 4 concurrent)
- **Artifacts**: GitHub Releases + Actions artifacts
- **Test VMs**: Clean Windows 11 for UI tests
- **Code Signing**: Certum/SSL.com EV certificate (for MSIX)
- **Crash Reporting**: Optional, opt-in (Sentry/HockeyApp)

---

## Risk Register

| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| WebView2 API limitation blocks feature | Medium | High | Early spike, document limitation |
| Motion performance on integrated GPU | Medium | Medium | Profile early, reduce blur/layers |
| SQLite corruption on crash | Low | High | WAL mode, periodic backup, integrity check |
| Extension API not ready | High | Medium | Document as Future, focus core |
| Safari parity expectations | Medium | Medium | Clear "Chromium engine" messaging |
| Windows 11 only (no 10) | Low | Low | Document requirement |
| ARM64 support | Medium | Low | Defer to v1.1 |
| App Store certification | Medium | Medium | Follow Microsoft guidelines early |

---

## Success Metrics (v1.0)

| Metric | Target |
|--------|--------|
| **Launch Success Rate** | > 99.9% (no crash on startup) |
| **Crash Rate** | < 0.1% sessions |
| **Memory/Tab (active)** | < 150MB |
| **Cold Start (P95)** | < 2.5s |
| **Tab Switch (P95)** | < 50ms |
| **Animation FPS (P99)** | 60fps |
| **Test Pass Rate** | 100% unit, 100% integration, 95% UI |
| **Visual Regression** | 0 unexpected diffs |
| **Security Findings** | 0 critical, 0 high |
| **Accessibility Score** | WCAG 2.1 AA compliant |
| **Known Limitations Documented** | 100% |