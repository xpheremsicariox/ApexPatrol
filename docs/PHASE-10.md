# Phase 10 — Optional plugin integrations

A single session-scoped DispatchIntegration routes optional external patrol and medical requests through ApexCommon 1.6.0's existing BackupDispatchBridge. Local fleet response remains preferred. Policing Redefined is preferred by the shared bridge, with Ultimate Backup used only when the PR signature is unavailable. The bridge does not retry an invoked provider. The caller treats exceptions after dispatch as unconfirmed and does not retry. External requests remain opt-in (OfficerAssistance.ExternalBackup) and near the player because Ultimate Backup is player-centered.

Radio awareness uses ApexCommon VoiceDispatchBridge.UpdatePttState and ActiveProvider. The current bridge detects BlueLine Realism / GrammarPolice from loaded assemblies or installed files; it does not establish a live-dispatch API connection. New external requests and notifications are suppressed when PTT is detected (or sampling throws), not queued. PTT is sampled before each relevant action and periodically on the duty fiber; this is not per-frame monitoring. Local backup continues. No override to other plugins' provider preferences or input bindings is made.

ApexStatus integration diagnostics report detected radio provider, PR traffic signature availability and last patrol/medical dispatch status. PR traffic detection is read-only: automatic area requests are deliberately excluded because no scene-owned clear operation is exposed. No automatic traffic-zone cleanup or manipulation.

BLR live incident publication, native LSPDFR arrest/pursuit integration and confirmation of external arrival are not implemented. A verified BLR API contract for live dispatch is required before publishing incidents; current voice detection alone does not verify BlueLine Vibes compatibility. PR/UB requests use exact signatures already implemented in ApexCommon, but actual provider behavior requires in-game testing.

## Pending validation
Windows compilation against the actual ApexCommon reference; test provider combinations, no-provider behavior, radio input, opt-out, dispatch exceptions, provider selection, no duplicate requests, near-player gate and clean duty transitions. No new third-party SDK reference.
