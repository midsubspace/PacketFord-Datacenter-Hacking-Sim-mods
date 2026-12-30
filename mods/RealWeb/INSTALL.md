# Install — RealWeb 0.1.1 Build 2 Experimental (Windows x64)

1. Back up game saves. Exit PacketFord. If upgrading from Build 1, delete only BepInEx/plugins/RealWeb and BepInEx/RealWebHost first. Keep BepInEx/config/RealWebProfile to preserve browser data. Install **both** Build 2 components; the binary wire protocol is incompatible with Build 1.
2. Install **BepInEx 5 Windows x64 Mono** from the official project release page: https://github.com/BepInEx/BepInEx/releases . Extract it to the game executable directory and launch once to generate the BepInEx folders. Check BepInEx/LogOutput.log for successful initialization. Do not install an IL2CPP package.
3. Download the successful RealWeb workflow artifact from https://github.com/midsubspace/PacketFord-Datacenter-Hacking-Sim-mods/actions/workflows/realweb.yml . The outer artifact contains an installable ZIP, standalone mod DLL and SHA256.txt. Extract the **inner** PacketFord-RealWeb ZIP into the game executable directory, merging the BepInEx folders. The DLL alone is insufficient.
4. Verify `BepInEx/plugins/RealWeb/PacketFord.RealWeb.dll` and `BepInEx/RealWebHost/RealWebHost.exe` exist. Keep the entire helper directory, including the hidden .playwright folder and browsers.
5. Launch, sit at the in-game computer, open RealWeb from taskbar, start menu or desktop. First start may take several seconds. Test example.com and a trusted site. The toolbar quality button cycles Balanced (30 cap), Smooth (45 cap), and Eco (15 cap). Try Eco if gameplay stutters; allow a short moment after resizing or switching presets. The status line shows changed frames decoded per second, not game FPS. Do not use valuable credentials in this experimental build.

## Troubleshooting
- Missing RealWeb icon: look for RealWeb lines in BepInEx/LogOutput.log; check the pinned taskbar.
- Black/white page: wait briefly, then use Restart. Preserve the complete helper folder. A sandbox error must be investigated; do not disable the sandbox as a workaround.
- Keyboard leaks into gameplay: stop using the browser and report the exact keys. Send the log and screenshots; remove personal browsing URLs or credentials first.
- CI browser smoke does not establish game compatibility. Live test single-player first. Keep this experimental.

## Rollback
Exit the game. Delete only BepInEx/plugins/RealWeb and BepInEx/RealWebHost. Optionally delete BepInEx/config/RealWebProfile (permanently removes all RealWeb web data). Leave other mods and original game files intact.
