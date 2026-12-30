# RealWeb Build 1 verification

**Version:** 0.1.0 Build 1 Experimental — CI passed; live game test pending.

- Build source commit: `bd7272102a25b0dd1e57ad1b9606381337688383`
- [Initial run #1](https://github.com/midsubspace/PacketFord-Datacenter-Hacking-Sim-mods/actions/runs/52676780249): failed CS1705 because Unity reference modules require .NET Standard 2.1; fixed target and ZIP path. Actual supplied netstandard.dll also reports 2.1.0.0.
- [Successful run #2](https://github.com/midsubspace/PacketFord-Datacenter-Hacking-Sim-mods/actions/runs/52676957599): Windows runner compiled DLL (0 warnings, 0 errors), published self-contained helper, installed Chrome Headless Shell 161.0.8219.4, passed Chromium navigation/input/JPEG smoke test, verified DLL/helper/browser paths inside install ZIP and uploaded artifact.
- [Artifact](https://github.com/midsubspace/PacketFord-Datacenter-Hacking-Sim-mods/actions/runs/52676957599/artifacts/18210007129): 230,592,370 bytes; uploaded artifact SHA-256 `d6834094354cda3133ce9cac42773eb0178ec34e96dea5157f07a1b28bcde0d5`. Expires January 28, 2027 at 10:13 PM Central (GitHub UTC January 29, 04:13). CI checked the inner ZIP; artifact metadata and logs were verified; archive was not independently downloaded and executed.

## Live test checklist
- [ ] BepInEx 5 Mono loads on the installed game.
- [ ] RealWeb icon/start menu/taskbar/window works.
- [ ] Browser rendered page, real URL, click, scroll and keyboard work.
- [ ] Back/forward/reload, resize/minimize/restore, restart, shutdown and profile behavior work.
- [ ] Compass and normal game input remain unaffected.
- [ ] No unwanted behavior in multiplayer (if tested).

Do not mark stable until the user confirms a live game test. The CI smoke test is independent of Unity.
