<p align="center"><img src="assets/MenuBanner.png" alt="ApexPatrol — Living Patrol AI" width="100%"></p>

# ApexPatrol

Living patrol AI for GTA V LSPDFR by PHEREM SICARIO.

## References (compile-time only)

- RAGE Plugin Hook SDK 1.124.0 — NuGet package reference, auto-restored
- RAGENativeUI 1.9.3 — NuGet package reference, auto-restored
- LSPDFR — clean-room compile-only reference signatures; players supply their own LSPDFR install
- ApexCommon 1.6.1 — compile-time reference in `libs/` (only ApexCommon lives there)

Third-party DLLs are not committed or shipped. Tester ZIP ships ApexPatrol.dll, config, and INSTALLME only.

## Player requirements

- GTA V (Legacy) with LSPDFR 0.4.9+ and RAGE Plugin Hook installed
- `ApexCommon.dll` 1.6.1+ and `RAGENativeUI.dll` 1.9.3 in the main GTA V folder
- `ApexPatrol.dll` goes in `Plugins\LSPDFR\`

Note: RAGENativeUI (for RAGE Plugin Hook / LSPDFR) is not NativeUI
(for ScriptHookVDotNet). They are different libraries.

## Build

`dotnet build -c Release` (net48, x64).

- [Player response and scene interaction](docs/PLAYER-INTERACTION.md)


## Compatibility
- Built against ApexCommon 1.6.1+ (assembly identity `1.3.0.0`).

## License

Copyright (c) 2026 PHEREM SICARIO. Licensed under the GNU General Public License v3.0 — see [LICENSE](LICENSE). Released forks must provide their source under GPL-3.0.
