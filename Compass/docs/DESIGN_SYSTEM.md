# Compass Design System

## Brand Identity

### Name: **Compass**
- **Rationale**: Evokes navigation, direction, exploration. Not "Safari" (Apple trademark).
- **Tagline**: "Your direction on the web"
- **Icon**: Original compass rose design (4 cardinal points, 4 ordinal, clean geometric)
- **Colors**: Primary `#007AFF` (iOS blue equivalent), neutral grays

### Legal
- All icons: Custom drawn or from [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) (MIT license)
- No Apple assets, SF Symbols, or trademarked imagery
- About page states: "Compass is an independent application with no affiliation with Apple Inc."

---

## Color System

### Light Theme (Default)
```css
/* Base */
--bg-primary: #FFFFFF;        /* Window background */
--bg-secondary: #F2F2F2;      /* Toolbar, sidebar */
--bg-tertiary: #E5E5E5;       /* Hover states */
--bg-quaternary: #D6D6D6;     /* Borders, dividers */

/* Text */
--text-primary: #1A1A1A;      /* Headings, primary text */
--text-secondary: #4D4D4D;    /* Body text */
--text-tertiary: #808080;     /* Placeholders, disabled */
--text-inverse: #FFFFFF;      /* On primary backgrounds */

/* Accent */
--accent-primary: #007AFF;    /* Primary actions, links */
--accent-hover: #0062CC;      /* Hover */
--accent-pressed: #004EB3;    /* Pressed */
--accent-light: #D6E8FF;      /* Containers, selections */

/* Semantic */
--success: #16A34A;
--warning: #EAB308;
--error: #DC2626;
--focus-ring: #007AFF;        /* 2px solid, 2px offset */

/* Chrome */
--toolbar-bg: #FFFFFF;
--toolbar-border: #E5E5E5;
--tab-bg: #F2F2F2;
--tab-hover: #E5E5E5;
--tab-active: #FFFFFF;
--tab-pinned: #E8E8E8;
--sidebar-bg: #FFFFFF;
--sidebar-border: #E5E5E5;
```

### Dark Theme
```css
/* Base */
--bg-primary: #1A1A1A;
--bg-secondary: #1F1F1F;
--bg-tertiary: #2A2A2A;
--bg-quaternary: #333333;

/* Text */
--text-primary: #F2F2F2;
--text-secondary: #B3B3B3;
--text-tertiary: #808080;
--text-inverse: #000000;

/* Accent */
--accent-primary: #0A84FF;
--accent-hover: #0066CC;
--accent-pressed: #0052A3;
--accent-light: #003D7A;

/* Semantic */
--success: #4ADE80;
--warning: #FACC15;
--error: #FF6B6B;
--focus-ring: #0A84FF;

/* Chrome */
--toolbar-bg: #1F1F1F;
--toolbar-border: #333333;
--tab-bg: #2A2A2A;
--tab-hover: #333333;
--tab-active: #1F1F1F;
--tab-pinned: #333333;
--sidebar-bg: #1F1F1F;
--sidebar-border: #333333;
```

### High Contrast (System)
- Uses system `HighContrast` theme dictionary
- Pure black `#000000` / white `#FFFFFF`
- Accent: `#00FFFF` (cyan)
- All borders 2px minimum

---

## Typography

### Font Stack
```css
--font-system: "Segoe UI Variable", "Segoe UI", -apple-system, BlinkMacSystemFont, "Helvetica Neue", Helvetica, Arial, sans-serif;
--font-mono: "Cascadia Code", "Consolas", "Courier New", monospace;
```

### Type Scale
| Style | Size | Weight | Line Height | Letter Spacing | Use Case |
|-------|------|--------|-------------|----------------|----------|
| Display Large | 57 | 400 | 1.2 | -0.02em | Hero |
| Display Medium | 45 | 400 | 1.2 | -0.02em | Page title |
| Display Small | 36 | 400 | 1.2 | -0.02em | Section hero |
| Headline Large | 32 | 400 | 1.2 | 0 | Major sections |
| Headline Medium | 28 | 400 | 1.2 | 0 | Subsections |
| Headline Small | 24 | 400 | 1.5 | 0 | Card titles |
| Title Large | 22 | 600 | 1.5 | 0 | Toolbar titles |
| Title Medium | 16 | 500 | 1.5 | +0.02em | Labels, buttons |
| Title Small | 14 | 500 | 1.5 | +0.02em | Small labels |
| Label Large | 14 | 500 | 1.5 | +0.02em | Form labels |
| Label Medium | 12 | 500 | 1.5 | +0.02em | Metadata |
| Label Small | 11 | 500 | 1.5 | +0.02em | Captions |
| Body Large | 16 | 400 | 1.5 | 0 | Primary reading |
| Body Medium | 14 | 400 | 1.5 | 0 | Standard UI |
| Body Small | 12 | 400 | 1.5 | 0 | Dense UI |
| Mono Medium | 14 | 400 | 1.5 | 0 | URLs, code |
| Mono Small | 12 | 400 | 1.5 | 0 | Technical |

---

## Spacing System

### Base Unit: 4px
```css
--space-1: 4px;   /* 1 */
--space-2: 8px;   /* 2 */
--space-3: 12px;  /* 3 */
--space-4: 16px;  /* 4 */
--space-5: 20px;  /* 5 */
--space-6: 24px;  /* 6 */
--space-8: 32px;  /* 8 */
--space-10: 40px; /* 10 */
--space-12: 48px; /* 12 */
--space-16: 64px; /* 16 */
```

### Component Spacing
| Component | Padding | Gap | Margin |
|-----------|---------|-----|--------|
| Toolbar Button | 10px 8px | - | - |
| Tab | 0 12px | - | - |
| Sidebar Item | 12px 8px | - | - |
| Card | 16px | 12px | 8px |
| Modal | 24px | 16px | - |
| Popover | 12px | 8px | - |
| Toast | 12px | 8px | 12px |

---

## Border Radius

| Radius | Value | Use Case |
|--------|-------|----------|
| None | 0 | Dividers |
| Small | 4px | Chips, badges |
| Medium | 8px | Buttons, inputs, cards |
| Large | 12px | Modals, popovers |
| Pill | 9999px | Toolbar buttons, tags |
| Circle | 50% | Avatars, indicators |

---

## Shadows / Elevation

| Level | Shadow | Use Case |
|-------|--------|----------|
| 0 | none | Flat surfaces |
| 1 | `0 1px 4px rgba(0,0,0,0.1)` | Cards, tabs |
| 2 | `0 2px 8px rgba(0,0,0,0.12)` | Popovers, dropdowns |
| 3 | `0 4px 16px rgba(0,0,0,0.14)` | Modals, toolbars |
| 4 | `0 8px 24px rgba(0,0,0,0.16)` | Overlays, sheets |

---

## Motion System

### Duration Tokens
```css
--duration-instant: 0ms;
--duration-ultra-fast: 80ms;   /* Press feedback */
--duration-fast: 120ms;        /* Hover */
--duration-normal: 180ms;      /* Standard transitions */
--duration-medium: 240ms;      /* Toggles, menus */
--duration-slow: 320ms;        /* Panel slides */
--duration-very-slow: 480ms;   /* Complex animations */
--duration-theme: 600ms;       /* Theme wipe */
```

### Easing Curves
```css
/* Safari-style spring */
--ease-spring: cubic-bezier(0.32, 0.72, 0, 1);
--ease-spring-2: cubic-bezier(0.22, 1.2, 0.36, 1);

/* Standard */
--ease-out: cubic-bezier(0.45, 0, 0.75, 0.25);
--ease-in-out: cubic-bezier(0.4, 0, 0.2, 1);
--ease-out-back: cubic-bezier(0.34, 1.56, 0.64, 1);
--ease-out-elastic: cubic-bezier(0.5, 1.8, 0.5, 1);
```

### Spring Physics (Code)
```csharp
// Default spring (most interactions)
Stiffness = 170, Damping = 26, Mass = 1

// Gentle (panel slides, theme)
Stiffness = 120, Damping = 20, Mass = 1

// Snappy (button press, toggles)
Stiffness = 280, Damping = 30, Mass = 1
```

### Reduced Motion
```css
@media (prefers-reduced-motion: reduce) {
  --duration-normal: 0ms;
  --duration-medium: 150ms;  /* Cross-fade only */
  --duration-slow: 150ms;
  --duration-theme: 200ms;
  
  /* Disable spatial transforms */
  --ease-spring: ease-out;
  --ease-spring-2: ease-out;
}
```

---

## Component Specifications

### Toolbar Button
- **Size**: 40×40px minimum touch target
- **Padding**: 10px 8px (icon), 12px 16px (with label)
- **States**: Default → Hover (bg: tertiary) → Pressed (bg: quaternary, scale 0.98)
- **Focus**: 2px outline, 2px offset, accent color
- **Icon**: 16px Fluent UI System Icon

### Smart Search Field
- **Height**: 40px (compact), 44px (focused)
- **Width**: Flexible, max 700px, min 300px
- **Border Radius**: Pill (9999px)
- **Border**: 1px outline color (default), 2px accent (focus)
- **Progress Bar**: 2px height, bottom edge, accent color
- **Security Icon**: 14px, left padding 12px
- **Action Buttons**: 32×32px, right side

### Tab
- **Height**: 32px (compact), 40px (standard)
- **Min Width**: 160px, Max: 280px
- **Pinned Width**: 28px (favicon only)
- **Close Button**: 16×16px, hover reveal, always on active
- **Audio Indicator**: 12×12px, animated when playing
- **States**: Default → Hover (bg: hover) → Active (bg: active, text: primary)
- **Drag**: Lift (elevation 3, scale 1.02), drop indicator line

### Sidebar
- **Width**: 280px default, resizable 200-400px
- **Resizer**: 4px grabber, cursor `col-resize`
- **Sections**: Collapsible, chevron rotation 90°
- **Search**: Inline, 36px height, expands on focus
- **Items**: 40px min height, hover bg, selected bg (accent-light)

### Popover / Menu
- **Origin**: Grows from trigger (FLIP animation)
- **Arrow**: 8×8px, points to trigger center
- **Flip**: Auto-flips at screen edges
- **Shadow**: Elevation 3
- **Border**: 1px outline
- **Radius**: 8px
- **Padding**: 4px internal

### Toast
- **Width**: 320-400px
- **Entry**: Slide from right (350ms, spring) + fade
- **Exit**: Slide right (250ms, ease-in) + fade
- **Stack**: Max 5 visible, older push up
- **Action**: Primary button, undo variant has progress bar
- **Lifetime**: 4s default, 8s for undo

### Modal / Sheet
- **Overlay**: 32px blur + 40% black
- **Entry**: Scale 0.9→1 + fade (200ms, spring)
- **Exit**: Scale 1→0.9 + fade (150ms, ease-in)
- **Focus Trap**: Yes, restores on close
- **Esc**: Closes
- **Click Outside**: Closes (except sheets)

---

## Iconography

### Source: Fluent UI System Icons (Filled)
- **Size**: 16px standard, 20px large, 12px small
- **Weight**: Filled for primary, Regular for secondary
- **Color**: `currentColor` (inherits text color)

### Key Mappings
| Concept | Icon | Unicode |
|---------|------|---------|
| Menu/Sidebar | `Menu` | \uE700 |
| Back | `ChevronLeft` | \uE72B |
| Forward | `ChevronRight` | \uE72A |
| Reload | `ArrowClockwise` | \uE72C |
| Stop | `Cancel` | \uE711 |
| Home | `Home` | \uE80F |
| New Tab | `Add` | \uE710 |
| Close | `Dismiss` | \uE711 |
| Search | `Search` | \uE721 |
| Settings | `Settings` | \uE713 |
| Bookmark | `Bookmark` | \uE734 |
| Bookmarks | `Library` | \uE8A4 |
| Reading List | `BookGlobe` | \uE70C |
| History | `Clock` | \uE81C |
| Download | `Download` | \uE896 |
| Share | `Share` | \uE72D |
| Tab Overview | `Grid` | \uE8A4 |
| Lock | `Lock` | \uE72E |
| Warning | `Warning` | \uE7BA |
| Reader | `Document` | \uE8A1 |
| Pin | `Pin` | \uE718 |
| Mute | `VolumeMute` | \uE7D0 |
| Audio | `Volume` | \uE7D0 |
| Chevron Down | `ChevronDown` | \uE70D |
| More | `MoreVertical` | \uE712 |

---

## Accessibility

### Color Contrast (WCAG 2.1 AA)
| Pair | Ratio | Status |
|------|-------|--------|
| Primary / White | 4.5:1 | ✓ AA |
| Secondary / White | 3.5:1 | ✓ AA Large |
| Error / White | 4.5:1 | ✓ AA |
| Disabled / Surface | 2.5:1 | ✓ (non-text) |

### Focus Management
- **Visible Focus**: 2px solid accent, 2px offset
- **Focus Ring Glide**: Animated between elements (200ms)
- **Focus Trap**: Modals, popovers, sheets
- **Skip Links**: Hidden until focused

### Screen Reader
- **ARIA Labels**: All icon-only buttons
- **Live Regions**: Toasts, search results, loading states
- **Roles**: `tablist`, `tab`, `tabpanel`, `menu`, `menuitem`, `dialog`
- **States**: `aria-selected`, `aria-expanded`, `aria-pressed`, `aria-checked`

### Reduced Motion
- System setting: `Settings > Accessibility > Visual Effects > Animation effects`
- App override: Settings → Advanced → Reduced Motion
- Replaces: spring → ease, slide → fade, scale → none
- Preserves: functionality, no content loss

### High Contrast
- Uses system `HighContrast` theme dictionary
- Forces borders on all interactive elements
- Increases focus ring to 3px
- Disables translucency effects

---

## Platform Adaptation (Windows 11)

### Mica / Acrylic
```csharp
// Toolbar backdrop
SystemBackdrop = new MicaBackdrop { Kind = MicaKind.Base };      // Light
SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };   // Dark

// Popovers (optional)
SystemBackdrop = new DesktopAcrylicBackdrop();
```

### Snap Layouts
- Window supports Windows 11 snap layouts natively
- Minimum size: 1024×768
- Title bar drag region: Excludes buttons, search field

### Display Scaling
- 100%, 125%, 150% tested
- Per-monitor DPI awareness (v2)
- Icons: Vector (FontIcon) or multi-scale PNG

### Touch / Pen
- 40×40px minimum touch targets
- Hover states also work on press (touch)
- Scroll viewers: `ScrollMode="Auto"`, `ZoomMode="Disabled"`

### Input Methods
- IME support in Smart Search (composition events)
- Touch keyboard auto-shows on text focus
- Pen: Hover = pointer, Press = click, Barrel button = right-click

---

## Asset Checklist

### Required Assets
- [ ] App Icon: 16, 24, 32, 48, 64, 128, 256px (PNG + ICO)
- [ ] Splash Screen: 620×300 (light/dark)
- [ ] Tile Icons: 150×150, 310×150, 310×310
- [ ] Favicon: 16, 32, 48px (for internal pages)
- [ ] Compass Rose Logo: SVG (scalable)

### Generated at Build
- [ ] Manifest (Package.appxmanifest)
- [ ] Prize (MSIX) / Portable ZIP
- [ ] Symbol files (.pdb)