# RealWeb changelog

## 0.1.1 Build 2 Experimental
- Build 1 live feedback: browser worked, but very slow and laggy.
- Replaced per-frame screenshot polling with Chromium CDP screencast events; ACK frames even when throttled.
- Binary stdout packets and bounded latest-frame slots replace Base64 frame lines; no backlog of old images.
- Added Eco / Balanced default / Smooth presets (15 / 30 / 45 approximate caps), bounded viewport size and resize debounce.
- Paused screencast when browser is hidden; resumed on show; coalesced mouse movement and used normalized coordinates.
- Removed per-frame title queries; navigation returns at commit rather than waiting for DOM content.
- Added CI smoke coverage for repeated screencast frames, pause, resized resume and binary protocol.
- Live performance is not yet measured. Protocol incompatible with Build 1; replace both plugin and helper together.

## 0.1.0 Build 1 Experimental
- Inspected Mono managed assembly metadata and app registration/taskbar construction IL.
- Implemented native HexOS app, taskbar and desktop registration through Harmony.
- Added real Chromium single-page renderer, basic navigation, input forwarding, isolated profile and restart.
- Added Windows GitHub Actions DLL and helper builds, Chromium smoke test, ZIP validation and SHA-256 manifest.
- Added installation, rollback, limitations and handoff instructions.
- Corrected compile target to .NET Standard 2.1 after initial CI reported CS1705 with Unity 2022 reference assemblies.
- User confirmed live browser works; reported severe lag. Superseded by Build 2 performance work.

## Planning
- Initial feasibility and scope notes.
