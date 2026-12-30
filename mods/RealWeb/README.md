# RealWeb (proposed)

**Status:** Research / planned. No installable build exists yet.

Goal: add an optional, real web browser application inside the in-game desktop of PacketFord: Datacenter & Hacking Sim, without replacing the existing simulated Compass browser.

## Proposed milestones

- Research the game's app registration, desktop icon, window/taskbar management and input routing APIs.
- Establish loader/framework compatibility and create a safe, reversible integration prototype.
- Evaluate real embedded rendering (Chromium off-screen or an alternative) and its packaging, licensing, security, GPU and input constraints.
- Integrate address entry, navigation, links, scrolling and keyboard focus.
- Consider tabs, bookmarks, persistent data, audio and downloads only after basic navigation is proven.

## Important unknowns

The provided screenshot shows a desktop and simulated browser, but does not establish a public plugin registration API or confirm that Chromium can render inside this game. The correct mod loader, Unity build configuration, browser engine and rendering integration need verification. Complex sites, video, protected content and account sign-in are not guaranteed.

See [design notes](DESIGN.md) and [changelog](CHANGELOG.md).
