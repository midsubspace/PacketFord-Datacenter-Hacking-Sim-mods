# RealWeb 0.1.1 Build 2 Experimental — verification

Build 1 user feedback: browser works inside PacketFord, but is extremely slow and laggy. Build 2 replaces screenshot polling with event-driven Chromium screencast, binary latest-frame transport and rendering presets. Live Build 2 testing remains pending.

- Source commit: `dcf2804d949318feb3026fe32dd51c047c9dfd90`.
- [Windows run #3](https://github.com/midsubspace/PacketFord-Datacenter-Hacking-Sim-mods/actions/runs/52679210264): success; plugin compiled with zero warnings and errors, helper published, Chromium navigation/input, continuous screencast, binary frame protocol, pause and resized resume passed. ZIP validation and upload succeeded.
- [Artifact](https://github.com/midsubspace/PacketFord-Datacenter-Hacking-Sim-mods/actions/runs/52679210264/artifacts/18211376152): 230,606,475 bytes; outer ZIP SHA-256 `c7339397a25414bd97e65c0df74c5cd1c746a53a80f5a4e911d3bacc78fe7a4b`. CI package validation and GitHub metadata/logs verified; not independently downloaded or executed in game.

## Live retest
- Replace both old binaries and keep profile. Test Balanced, then Eco and Smooth.
- Compare actual game FPS and page responsiveness; status shows decoded changed frames/s, not game FPS.
- Test pages with animation and scrolling, input and hover, resize, minimize/restore, Compass and shutdown.
- If lag persists, distinguish browser compositor throughput from Unity JPEG decoding/texture upload and input command stalls. Do not mark stable or assert a measured FPS target before live results.
