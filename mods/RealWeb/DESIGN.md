# RealWeb design — Build 2 performance update

Build 1 details below are retained as historical integration evidence. Build 2 replaces frame polling and transfer, not the HexOS hooks.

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

## Build 2 stream architecture
- Playwright CDP Page.startScreencast (JPEG) and Page.screencastFrame events; acknowledge every frame, including drops. No repeated screenshot requests or per-frame title RPC.
- CDP itself still emits Base64; decode only accepted frames in the helper. The helper-to-Unity transfer is binary: one byte kind, little-endian int32 payload length, UTF-8 control or JPEG payload. Shared Wire.cs verifies packet bounds. Build 1 and 2 must not be mixed.
- Stdio output worker with bounded text messages and exactly one latest-frame slot; Unity background reader similarly overwrites a single frame reference. Unity decodes at most one frame per Update. No idle static-image polling.
- Eco 15 / 640x400 / quality 48; Balanced 30 / 960x600 / quality 60; Smooth 45 / 1280x800 / quality 70. Cap is approximate (not a gameplay benchmark); actual stream cadence depends on Chromium/compositor, page changes and Unity FPS. Viewport scales down preserving aspect ratio where possible. Lower viewport dimensions can alter page layout. Resize changes debounced 220ms.
- Pointer positions normalized to current viewport; hover events coalesced, wheel uses current mouse location; native input remains unchanged. Navigation waits for Commit and title/location events are separate from capture.
- Pause screencast when hidden; retain page/profile. Browser may still perform network/background work. Game thread still decodes JPEG and uploads textures; no claim of zero-copy, GPU shared textures or 30 FPS achieved in-game.
- Smoke test exercises real Chromium animation, at least three frames, input, binary packet round trip, stop and resized resume. Live game retest must measure perceived responsiveness, game FPS and click/scroll/resize alignment.
