# ApexPatrol — Easy Install

Development tester build. Not yet a validated public release.

## Requirements
Install compatible LSPDFR and RAGE Plugin Hook, RAGENativeUI and ApexCommon 1.6.0 or newer separately. ApexCommon.dll and RAGENativeUI.dll belong in the GTA V root.

## Install
1. Extract the ApexPatrol ZIP.
2. Open its Grand Theft Auto V folder. Drag its contents into your GTA V game folder.
3. Launch through RAGE Plugin Hook and go on duty in LSPDFR.

ApexPatrol.dll goes into Plugins/LSPDFR. ApexPatrol.ini, Peds and Vehicles go into Plugins/LSPDFR/ApexPatrol. Records are created automatically while playing. Do not manually load ApexPatrol as a standalone RPH plugin.

## Controls
Left Ctrl + F10 or RB + D-Pad Down opens the management menu. Change controls in the [Menu] section of ApexPatrol.ini. Choose Save settings to retain menu changes.

Edit Peds/Civilian.json and Vehicles/Civilian.json to customize traffic encounters. Police.json in each folder controls LSPD/LSSD patrol models; Vehicles/Plates.json controls civilian plate styles. Set enabled to true and spawnWeight to a positive integer for suitable installed models. Disabled entries are never selected. Go off duty and back on duty to reload. The INI police model settings are fallbacks if no eligible JSON entry is found. See docs/MODEL-CATALOGS.md in the repository for details.

## Uninstall
Go off duty and close GTA V. Remove ApexPatrol.dll and the ApexPatrol folder (back up Records first if wanted). Keep shared dependencies for your other plugins.

Report problems with RagePluginHook.log, the ApexPatrol INI, and a description of what happened.

## Player response
Open the management menu, select Active incident / Next scene to cycle, then Respond / GPS route. Approach on foot and request a briefing or interview. Resolve normal traffic stops by warning/citation, assist motorists, clear disturbances or suspicious-person encounters, or explicitly take over a scene with your policing tools. For a fleeing suspect, get within 100 m and select Join fleeing suspect pursuit to request a native LSPDFR pursuit. Cancel the response if you no longer want to attend. GPS routes clear when the scene ends, on native pursuit priority, or off duty.
