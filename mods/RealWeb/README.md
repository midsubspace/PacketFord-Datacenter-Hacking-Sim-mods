# PacketFord RealWeb
**v0.1.1 Build 2 Experimental — performance update; live game retest required.**

Build 1 was confirmed working inside PacketFord by the user, but browsing was very slow and laggy. Build 2 replaces screenshot polling with a continuous Chromium screencast, binary transport and newest-frame-only buffering. No proprietary game files are distributed.

## Performance presets
| Preset | Target update cap | Maximum browser viewport | JPEG quality |
|---|---:|---:|---:|
| Eco | 15 FPS | 640×400 | 48 |
| Balanced (default) | 30 FPS | 960×600 | 60 |
| Smooth | 45 FPS | 1280×800 | 70 |

The browser sends frames when content changes, not constantly on static pages. The status bar reports decoded updates/s, not the game's FPS. Targets are approximate, not measured gameplay performance. Try Eco first if the game still stutters. Reduced viewport resolution can change responsive website layout. Browser frames still require JPEG decoding on Unity's main thread.

RealWeb remains a single Chromium page in the native HexOS window; HTTP/S address/search, navigation, links, scroll and keyboard remain supported. Compass is unchanged. Existing separate browser profile is retained. Hidden windows stop screencast delivery. Video/audio/DRM, tabs, downloads, popups, IME and sensitive sign-in are not validated.

[Install / rollback](INSTALL.md) · [Design and API evidence](DESIGN.md) · [Changelog](CHANGELOG.md) · [AI handoff](AI_HANDOFF.md) · [CI builds](https://github.com/midsubspace/PacketFord-Datacenter-Hacking-Sim-mods/actions/workflows/realweb.yml)
