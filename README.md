# PacketFord: Datacenter & Hacking Sim Mods

Community mod development repository for **PacketFord: Datacenter & Hacking Sim**.

## Projects

| Project | Goal | Status |
| --- | --- | --- |
| [RealWeb](mods/RealWeb/README.md) | A real web browser accessible from the in-game computer | 0.1.1 Build 2 Experimental — performance retest pending |

## Repository layout

- `mods/<ModName>/`: isolated source and project documentation for each mod.
- `docs/`: shared design notes and development guidance.
- `CHANGELOG.md`: repository-level changes.

Each mod should have its own version, changelog, installation instructions and compatibility notes. Experimental work must be marked experimental until tested in-game.

## Safety and distribution

- Do not commit the game's original DLLs, Managed directory, purchased assets, or other proprietary game files.
- Keep code and dependencies legally distributable; verify third-party licensing before releases.
- Test with backed-up saves; mods may break after game updates.
- No stable release exists yet; in-game compatibility requires live testing.

This is an unofficial community project and is not affiliated with the game's developer.
