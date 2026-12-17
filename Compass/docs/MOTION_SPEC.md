# Motion Specification

## Overview

Compass uses a **shared motion engine** (`MotionService`) that provides spring physics, easing, FLIP transitions, and staggered sequences. All animations are **state-driven** — they reflect real browser state, never play decoratively.

### Core Principles
1. **Single Ticker**: One `DispatcherTimer` at 60fps, stops when no springs active
2. **Compositor-Friendly**: Prefer `transform` and `opacity` only
3. **Reduced Motion First**: OS setting + app override, spatial → fade
4. **No Jank**: Integrated GPU target, avoid large backdrop blur
5. **Accessible**: Focus visible, screen reader announcements, no motion-only state

---

## Motion Tokens

### Durations
| Token | Value | Use Case |
|-------|-------|----------|
| `--duration-instant` | 0ms | Reduced motion instant |
| `--duration-ultra-fast` | 80ms | Button press, ripple |
| `--duration-fast` | 120ms | Hover, focus ring |
| `--duration-normal` | 180ms | Standard transitions |
| `--duration-medium` | 240ms | Toggles, menus, toasts |
| `--duration-slow` | 320ms | Card movement, panel slides |
| `--duration-very-slow` | 480ms | Complex sequences |
| `--duration-theme` | 600ms | Theme wipe, full-screen |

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

### Spring Configs (Code)
```csharp
// Default - most interactions
public static readonly SpringConfig Default = new(Stiffness: 170, Damping: 26, Mass: 1);

// Gentle - panel slides, theme transitions
public static readonly SpringConfig Gentle = new(Stiffness: 120, Damping: 20, Mass: 1);

// Snappy - button press, toggles, checkmarks
public static readonly SpringConfig Snappy = new(Stiffness: 280, Damping: 30, Mass: 1);
```

### Gesture Thresholds
| Threshold | Value | Use Case |
|-----------|-------|----------|
| `--swipe-threshold` | 50px | Swipe actions, tab close |
| `--drag-threshold` | 8px | Drag vs click |
| `--max-rotation` | 12° | Velocity tilt |
| `--magnetic-distance` | 40px | Magnetic buttons |

### Reduced Motion Behavior
```csharp
public enum ReducedMotionBehavior
{
    FadeOnly,      // Spatial → 150ms cross-fade
    Instant,       // All animation disabled
    Minimal        // Only essential (focus, loading)
}
```

---

## Animation Catalog

### Part 7: 20 Core Interactions

#### 1. Dark Mode Wipe
- **Trigger**: Theme toggle in Settings / Toolbar overflow
- **Animation**: Circular reveal from trigger center
- **Duration**: 600ms (theme), 300ms (reduced)
- **Easing**: `--ease-spring`
- **Implementation**: `EllipseGeometry` clip on root, animate `RadiusX/Y` from 0 to diagonal

#### 2. Number Odometer
- **Use**: Privacy Report counters, tab count, find matches
- **Animation**: Digits roll up/down independently
- **Duration**: 300ms per digit, staggered 50ms
- **Easing**: `--ease-out-back`
- **Implementation**: `TranslateTransform.Y` on digit stack

#### 3. Text Decode
- **Use**: Start Page greeting, Privacy Report headline
- **Animation**: Characters scramble → resolve
- **Duration**: 800ms total
- **Easing**: Custom per-character delay

#### 4. Drag Lift
- **Use**: Tabs, bookmarks, Favorites, Reading List, Tab Groups
- **Animation**: Scale 1.02, elevation 3, opacity 0.9
- **Duration**: 120ms lift, 200ms settle
- **Easing**: `--ease-out-back` (lift), `--ease-spring` (settle)
- **Placeholder**: Ghost element at original position

#### 5. Avatar Fan-Out
- **Use**: Profile switcher
- **Animation**: Avatars arc from center, scale + rotate
- **Duration**: 400ms
- **Easing**: `--ease-out-elastic`
- **Stagger**: 60ms per avatar

#### 6. Toast Stack
- **Use**: All notifications (download, blocked popup, permission, undo)
- **Entry**: Slide from right (350ms, spring) + fade
- **Exit**: Slide right (250ms, ease-in) + fade
- **Stack**: Max 5 visible, older push up (spring)
- **Undo Variant**: Progress bar counts down, auto-dismiss

#### 7. Swipe Actions
- **Use**: History, Reading List, Downloads rows
- **Animation**: Reveal action buttons on horizontal swipe
- **Threshold**: 50px for action commit
- **Spring Back**: `--ease-out-back` if released early
- **Touch/Pen**: Supported, vertical scroll never blocked

#### 8. Checkmark Draw
- **Use**: Bookmark saved, download complete, password saved, Reading List added
- **Animation**: SVG stroke-dashoffset 100 → 0
- **Duration**: 250ms
- **Easing**: `--ease-out-cubic`
- **Trigger**: Only after operation succeeds (await)

#### 9. Carousel Depth
- **Use**: Start Page Favorites, Reading List carousel
- **Animation**: 3D perspective, center item scale 1.0, sides 0.85
- **Navigation**: Arrow keys, swipe, auto-advance (5s)
- **Depth**: `rotateY(±15deg) translateZ(20px)`

#### 10. Delete Collapse
- **Use**: Close tab, delete bookmark, delete history entry
- **Animation**: Scale X → 0, neighbors reflow (FLIP)
- **Duration**: 180ms
- **Easing**: `--ease-in-cubic`
- **Undo**: Toast with "Undo", reverse animation on click

#### 11. Toggle Squash
- **Use**: All settings switches
- **Animation**: Knob stretches (scale X 1.3), track color morph
- **Duration**: 180ms
- **Easing**: `--ease-out-back`
- **A11y**: `aria-pressed`, keyboard (Space/Enter), screen reader

#### 12. Hold to Confirm
- **Use**: Clear all history, delete profile, remove all passwords
- **Animation**: Circular progress ring fills on hold
- **Duration**: 1500ms hold
- **Cancel**: Release early → ring drains (300ms)
- **Action**: Fires exactly once on complete

#### 13. Magnetic Button
- **Use**: Start Page CTAs, onboarding primary buttons
- **Animation**: Button attracts cursor within 40px radius
- **Effect**: Subtle scale + glow follow
- **Mouse Only**: No effect on touch/pen

#### 14. Tab Pill Glide
- **Use**: Sidebar section switcher, Reader theme picker, Settings tabs
- **Animation**: Leading edge moves first, trailing follows
- **Duration**: 220ms
- **Easing**: `--ease-spring`
- **Implementation**: FLIP on pill background element

#### 15. Skeleton Handoff
- **Use**: Start Page tiles, History search results, Reader loading
- **Animation**: Shimmer (1.5s loop) → content cross-fade (200ms)
- **Failure**: Skeleton → error state (shake + red border)
- **Empty**: Skeleton → empty state illustration
- **Out of Order**: Each item resolves independently

#### 16. Button to Progress
- **Use**: Download button, "Save as PDF", "Export Bookmarks"
- **States**: Idle → Progress (morph width) → Success/Error
- **Progress**: Real progress from operation
- **Error**: Shake + retry button
- **Success**: Checkmark draw → icon

#### 17. Origin-Aware Menu
- **Use**: Share, Page Settings, Downloads, Context menus
- **Animation**: Scale from trigger center (FLIP)
- **Flip**: Auto-flip at screen edges (top/bottom/left/right)
- **Duration**: 200ms
- **Easing**: `--ease-out-back`

#### 18. Search Expand
- **Use**: Find on Page, Sidebar search, Tab Overview search, History search
- **Animation**: Icon → full input field (width + padding)
- **Duration**: 180ms
- **Easing**: `--ease-spring`
- **Focus**: Auto-focus on expand

#### 19. Velocity Tilt
- **Use**: Tab Overview drag, tear-off preview
- **Animation**: Rotation proportional to drag velocity
- **Max**: ±12°
- **Settle**: Spring back to 0° (300ms, `--ease-out-back`)
- **Reduced Motion**: Disabled

#### 20. Liquid Heart
- **Use**: Favorite button (bookmark to Favorites)
- **Animation**: Heart fills with liquid, ripples, settles
- **States**: Empty → Filled → Empty
- **Duration**: 400ms fill, 300ms drain
- **Easing**: Custom fluid simulation (simplified: scale + mask)

---

### Part 8: Additional Interactions

| # | Interaction | Browser Use | Duration | Easing |
|---|-------------|-------------|----------|--------|
| 1 | Shared Element Transition | Tab thumbnail → page | 350ms | `--ease-spring` |
| 2 | Sidebar Collapse Reflow | Sidebar + content | 240ms | `--ease-spring` |
| 3 | Sticky Header Morph | Internal pages | 200ms | `--ease-out-cubic` |
| 4 | Blur-on-Scroll Toolbar | Web content scroll | 150ms | `--ease-out-cubic` |
| 5 | Bottom Sheet | Tab Groups, Downloads (narrow) | 300ms | `--ease-spring` |
| 6 | Card Stack Switcher | Touch tab switcher | 250ms | `--ease-out-back` |
| 7 | Dock Magnification | Favorites bar icons | Continuous | `--ease-out-cubic` |
| 8 | Floating Labels | Settings, forms | 150ms | `--ease-out-cubic` |
| 9 | Character Counter Ring | Bookmark title/note | 200ms | `--ease-out-cubic` |
| 10 | Caret Glow / Smooth Caret | Smart Search, inputs | Continuous | `--ease-out-cubic` |
| 11 | Autocomplete Expand | Smart Search suggestions | 200ms | `--ease-spring` + stagger |
| 12 | Inline Validation Morph | URL, import paths | 200ms | `--ease-out-back` |
| 13 | Password Reveal | Dots → chars (sequential) | 300ms | `--ease-out-cubic` |
| 14 | Shake on Error | Invalid URL, wrong password | 400ms | `--ease-out-elastic` |
| 15 | Rubber-band Overscroll | Internal lists, Tab Overview | Continuous | `--ease-out-cubic` |
| 16 | Pull to Refresh | Internal pages | 300ms | `--ease-out-back` |
| 17 | Ripple / Press Glow | Touch feedback | 200ms | `--ease-out-cubic` |
| 18 | Confetti Burst | Milestones (opt-in) | 800ms | Custom |
| 19 | Undo Morph | Closed tab → toast | 350ms | `--ease-spring` |
| 20 | Shimmer Text | "Preparing Reader..." | 1.5s loop | `--ease-in-out-cubic` |
| 21 | Morphing Icons | Reload↔Stop, menu↔close | 150ms | `--ease-out-back` |
| 22 | Count-up on Scroll | Privacy Report totals | 800ms | `--ease-out-cubic` |
| 23 | Reorder Gap | Tabs, bookmarks drag | Continuous | `--ease-spring` |
| 24 | Accordion Stagger | Settings, folders | 300ms | `--ease-spring` + stagger |
| 25 | Pin/Fly-to | Pin tab, add bookmark | 400ms | `--ease-out-back` |
| 26 | Aurora Background | Start Page (opt-in) | 20s loop | Custom shader |
| 27 | Focus Ring Glide | Keyboard navigation | 150ms | `--ease-spring` |
| 28 | Press Scale | Cards, thumbnails | 80ms | `--ease-out-cubic` |
| 29 | Context Menu Blur | Dim background | 150ms | `--ease-out-cubic` |
| 30 | Live Waveform | Audio tabs | Real-time | N/A |

---

## Implementation Details

### MotionService API
```csharp
public interface IMotionService
{
    MotionConfig Config { get; }
    bool IsReducedMotion { get; }
    double GlobalSpeedMultiplier { get; set; }
    event EventHandler ReducedMotionChanged;
    
    SpringAnimation CreateSpring(SpringConfig config);
    EasingAnimation CreateEasing(EasingConfig config);
    FlipAnimation CreateFlip(FlipConfig config);
    StaggeredAnimation CreateStagger(StaggerConfig config);
    void StopAllAnimations();
}
```

### SpringAnimation
```csharp
public class SpringAnimation : Animation
{
    public double CurrentValue { get; }
    public double TargetValue { get; set; }
    public bool IsAtRest { get; }
    
    public SpringAnimation FromTo(double from, double to, SpringConfig config);
    public void SetTarget(double target);
    // Updates on 60fps ticker
}
```

### EasingAnimation
```csharp
public class EasingAnimation : Animation
{
    // Wraps Storyboard/DoubleAnimation
    // For simple property animations
}
```

### FlipAnimation
```csharp
public class FlipAnimation : Animation
{
    // First/Last/Invert/Play
    // Captures element rect before/after layout change
    // Animates transform to bridge
}
```

### StaggeredAnimation
```csharp
public class StaggeredAnimation : Animation
{
    // Runs sequence of actions with delay
    // Each item: delay = index * staggerDelay
}
```

---

## Reduced Motion Implementation

### Detection
```csharp
// OS Setting
var uiSettings = new UISettings();
bool systemReduced = !uiSettings.AnimationsEnabled;

// App Override
bool appReduced = _settings.ReducedMotion;

// Combined
IsReducedMotion = systemReduced || appReduced;
```

### Behavior Mapping
| Normal | Reduced (FadeOnly) | Reduced (Instant) |
|--------|-------------------|-------------------|
| Spring (300ms) | Fade (150ms) | Instant (0ms) |
| Slide (240ms) | Fade (150ms) | Instant |
| Scale (180ms) | Fade (150ms) | Instant |
| Rotate (200ms) | None | None |
| Stagger (50ms/item) | Simultaneous | Simultaneous |
| Shimmer | Static | Static |
| Confetti | None | None |
| Velocity Tilt | None | None |

### Code Pattern
```csharp
var duration = _motionService.IsReducedMotion ? 150 : 300;
var easing = _motionService.IsReducedMotion ? EasingFunctionNames.EaseOut : "Spring";

if (_motionService.Config.ReducedMotionBehavior == ReducedMotionBehavior.Instant)
{
    duration = 0;
    // Set final state directly
}
```

---

## Performance Requirements

| Metric | Target |
|--------|--------|
| **Frame Rate** | 60fps sustained (no drops) |
| **GPU Memory** | < 50MB for animations |
| **CPU (idle)** | < 1% when no animations |
| **Ticker** | Stops within 100ms of last spring completing |
| **Startup** | No animation blocking first paint |
| **Tab Switch** | < 16ms overhead |
| **Reduced Motion** | Zero transform animations |

### Optimization Techniques
1. **Transform Only**: `translate`, `scale`, `rotate`, `opacity`
2. **Will-Change**: Set on animating elements, remove after
3. **Layer Promotion**: `UIElement.CacheMode = new BitmapCache()` for complex
4. **Batch Reads/Writes**: Separate measurement from mutation
5. **Virtualize Lists**: Only animate visible items
6. **Debounce Gestures**: 60ms exponential filter on drag

---

## Testing Motion

### Unit Tests
```csharp
[Fact]
public void Spring_Settles_At_Target()
{
    var spring = _motion.CreateSpring(SpringConfig.Default);
    spring.FromTo(0, 100).Start();
    _ticker.Advance(TimeSpan.FromSeconds(2));
    Assert.Equal(100, spring.CurrentValue, 0.01);
}

[Fact]
public void ReducedMotion_Uses_Fade_Duration()
{
    _settings.ReducedMotion = true;
    var duration = _motion.GetDuration("theme");
    Assert.Equal(150, duration);
}
```

### Visual Regression
- Screenshots at keyframes (0%, 25%, 50%, 75%, 100%)
- Compare against Safari reference videos
- Test at 100%, 125%, 150% scaling
- Test light/dark themes

### Accessibility Tests
- [ ] Narrator announces toast, dialog, loading
- [ ] Focus visible at all times (ring glide)
- [ ] Reduced motion: no spatial, all features work
- [ ] High contrast: borders visible, focus 3px
- [ ] Keyboard: all interactions reachable

---

## Migration from Safari Reference

| Safari | Compass | Notes |
|--------|---------|-------|
| `CASpringAnimation` | Custom spring on ticker | Same physics params |
| `UIViewPropertyAnimator` | `Storyboard` + `EasingFunction` | WinUI equivalent |
| `CATransaction` | `DispatcherTimer` ticker | Frame-aligned |
| `UISpringTimingParameters` | `SpringConfig` struct | Stiffness/Damping/Mass |
| `prefersReducedMotion` | `UISettings.AnimationsEnabled` | Same intent |
| `UIView.animateKeyframes` | `StaggeredAnimation` | Sequence with delays |