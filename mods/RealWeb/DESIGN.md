# RealWeb design notes

## Product intent

An independent application inside PacketFord's simulated computer. The game's Compass browser and fictional sites should continue working unchanged.

## Provisional architecture (not validated)

1. Load an optional client-side mod through a compatible Unity mod loader.
2. Register or safely patch the in-game desktop app launcher and native window management.
3. Render browser pixels to a Unity-compatible surface and route keyboard, mouse, scroll and focus events in both directions.
4. Keep web browsing state separate from the game's existing simulation and saves.
5. Cleanly release browser processes and rendering resources on application shutdown.

## Required reverse engineering and tests

- Confirm actual game version and Mono/IL2CPP scripting backend.
- Determine usable loader, native method/type signatures, desktop app creation lifecycle and UI thread constraints.
- Check whether a render texture or compatible UI texture can display browser output.
- Evaluate browser process isolation, network permissions, site security and safe download handling.
- Test desktop icon, window movement/minimize, input focus, resolution scaling and game shutdown.
- Validate single-player and any networked session behavior before making multiplayer claims.

## Development state

Planning only; no code, CI build, binary, or runtime tests have been completed. Do not claim a working game browser.
