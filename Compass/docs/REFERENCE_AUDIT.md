# Reference Audit: Safari on macOS

## Source Materials Studied
- **Official Safari User Guide for Mac**: https://support.apple.com/guide/safari/welcome/mac
- **Apple Human Interface Guidelines - Safari**: https://developer.apple.com/design/human-interface-guidelines/safari
- **Safari 17+ Release Notes & Screenshots**: Apple Newsroom, WWDC presentations
- **Reference Projects**:
  - [bama](https://github.com/daveebbelaar/bama) - Methodology for interface observation → requirements
  - [bawa](https://github.com/daveebbelaar/bawa) - Incremental building, screenshot regression
  - [opensky](https://github.com/Abhishek764/opensky) - Bluesky client, native feel
  - [nicai](https://notes.nicolasdeville.com/nicai/) - AI note-taking, motion systems

## Safari Interface Elements Audited

### 1. Window Chrome & Toolbar
| Element | Behavior | Visual Spec |
|---------|----------|-------------|
| **Unified Toolbar** | Single row merging title bar + tabs + address | 44pt height (Compact), 72pt (Separate) |
| **Mica/Translucency** | Vibrant background blur behind toolbar | `NSVisualEffectView` with `behindWindow` |
| **Traffic Lights** | Native macOS window controls | 12pt diameter, 8pt spacing |
| **Drag Regions** | Title bar draggable, buttons excluded | Standard macOS behavior |

### 2. Smart Search Field (Address Bar)
| State | Behavior | Visual |
|-------|----------|--------|
| **Idle** | Shows domain only (e.g., `apple.com`) | Rounded capsule, centered |
| **Focus** | Shows full URL, selects all | Expands slightly, blue focus ring |
| **Loading** | Progress bar along bottom edge | 2pt height, accent color |
| **Security** | Lock icon (HTTPS), warning (HTTP), info (internal) | Left of domain |
| **Reader** | Page icon appears when article detected | Right side, toggles Reader |
| **Page Settings** | Gear icon for site permissions | Right side |
| **Reload/Stop** | Morphs between states | Rightmost, inside field |

### 3. Tab Bar
| Feature | Spec |
|---------|------|
| **Tab Height** | 32pt (Compact), 40pt (Standard) |
| **Pinned Tabs** | Favicon only, 28pt wide, left-aligned |
| **Audio Indicator** | Speaker icon on playing tabs, animates |
| **Close Button** | Hover reveal (16pt), always on active |
| **Drag Reorder** | Lift animation, drop indicator line |
| **Tear Off** | Drag out → new window, spring back if cancelled |
| **Tab Overview** | `⌘⇧\` → grid of live thumbnails |

### 4. Sidebar
| Section | Content | Behavior |
|---------|---------|----------|
| **Tab Groups** | Named, colored groups, collapsible | Drag tabs between groups |
| **Bookmarks** | Favorites bar, folders, search | Tree view, inline rename |
| **Reading List** | Unread count badge, offline badges | Swipe actions |
| **History** | Grouped by day, searchable | `⌘Y` shortcut |
| **Width** | Resizable (200-400pt), persists | Smooth content reflow |

### 5. Tab Groups
| Property | Spec |
|----------|------|
| **Name** | User-defined, emoji supported |
| **Color** | 8 preset colors (blue, purple, pink, red, orange, yellow, green, gray) |
| **Persistence** | Survives restart, synced via iCloud |
| **Per-Group Sidebar** | Shows only tabs in that group |
| **Grid View** | `⌘⇧\` filtered to group |

### 6. Start Page
| Section | Source | Customization |
|---------|--------|---------------|
| **Favorites** | Bookmarks marked "Favorite" | Drag to reorder, edit |
| **Reading List** | Unread items, 4 preview | Click to open |
| **Privacy Report** | Tracker count summary | Links to full report |
| **Background** | User image or Apple presets | Settings → Start Page |
| **Siri Suggestions** | On-device ML (not replicated) | N/A - documented limitation |

### 7. Reader Mode
| Control | Behavior |
|---------|----------|
| **Font** | San Francisco, Georgia, Helvetica, Arial, Custom |
| **Size** | 5-step slider (Aa) |
| **Theme** | Light, Dark, Sepia, Auto |
| **Width** | Narrow, Medium, Wide |
| **Entry** | `⌘⇧R` or address bar button |
| **Algorithm** | Apple's proprietary (use Mozilla Readability) |

### 8. Motion & Animation
| Interaction | Duration | Easing |
|-------------|----------|--------|
| **Button Press** | 80-100ms | Spring (0.32, 0.72, 0, 1) |
| **Hover** | 100-150ms | Ease-out cubic |
| **Toggle** | 180-220ms | Spring |
| **Menu Popover** | 200-250ms | Scale + fade from anchor |
| **Tab Close** | 180ms | Scale X to 0 |
| **Sidebar Collapse** | 240ms | Width animation + content reflow |
| **Theme Switch** | 500-600ms | Circular reveal from trigger |
| **Tab Overview** | 300ms | Grid fade + scale in |

### 9. Reduced Motion
- Respects `NSWorkspace.accessibilityDisplayShouldReduceMotion`
- Replaces spatial animations with cross-fade (150ms)
- Disables: parallax, tilt, spring overshoot, particle effects
- Keeps: fade, slide, scale (no spring)

### 10. Keyboard Shortcuts (macOS → Windows Mapping)
| Action | macOS | Windows (Compass) |
|--------|-------|-------------------|
| New Tab | `⌘T` | `Ctrl+T` |
| Close Tab | `⌘W` | `Ctrl+W` |
| Reopen Closed | `⌘⇧T` | `Ctrl+Shift+T` |
| Focus Address | `⌘L` | `Ctrl+L` |
| Find | `⌘F` | `Ctrl+F` |
| Reload | `⌘R` | `Ctrl+R` / `F5` |
| Tab Overview | `⌘⇧\` | `Ctrl+Shift+\` |
| Toggle Sidebar | `⌘⇧S` | `Ctrl+Shift+S` |
| Reader | `⌘⇧R` | `Ctrl+Shift+R` |
| Next/Prev Tab | `⌘⇥` / `⌘⇧⇥` | `Ctrl+Tab` / `Ctrl+Shift+Tab` |
| Private Window | `⌘⇧N` | `Ctrl+Shift+N` |
| Bookmark | `⌘D` | `Ctrl+D` |

## Gaps & Limitations for Windows Port

| Feature | Safari | Compass (WebView2) | Status |
|---------|--------|-------------------|--------|
| **Engine** | WebKit | Chromium (Blink) | Documented |
| **iCloud Sync** | Full | None | Documented limitation |
| **Siri Suggestions** | On-device ML | None | Documented limitation |
| **Apple Pay** | Native | None | Documented limitation |
| **Handoff** | Native | None | Documented limitation |
| **Extension API** | Safari Web Extensions | WebView2 (limited) | Investigating |
| **Reader Algorithm** | Proprietary | Mozilla Readability | Licensed (MPL 2.0) |
| **System Translucency** | `NSVisualEffectView` | Mica/Acrylic | Platform equivalent |
| **Force Touch** | Pressure-sensitive | Not applicable | N/A |
| **Touch Bar** | Contextual | Not applicable | N/A |

## Measurement Methodology
1. **Screenshots**: Captured at 1x, 2x scaling for each element
2. **Timing**: Frame-stepped screen recordings (60fps) for animation durations
3. **Interaction**: Manual testing on macOS 14 (Sonoma) Safari 17.2
4. **Documentation**: Apple HIG, WWDC 2023/2024 sessions, Safari User Guide
5. **No Reverse Engineering**: Only public APIs and observable behavior used

## Next Steps
- Translate measurements into `DESIGN_SYSTEM.md` tokens
- Map each feature to `FEATURE_MATRIX.md` classification
- Define architecture in `ARCHITECTURE.md` for WinUI 3 + WebView2