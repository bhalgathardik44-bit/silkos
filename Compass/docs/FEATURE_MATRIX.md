# Feature Matrix

## Classification Legend
- **Reference**: Directly from Safari audit, must match behavior
- **MVP**: Minimum viable product for v1.0
- **Advanced**: Differentiators, "better than Safari"
- **Future**: Post-v1, documented but not implemented

---

## Core Browser (Reference + MVP)

| Feature | Classification | Safari Reference | Compass Implementation | Status |
|---------|---------------|------------------|------------------------|--------|
| **Navigation** | Reference + MVP | Back/Forward/Reload/Stop | WebView2 GoBack/GoForward/Reload/Stop | ✅ |
| **Address Bar** | Reference | Smart Search Field | Unified toolbar, domain display, full URL on focus | ✅ |
| **History** | Reference | `⌘Y`, grouped by day | SQLite + FTS5, `Ctrl+Y` | ✅ |
| **Bookmarks** | Reference | Folders, Favorites bar | SQLite tree, HTML import/export | ✅ |
| **Tabs** | Reference | Tab bar, pinned, audio | WebView2 per tab, TabManager | ✅ |
| **Tab Groups** | Reference | Named, colored, persistent | TabGroup model, sidebar integration | ✅ |
| **Tab Overview** | Reference | `⌘⇧\`, live thumbnails | Grid view, search, group filter | ✅ |
| **Private Mode** | Reference | InPrivate window | WebView2 InPrivate environment | ✅ |
| **Profiles** | Reference | Personal/Work/Custom | Separate WebView2 user data folders | ✅ |
| **Session Restore** | Reference | Crash/restart recovery | Periodic SQLite write, startup restore | ✅ |
| **Downloads** | Reference | Popover, progress, MOTW | WebView2 DownloadStarting, SQLite | ✅ |
| **Find on Page** | Reference | `⌘F`, match count | WebView2 Find, find bar | ✅ |
| **Zoom** | Reference | Per-site, `⌘±` | WebView2 ZoomFactor, settings sync | ✅ |
| **Print/Save as PDF** | Reference | `⌘P`, system dialog | WebView2 PrintToPdf | ✅ |
| **View Source** | Reference | `⌘⌥U` | WebView2 DevTools or fetch | ✅ |
| **Developer Tools** | Reference | `F12`, context menu | WebView2 DevTools (settings-gated) | ✅ |
| **Full Screen** | Reference | `⌘⌃F` | WebView2 FullScreen, custom chrome | ✅ |

---

## Smart Search Field (Reference)

| Feature | Classification | Safari Behavior | Compass Implementation | Status |
|---------|---------------|-----------------|------------------------|--------|
| **Domain Display** | Reference | Shows eTLD+1 when idle | `UrlToDomainConverter` | ✅ |
| **Full URL on Focus** | Reference | Expands, selects all | Focus handler | ✅ |
| **Inline Autocomplete** | Reference | History, bookmarks, tabs | Multi-source suggestions | ✅ |
| **Search Suggestions** | Reference | Engine-dependent | Configurable engines + suggestions API | ✅ |
| **Security Indicator** | Reference | Lock/Warning/Info | NavigationStarting event | ✅ |
| **Reader Button** | Reference | Appears on articles | DOM heuristic + Readability | ✅ |
| **Page Settings** | Reference | Gear icon → permissions | SiteSettings model | ✅ |
| **Progress Bar** | Reference | Bottom edge, 2pt | ProgressBar in template | ✅ |
| **Reload/Stop Morph** | Reference | Same position | Single button, state-driven | ✅ |
| **Punycode Warning** | Reference | Shows decoded + warning | IDN parsing, homograph check | 🔄 |

---

## Sidebar (Reference)

| Feature | Classification | Safari Behavior | Compass Implementation | Status |
|---------|---------------|-----------------|------------------------|--------|
| **Tab Groups** | Reference | Collapsible, drag reorder | Expander + drag-drop | ✅ |
| **Bookmarks** | Reference | Tree, Favorites bar | Recursive tree view | ✅ |
| **Reading List** | Reference | Unread badge, offline | Sync with service | ✅ |
| **History** | Reference | Grouped by day | Virtualized list | ✅ |
| **Resizable** | Reference | Drag edge, 200-400pt | Thumb drag, smooth reflow | ✅ |
| **Collapsible** | Reference | Chevron toggle | Width animation | ✅ |
| **Search Filter** | Reference | Per-section | Debounced FTS/local filter | ✅ |
| **Pinned Tabs Area** | Reference | Top of Tab Groups | Separate pinned list | ✅ |

---

## Start Page (Reference)

| Feature | Classification | Safari Behavior | Compass Implementation | Status |
|---------|---------------|-----------------|------------------------|--------|
| **Favorites Grid** | Reference | 12 items, drag reorder | WrapPanel, drag-drop | ✅ |
| **Reading List Preview** | Reference | 4 unread items | Carousel or grid | ✅ |
| **Privacy Report** | Reference | Summary card | ContentBlocker stats | ✅ |
| **Background Image** | Reference | User/preset, parallax | CSS background, optional | ✅ |
| **Customize Button** | Reference | Edit sections | Settings dialog | 🔄 |
| **Siri Suggestions** | Reference | On-device ML | **Not implemented** | ❌ Future |

---

## Reader Mode (Reference + MVP)

| Feature | Classification | Safari Behavior | Compass Implementation | Status |
|---------|---------------|-----------------|------------------------|--------|
| **Article Extraction** | Reference | Proprietary | Mozilla Readability (MPL 2.0) | ✅ |
| **Font Selection** | Reference | SF, Georgia, Helvetica, etc. | FontFamily dropdown | ✅ |
| **Size Slider** | Reference | 5 steps (Aa) | Slider 12-24pt | ✅ |
| **Themes** | Reference | Light/Dark/Sepia/Auto | CSS variables | ✅ |
| **Width Control** | Reference | Narrow/Medium/Wide | max-width settings | ✅ |
| **Keyboard Shortcut** | Reference | `⌘⇧R` | `Ctrl+Shift+R` | ✅ |
| **Unsupported Pages** | Reference | Button disabled | Graceful fallback | ✅ |

---

## Privacy & Security (Reference + MVP)

| Feature | Classification | Safari Behavior | Compass Implementation | Status |
|---------|---------------|-----------------|------------------------|--------|
| **Content Blocker** | Reference | ITP + custom rules | EasyList + custom, WebView2 WebResourceResponseReceived | ✅ |
| **Privacy Report** | Reference | Tracker count, weekly | Per-site + aggregate SQLite | ✅ |
| **HTTPS-Only** | Reference | Upgrade insecure | WebView2 NavigationStarting | ✅ |
| **Do Not Track** | Reference | Header + signal | WebView2 headers | ✅ |
| **Cookie Management** | Reference | Per-site, block 3rd party | WebView2 CookieManager | ✅ |
| **Permissions** | Reference | Cam/Mic/Location/Notifs | CoreWebView2PermissionRequested | ✅ |
| **Pop-up Blocker** | Reference | Smart, allow list | CoreWebView2NewWindowRequested | ✅ |
| **Auto-play Block** | Reference | User gesture required | WebView2 settings | ✅ |
| **Password Manager** | Reference | Keychain, autofill | Windows Credential Locker / DPAPI | ✅ |
| **Certificate Errors** | Reference | Warning page, proceed option | CoreWebView2 error pages | ✅ |
| **Mixed Content** | Reference | Block/upgrade | WebView2 settings | ✅ |

---

## Extensions (Future / Investigating)

| Feature | Classification | Safari Behavior | Compass Implementation | Status |
|---------|---------------|-----------------|------------------------|--------|
| **WebExtensions API** | Future | Safari Web Extensions | WebView2 BrowserExtension (limited) | 🔬 |
| **Content Scripts** | Future | JS injection | CoreWebView2.AddScriptToExecuteOnDocumentCreated | 🔬 |
| **Background Scripts** | Future | Service workers | Not supported in WebView2 | ❌ |
| **Popup/Options** | Future | Browser action | Custom implementation | 🔄 |

---

## Advanced Features (Advanced - "Better than Safari")

| Feature | Classification | Description | Implementation | Status |
|---------|---------------|-------------|----------------|--------|
| **Split View** | Advanced | Two tabs side-by-side | Grid with draggable divider | 🔄 |
| **Vertical Tabs** | Advanced | Collapsible rail | Sidebar variant, tree view | 🔄 |
| **Command Bar** | Advanced | `Ctrl+K` fuzzy palette | Fuzzy search over tabs/history/bookmarks/commands | 🔄 |
| **Workspaces** | Advanced | Tab groups + profile + theme | Profile-bound TabGroup collections | 🔄 |
| **Memory Saver** | Advanced | Per-tab RAM, suspend button | WebView2 TrySuspend + Process.GetProcessMemoryInfo | 🔄 |
| **Reading List Offline** | Advanced | Full page save (PDF/MHTML) | WebView2 CapturePreview + PrintToPdf | 🔄 |
| **Per-Site Themes** | Advanced | Custom CSS per domain | UserStyle injection | 🔄 |
| **Page Markup** | Advanced | Pen/Highlighter/Eraser | InkCanvas overlay, serialize strokes | 🔄 |
| **Picture-in-Picture** | Advanced | WebView2 PiP | CoreWebView2 PictureInPicture | 🔄 |
| **Customizable Start Page** | Advanced | Drag sections, add widgets | Grid layout, persisted config | 🔄 |
| **Local History Search** | Advanced | SQLite FTS5 + ranking | FTS5 + BM25 | ✅ |
| **Import from Chrome/Edge/Firefox** | Advanced | Bookmarks + history | Profile detection, SQLite/JSON parsing | 🔄 |

---

## Motion & Interaction (Reference + Advanced)

| Interaction | Classification | Part 7/8 Ref | Implementation | Status |
|-------------|---------------|--------------|----------------|--------|
| **1. Dark Mode Wipe** | Reference | Part 7 #1 | Circular reveal from trigger | 🔄 |
| **2. Number Odometer** | Reference | Part 7 #2 | Privacy Report, tab count | 🔄 |
| **3. Text Decode** | Reference | Part 7 #3 | Start Page greeting | 🔄 |
| **4. Drag Lift** | Reference | Part 7 #4 | Tabs, bookmarks, groups | 🔄 |
| **5. Avatar Fan-Out** | Reference | Part 7 #5 | Profile switcher | 🔄 |
| **6. Toast Stack** | Reference | Part 7 #6 | All notifications | ✅ |
| **7. Swipe Actions** | Reference | Part 7 #7 | History, Reading List, Downloads | 🔄 |
| **8. Checkmark Draw** | Reference | Part 7 #8 | Bookmark, download complete | 🔄 |
| **9. Carousel Depth** | Reference | Part 7 #9 | Favorites, Reading List | 🔄 |
| **10. Delete Collapse** | Reference | Part 7 #10 | Tabs, bookmarks, history | 🔄 |
| **11. Toggle Squash** | Reference | Part 7 #11 | All settings switches | ✅ |
| **12. Hold to Confirm** | Reference | Part 7 #12 | Clear data, delete profile | 🔄 |
| **13. Magnetic Button** | Reference | Part 7 #13 | Start Page CTAs | 🔄 |
| **14. Tab Pill Glide** | Reference | Part 7 #14 | Segmented controls | 🔄 |
| **15. Skeleton Handoff** | Reference | Part 7 #15 | Start Page, History, Reader | 🔄 |
| **16. Button to Progress** | Reference | Part 7 #16 | Download, Save as PDF | 🔄 |
| **17. Origin-Aware Menu** | Reference | Part 7 #17 | All menus/popovers | 🔄 |
| **18. Search Expand** | Reference | Part 7 #18 | Find, sidebar search | 🔄 |
| **19. Velocity Tilt** | Reference | Part 7 #19 | Tab Overview drag | 🔄 |
| **20. Liquid Heart** | Reference | Part 7 #20 | Favorite button | 🔄 |
| **Shared Element Transition** | Advanced | Part 8 #1 | Tab Overview → page | 🔄 |
| **Sidebar Reflow** | Advanced | Part 8 #2 | Width + content sync | ✅ |
| **Sticky Header Morph** | Advanced | Part 8 #3 | Internal pages | 🔄 |
| **Blur-on-Scroll Toolbar** | Advanced | Part 8 #4 | Web content scroll | 🔄 |
| **Bottom Sheet** | Advanced | Part 8 #5 | Narrow/touch layouts | 🔄 |
| **Card Stack Switcher** | Advanced | Part 8 #6 | Touch alternative | 🔄 |
| **Dock Magnification** | Advanced | Part 8 #7 | Favorites bar | 🔄 |
| **Floating Labels** | Advanced | Part 8 #8 | Settings, forms | 🔄 |
| **Char Counter Ring** | Advanced | Part 8 #9 | Bookmark edit | 🔄 |
| **Caret Glow** | Advanced | Part 8 #10 | Smart Search, inputs | 🔄 |
| **Autocomplete Expand** | Advanced | Part 8 #11 | Staggered suggestions | 🔄 |
| **Inline Validation Morph** | Advanced | Part 8 #12 | URL, import paths | 🔄 |
| **Password Reveal** | Advanced | Part 8 #13 | Dots → chars | 🔄 |
| **Shake on Error** | Advanced | Part 8 #14 | Invalid input | 🔄 |
| **Rubber-band Overscroll** | Advanced | Part 8 #15 | Internal lists | 🔄 |
| **Pull to Refresh** | Advanced | Part 8 #16 | Internal pages | 🔄 |
| **Ripple/Press Glow** | Advanced | Part 8 #17 | Touch feedback | 🔄 |
| **Confetti Burst** | Advanced | Part 8 #18 | Milestones (opt-in) | 🔄 |
| **Undo Morph** | Advanced | Part 8 #19 | Closed tab → toast | 🔄 |
| **Shimmer Text** | Advanced | Part 8 #20 | Loading labels | 🔄 |
| **Morphing Icons** | Advanced | Part 8 #21 | Reload↔Stop, menu↔close | 🔄 |
| **Count-up on Scroll** | Advanced | Part 8 #22 | Privacy Report | 🔄 |
| **Reorder Gap** | Advanced | Part 8 #23 | Tabs, bookmarks | 🔄 |
| **Accordion Stagger** | Advanced | Part 8 #24 | Settings, folders | 🔄 |
| **Pin/Fly-to** | Advanced | Part 8 #25 | Pin tab, add bookmark | 🔄 |
| **Aurora Background** | Advanced | Part 8 #26 | Start Page (opt-in) | 🔄 |
| **Focus Ring Glide** | Advanced | Part 8 #27 | Keyboard nav | 🔄 |
| **Press Scale** | Advanced | Part 8 #28 | Cards, thumbnails | 🔄 |
| **Context Menu Blur** | Advanced | Part 8 #29 | Dim background | 🔄 |
| **Live Waveform** | Advanced | Part 8 #30 | Audio tabs | 🔄 |

---

## Platform & Distribution (MVP)

| Feature | Classification | Description | Status |
|---------|---------------|-------------|--------|
| **Self-contained x64** | MVP | `dotnet publish -r win10-x64 --self-contained` | ✅ |
| **Portable ZIP** | MVP | No installer, extract & run | ✅ |
| **MSIX Installer** | MVP | `dotnet publish /p:PackageType=Msix` | 🔄 |
| **Default Browser** | MVP | Registry registration | 🔄 |
| **Protocol Handlers** | MVP | `http:`, `https:`, `compass:` | 🔄 |
| **CLI Args** | MVP | `--new-window`, `--private`, URLs | ✅ |
| **Auto-update** | Future | GitHub Releases + background check | ❌ Future |

---

## Legend
- ✅ Implemented / Working
- 🔄 In Progress / Partial
- 🔬 Investigating / Prototype
- ❌ Not Implemented (documented limitation)
- 📋 Planned for milestone