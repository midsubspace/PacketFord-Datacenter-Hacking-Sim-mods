# PacketFord RealWeb
**v0.1.0 Build 1 Experimental — source prototype; live game testing required.**

RealWeb is a separate native HexOS application that renders real Chromium web pages into the in-game window. Compass is not replaced or patched. Browser traffic is real host-machine traffic, not part of PacketFord's simulated internet.

## Build 1 scope
- Native app registration, start-menu entry, pinned taskbar button and desktop icon.
- Single real Chromium page with HTTP/S address/search, back, forward, refresh, home, clickable links, scrolling and basic keyboard input.
- Persistent isolated browser profile; helper process runs only after opening the app.
- Windows x64 only; BepInEx 5 Mono required. No paid assets or game assemblies used by CI.

[Install / rollback](INSTALL.md) · [Design and API evidence](DESIGN.md) · [Changelog](CHANGELOG.md) · [AI handoff](AI_HANDOFF.md) · [CI builds](https://github.com/midsubspace/PacketFord-Datacenter-Hacking-Sim-mods/actions/workflows/realweb.yml)

This is not yet a verified in-game browser. Video, audio, downloads, popups/new tabs, IME, clipboard, DRM and account sign-in are not supported or validated. Browser screenshots are limited to roughly six per second; no external browser window is intended. Use trusted sites only and avoid entering sensitive data until the prototype is tested.
