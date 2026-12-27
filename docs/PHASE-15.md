# Phase 15 — Build and tester packaging

Source review verified the pinned NuGet packages RagePluginHook 1.124.0 and RAGENativeUI 1.9.3 exist. The repository contains an ApexCommon PE binary with expected API name strings, including the 1.6.0 version string. This is a preliminary inspection, not a signature or assembly compatibility test. The LSPDFR entry class follows the existing ApexTactics and official LSPDFR example Main : Plugin pattern. System.Drawing and Microsoft.CSharp references are explicit for UI and dynamic native binding.

Local Windows build (requires .NET SDK and .NET Framework 4.8 Developer Pack):
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Package.ps1 -Gta5Dir "C:\Games\Grand Theft Auto V"

Alternatively pass -LspdfrPath and -CommonPath to point at authorized references. The script validates assembly identity and ApexCommon file version, compiles x64 net48, stages only the ApexPatrol DLL and configuration/model folders, checks ZIP contents and writes a SHA256 checksum. It removes stale/failing packages and never installs into the game automatically.

Hosted build: after merging this PR, open Actions > ApexPatrol Windows build > Run workflow. The existing LSPDFR_REFERENCE_URL secret must point to an authorized private HTTPS reference. No third-party DLLs in repository or release. This workflow remains manual; no automatic builds on PRs or pushes.

Expected ZIP:
    INSTALLME.md
    Grand Theft Auto V/Plugins/LSPDFR/ApexPatrol.dll
    Grand Theft Auto V/Plugins/LSPDFR/ApexPatrol/ApexPatrol.ini
    Grand Theft Auto V/Plugins/LSPDFR/ApexPatrol/Peds/*
    Grand Theft Auto V/Plugins/LSPDFR/ApexPatrol/Vehicles/*

Build status: not compiled. The connected GitHub tool cannot start a new workflow or inspect secret availability, and this environment has no Windows compiler/game installation. No DLL or tester ZIP has been generated. A successful build and actual game testing are mandatory before publishing a release. Treat any compiler diagnostics as phase 15 work, not a reason to skip testing.

Phase 15.5 replaces packaged TXT files with five functional JSON catalogs and includes their exact paths in the ZIP manifest. JSON parsing is checked by the packaging script; game-specific model and native behavior still requires runtime testing.
