# Security Model

## Threat Model

### Assets to Protect
1. **User Credentials**: Passwords, cookies, session tokens
2. **Browsing History**: URLs, titles, timestamps, visit counts
3. **Bookmarks/Reading List**: Personal data, potentially sensitive URLs
4. **Downloads**: Files with Mark-of-the-Web, potential malware
5. **Site Permissions**: Camera, microphone, location, notifications
6. **Settings**: Proxy, DNS, security preferences
7. **Internal State**: Tab groups, session data, form autofill

### Trust Boundaries

```
┌─────────────────────────────────────────────────────────────────────┐
│                        COMPASS PROCESS                               │
│  ┌───────────────────────────────────────────────────────────────┐  │
│  │                    NATIVE CODE (Trusted)                       │  │
│  │  • UI, Services, SQLite, Settings, Motion, Notifications     │  │
│  │  • Full filesystem access (user profile)                      │  │
│  │  • Windows Credential Locker / DPAPI                          │  │
│  └───────────────────────────────────────────────────────────────┘  │
│                              │                                      │
│         ┌──────────────────┼──────────────────┐                   │
│         ▼                  ▼                  ▼                   │
│  ┌─────────────┐   ┌─────────────┐   ┌─────────────┐             │
│  │ WebView2    │   │ WebView2    │   │ WebView2    │   ...       │
│  │ Tab 1       │   │ Tab 2       │   │ Private     │             │
│  │ (Renderer)  │   │ (Renderer)  │   │ (Renderer)  │             │
│  └─────────────┘   └─────────────┘   └─────────────┘             │
│         │                  │                  │                   │
│         └──────────────────┼──────────────────┘                   │
│                            ▼                                      │
│              ┌─────────────────────────┐                          │
│              │   Chromium Sandbox       │                          │
│              │   • Site Isolation       │                          │
│              │   • Process Per Site     │                          │
│              │   • GPU Process          │                          │
│              │   • Network Service      │                          │
│              └─────────────────────────┘                          │
└─────────────────────────────────────────────────────────────────────┘
```

### Attack Surface

| Surface | Risk | Mitigation |
|---------|------|------------|
| **Web Content → Native** | High | Strict message allow-list, origin validation, rate limiting |
| **Native → Web Content** | Medium | No privileged APIs injected, virtual host isolation |
| **Downloads** | High | MOTW preserved, no auto-execute, SmartScreen |
| **Extensions** | High | Not implemented in v1, WebView2 limited |
| **IPC** | Medium | JSON schema validation, no eval |
| **File System** | Low | Only `%LocalAppData%\Compass\`, no arbitrary paths |
| **Network** | Low | WebView2 handles all HTTP, no native network code |

---

## Security Controls

### 1. Chromium Sandbox (Inherited from WebView2)
- **Enabled**: Always, cannot be disabled
- **Site Isolation**: Per-site process isolation
- **Process Model**: Site-per-process (default)
- **GPU Process**: Sandboxed
- **Network Service**: Sandboxed
- **Verification**: `CoreWebView2EnvironmentOptions` defaults

### 2. SmartScreen & Safe Browsing
- **Reputation Check**: WebView2 built-in SmartScreen
- **Download Protection**: `DownloadStarting` event, `IsDangerous` flag
- **URL Reputation**: Navigation blocking for known malicious
- **User Override**: Warning page with "Proceed anyway" (logged)

### 3. Certificate Validation
- **System Trust Store**: Uses Windows certificate store
- **EV/OV Display**: Shows organization in security indicator
- **Error Pages**: Custom for `compass:`, WebView2 default for web
- **Pinning**: Not implemented (Chrome deprecated, not recommended)
- **CT Logs**: Enforced by Chromium

### 4. Content Security Policy (Internal Pages)
```html
<meta http-equiv="Content-Security-Policy" content="
    default-src 'self';
    script-src 'self' 'unsafe-inline';  /* Required for React-like patterns */
    style-src 'self' 'unsafe-inline';
    img-src 'self' data: blob:;
    font-src 'self' data:;
    connect-src 'self' https://api.compass.example.com;  /* Future sync */
    frame-src 'none';
    object-src 'none';
    base-uri 'self';
    form-action 'self';
">
```

### 5. Native Bridge (Internal Pages ↔ C#)

#### Message Format
```json
{
  "id": "msg_12345",
  "type": "action",
  "action": "navigate",
  "payload": { "url": "https://example.com" },
  "origin": "compass:start"
}
```

#### Allow-List (Server Side)
```csharp
private static readonly HashSet<string> AllowedActions = new()
{
    "navigate",
    "newTab",
    "closeTab",
    "bookmark",
    "historySearch",
    "settingsGet",
    "settingsSet",
    "downloadStart",
    "contentBlockerStats",
    "faviconGet"
};
```

#### Validation
```csharp
private bool ValidateMessage(CoreWebView2WebMessageReceivedEventArgs e)
{
    // 1. Origin check
    if (!e.Source.StartsWith("compass:")) return false;
    
    // 2. Parse JSON
    if (!JsonSerializer.Deserialize<BridgeMessage>(e.WebMessageAsJson, out var msg))
        return false;
    
    // 3. Schema validation
    if (msg.Type != "action" || !AllowedActions.Contains(msg.Action))
        return false;
    
    // 4. Rate limit (per tab)
    if (!_rateLimiter.TryAcquire(e.Source)) return false;
    
    return true;
}
```

### 6. Credential Storage

#### Windows Credential Locker (Preferred)
```csharp
// For passwords, autofill
var vault = new PasswordVault();
vault.Add(new PasswordCredential(
    resource: "compass://credentials",
    userName: username,
    password: password
));
```

#### DPAPI (Fallback)
```csharp
// For encryption keys, session tokens
var encrypted = ProtectedData.Protect(
    Encoding.UTF8.GetBytes(plaintext),
    entropy: null,
    scope: DataProtectionScope.CurrentUser
);
```

#### Never Store
- Plaintext passwords
- Encryption keys in source
- Session cookies in SQLite (WebView2 manages)
- Master password (no master password in v1)

### 7. Download Security

#### Mark-of-the-Web (MOTW)
```csharp
// Applied by WebView2 automatically
// ZoneIdentifier: 3 (Internet) or 4 (Untrusted)
// Preserved on file move/copy
```

#### SmartScreen Integration
```csharp
private void OnDownloadStarting(CoreWebView2DownloadStartingEventArgs e)
{
    var download = e.DownloadOperation;
    if (download.IsDangerous)
    {
        // Show warning toast
        _notificationService.ShowToast(new ToastNotification
        {
            Type = ToastType.Warning,
            Title = "Download Warning",
            Message = "This file may harm your computer.",
            Action = () => download.Continue(),
            ActionLabel = "Keep Anyway"
        });
        e.Handled = true; // Pause until user decides
    }
}
```

#### No Auto-Execute
- Downloads never auto-open
- "Open" button requires explicit click
- "Show in Folder" opens Explorer

### 8. Permission Model

#### Site Permissions (Per-Origin)
```csharp
public enum PermissionKind
{
    Camera, Microphone, Location, Notifications,
    Popups, Autoplay, Clipboard, Midi, Usb, Hid
}

public enum PermissionState { Allow, Block, Ask }
```

#### Prompt Handling
```csharp
private void OnPermissionRequested(CoreWebView2PermissionRequestedEventArgs e)
{
    var state = GetSitePermission(e.PermissionKind, e.Uri);
    e.State = state switch
    {
        PermissionState.Allow => CoreWebView2PermissionState.Allow,
        PermissionState.Block => CoreWebView2PermissionState.Deny,
        _ => CoreWebView2PermissionState.Default
    };
    
    if (state == PermissionState.Ask)
    {
        // Show native permission flyout
        ShowPermissionPrompt(e);
    }
}
```

### 9. Privacy Features

#### Tracking Prevention
- **Engine**: EasyList/EasyPrivacy rules via `WebResourceResponseReceived`
- **Blocking**: Cancel request before it leaves process
- **Reporting**: Per-site + aggregate counts in Privacy Report
- **No Fingerprinting**: Canvas, WebGL, AudioContext not blocked (breaks sites)

#### HTTPS-Only Mode
```csharp
private void OnNavigationStarting(CoreWebView2NavigationStartingEventArgs e)
{
    if (_settings.HttpsOnlyMode && e.Uri.StartsWith("http://"))
    {
        var httpsUrl = "https://" + e.Uri[7..];
        if (CanUpgrade(e.Uri))
        {
            e.Cancel = true;
            _webView.CoreWebView2.Navigate(httpsUrl);
        }
    }
}
```

#### Do Not Track
```csharp
// WebView2 default includes DNT header when enabled
// No additional native code needed
```

### 10. External Protocol Handling

```csharp
private void OnNewWindowRequested(CoreWebView2NewWindowRequestedEventArgs e)
{
    var uri = new Uri(e.Uri);
    
    // Known safe schemes
    if (uri.Scheme is "mailto" or "tel" or "sms")
    {
        e.Handled = true;
        Launcher.LaunchUriAsync(uri); // OS handler
        return;
    }
    
    // Custom schemes - require user confirmation
    if (!KnownSchemes.Contains(uri.Scheme))
    {
        e.Handled = true;
        ShowProtocolConfirmation(uri, e);
        return;
    }
}
```

### 11. Lookalike Domain Protection

```csharp
private bool IsLookalikeDomain(string url)
{
    var host = new Uri(url).Host;
    var known = new[] { "google.com", "microsoft.com", "apple.com", "github.com", "paypal.com" };
    
    foreach (var target in known)
    {
        if (IsHomograph(host, target) || IsTyposquat(host, target))
        {
            return true;
        }
    }
    return false;
}

private void ShowLookalikeWarning(string url)
{
    _notificationService.ShowToast(new ToastNotification
    {
        Type = ToastType.Warning,
        Title = "Possible Lookalike Domain",
        Message = $"The address {url} resembles a popular site. Verify before entering credentials.",
        Action = () => { /* Proceed anyway */ },
        ActionLabel = "Continue"
    });
}
```

---

## Security Checklist (Pre-Release)

### Native Code
- [ ] No `unsafe` code blocks
- [ ] No P/Invoke to untrusted DLLs
- [ ] All SQLite queries parameterized
- [ ] No dynamic code generation (`Assembly.Load`, `Expression.Compile`)
- [ ] DPAPI used for all secrets
- [ ] Credential Locker for passwords
- [ ] Input validation on all IPC messages
- [ ] Rate limiting on bridge
- [ ] Origin validation on bridge

### WebView2 Configuration
- [ ] `BrowserExecutableFolder` not set (uses system Evergreen)
- [ ] `AllowSingleSignOnUsingOSPrimaryAccount = false`
- [ ] `ExclusiveUserDataFolderAccess = true`
- [ ] `AreDevToolsEnabled` gated by settings
- [ ] `AreDefaultScriptDialogsEnabled = true`
- [ ] `AreDefaultContextMenusEnabled = true`
- [ ] `IsScriptEnabled = true` (required)
- [ ] `IsWebMessageEnabled = true` (for internal pages only)

### Network
- [ ] No native HTTP clients for web content (WebView2 only)
- [ ] Internal pages: `connect-src 'self'` only
- [ ] No hardcoded API keys
- [ ] Certificate validation uses system store
- [ ] No certificate pinning (not recommended)

### Downloads
- [ ] MOTW preserved
- [ ] No auto-execute
- [ ] SmartScreen warning for dangerous
- [ ] `IsDangerous` flag checked
- [ ] Extension allow-list for auto-open (empty in v1)

### File System
- [ ] All writes to `%LocalAppData%\Compass\`
- [ ] No user-supplied paths executed
- [ ] SQLite journal_mode = WAL
- [ ] Backup/restore validates checksums

### Updates
- [ ] WebView2 Evergreen auto-updates via Windows Update
- [ ] App updates: Signed MSIX or GitHub Releases with SHA256
- [ ] No auto-update in v1 (manual only)
- [ ] Warning if WebView2 runtime outdated

### Testing
- [ ] Bridge fuzzing (malformed JSON, oversized, wrong origin)
- [ ] Download malware samples (EICAR, benign)
- [ ] Certificate error pages (expired, self-signed, wrong host)
- [ ] Permission prompt spoofing attempts
- [ ] SQL injection via bookmark/title fields
- [ ] XSS in internal pages (CSP blocks inline scripts)

---

## Incident Response

### Data Breach (Local)
1. User reports compromised credentials
2. Clear Credential Locker entries for affected origins
3. Clear cookies/site data via `CoreWebView2.CookieManager`
4. Reset profile if needed

### Vulnerability in WebView2
1. Monitor Microsoft Security Bulletins
2. WebView2 Evergreen updates automatically
3. If critical: advise users to run Windows Update
4. Ship app update if workaround needed

### Malicious Extension (Future)
1. Disable extension system via settings
2. Remove extension files from profile
3. Report to Microsoft Store (if distributed)

---

## Compliance

| Standard | Status | Notes |
|----------|--------|-------|
| **GDPR** | Compliant by design | No personal data leaves device, export/delete supported |
| **CCPA** | Compliant by design | Same as GDPR |
| **SOC 2** | N/A | Local-only app, no service |
| **ISO 27001** | N/A | Local-only app |
| **Windows App Certification** | Target | Microsoft Store requirements |

---

## Security Documentation for Users

### About Page (`compass:about`)
> **Security & Privacy**
> - Compass uses Microsoft WebView2 (Chromium) for rendering. All sandboxing, site isolation, SmartScreen, and certificate validation are provided by Chromium and kept up-to-date via Windows Update.
> - Your browsing data (history, bookmarks, passwords) stays on your device. Compass does not collect telemetry, usage data, or send any information to external servers.
> - Passwords are encrypted using Windows DPAPI/Credential Locker. No master password is used in v1.0.
> - Downloads preserve Mark-of-the-Web and are scanned by SmartScreen. Files are never auto-executed.
> - Content blocking uses EasyList/EasyPrivacy rules downloaded from the maintainers' official URLs. No browsing data is sent to list providers.
> - This is an independent application with no affiliation with Apple Inc. "Safari" and the compass logo are trademarks of Apple Inc.