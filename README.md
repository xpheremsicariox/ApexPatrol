# ApexPatrol

LSPDFR plugin by PHEREM SICARIO. No libs folder, no committed DLLs.

## References (compile-time only)

- RAGE Plugin Hook SDK 1.124.0 — NuGet package reference, auto-restored
- RAGENativeUI 1.9.3 — NuGet package reference, auto-restored
- LSPDFR — referenced from your own GTA V install; set `GTA5_DIR` to your
  game folder before building

None of these files are committed to this repo or copied into the release.
The release ships `ApexPatrol.dll` (+ `.ini`) only.

## Player requirements

- GTA V (Legacy) with LSPDFR 0.4.9+ and RAGE Plugin Hook installed
- `RAGENativeUI.dll` 1.9.3 in the main GTA V folder
- `ApexPatrol.dll` goes in `Plugins\LSPDFR\`

Note: RAGENativeUI (for RAGE Plugin Hook / LSPDFR) is not NativeUI
(for ScriptHookVDotNet). They are different libraries.

## Build

`dotnet build -c Release` (net48, x64), with `GTA5_DIR` set.

- [Player response and scene interaction](docs/PLAYER-INTERACTION.md)


## Compatibility
- Built against ApexCommon 1.6.1+ (assembly identity `1.3.0.0`).
