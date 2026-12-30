# Development guidelines

1. Keep each PacketFord mod in its own `mods/<Name>/` directory, with independently tracked versions and changelogs.
2. Store build scripts and documentation in Git. Do not upload original game assemblies, assets, or extracted proprietary material.
3. Keep exploratory prototypes labeled **Experimental**. Do not call them stable without successful in-game testing.
4. Include installation, rollback and troubleshooting instructions with every distributable build.
5. Check game version, Unity scripting backend (Mono vs. IL2CPP), target framework, mod-loader compatibility, and actual method signatures before claiming integration works.
6. Do not assume multiplayer safety. Browser networking, native processes, and host/client behavior require explicit validation.
7. Preserve original game files wherever practical. Keep third-party libraries and license notices compliant.
8. Track discoveries and unresolved work in each mod's design notes for continuity.
