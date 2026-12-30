# RealWeb Build 1 design

## Inspected build
User-provided Managed ZIP; `TheHacking.Runtime.dll` SHA-256:
`e977eb83e9d4db973b763bdc2c5e6e61aa741c2271df9d1d18175902b1c652e4`.
Managed IL method bodies, mscorlib and Unity modules strongly support a Mono player. Exact Unity/player version, Windows architecture and loader injection cannot be verified from Managed alone.

Observed signatures and call order (metadata and IL inspected privately):
- `TheHacking.UI.HexOSController.Start()` initializes desktop/window manager, calls `RegisterApps()`, then `BuildTaskbar()`, creates start menu and desktop icons, calls `DesktopIcons.LoadLayout()`, and subscribes `WindowManager.Changed` to `RefreshTaskbar()`.
- `Register(string id, string title, Texture2D icon, string contentName, Rect rect, bool pinned) -> AppEntry` locates a named desktop element, creates a native window and appends to the app list. It derives Name/Keywords from localization keys; set both explicitly for our custom ID.
- `AppEntry` fields: Id, Name, Keywords, Icon, Window, Pinned, InStartMenu, TaskbarButton, Locked.
- `WindowManager.Create(string id, string title, Texture2D icon, VisualElement content, Rect defaultRect, Vector2 minSize) -> OsWindow`; Open, Focus and ToggleFromTaskbar take OsWindow. OsWindow has IsVisible, IsOpen, IsMinimized, Opened, Closed, Root and Body.
- `DesktopIcons.Add(string id, string label, Texture2D icon, Action open)`; LoadLayout and Refresh available.
- `HexOSController.OpenApp(AppEntry)` closes start menu and calls native WindowManager.Open. `IsDesktopVisible` is a bool property.
- `OnAnyKeyDown(KeyDownEvent)` forwards key activity into game logic; prefix suppresses this only for the RealWeb UI target. Unity UI Toolkit pointer/key/wheel events are forwarded to the helper.
- `RefreshTaskbar()` loops app entries, assumes native taskbar buttons exist; registration occurs before BuildTaskbar rather than rebuilding existing taskbar and duplicating handlers.

## Implementation
Harmony postfix on RegisterApps inserts a mod-owned VisualElement into the native apps container, invokes Register and overrides untranslated label/keywords. Start postfix adds a desktop icon after native icon initialization. Existing window manager handles resize, minimize, focus and close. No game assets are copied or modified. The plugin compiles against publicly available Unity/BepInEx reference packages, with game access via reflection. No game DLL is needed on a public runner.

Chromium is driven by Microsoft Playwright in a separate self-contained .NET Windows x64 helper. The helper renders headless viewport JPEGs, and the plugin decodes them on Unity's main thread into a UI Toolkit Image. A bounded stdin queue and background reader/writer keep browsing I/O out of the game loop. No port is opened. One page, approximately six requested frames/sec, capped viewport 1600x1000. Mouse positions map to the last decoded frame; page keyboard receives text and special keys. Chromium launcher has sandbox enabled, HTTPS errors not ignored and downloads/popups disabled. Private profile lives in BepInEx/config/RealWebProfile. RealWeb can access real network resources accessible to the user's machine; this is not a network isolation or anonymous browsing product. Closing/minimizing stops frame requests, but retains the browser context until controller destruction or restart.

## Verification / gaps
Static signatures verified; runtime hook order, game UI event propagation, DPI, keyboard shortcuts, focus, layout, sandbox behavior, performance and multiplayer remain unverified. CI builds and tests the helper separately, not Unity/game execution. An update may change private APIs. Multiple simultaneous HexOS controllers sharing the same profile are not supported. Restart delays relaunch to allow profile cleanup. Browser not suitable for DRM, streaming or sensitive logins at this stage. No stable label.
