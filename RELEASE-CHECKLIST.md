# ApexPatrol Fresh Repo Checklist

1. Delete the old `xpheremsicariox/ApexPatrol` repository on GitHub and recreate it.
2. Unpack `ApexPatrol-1.6.1-COMPLETE-OVERHAUL.zip` to the repository root and push to `main`.
3. Replace `libs/ApexCommon.dll` (and your `reference-dlls` / `GTA5_DIR` copy) with your `1.6.1.0` `ApexCommon.dll` (assembly identity `1.3.0.0`).
4. Confirm `LSPD First Response.dll` is available in `reference-dlls` or `GTA5_DIR\Plugins`.
5. Run the `ApexPatrol Windows build` workflow via `workflow_dispatch`.
