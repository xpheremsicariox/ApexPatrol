# ApexPatrol architecture — Phase 7.5

## Ownership boundary

ApexCommon owns reusable game infrastructure. ApexPatrol owns patrol policy, district profiles, officer scheduling, stop state machines, incident definitions, and per-session entity ownership/retention rules. Keep one ApexPatrol DLL, not a new DLL per subsystem.

Existing ApexCommon 1.6.0 API now used:
- PluginLifetime: duty cleanup in reverse acquisition order (incidents, traffic, patrol fleet, registry).
- FrameTaskBudget.IsUnderPressure: shared FPS policy.
- SafeExecution.IsValidEntity: registry validity checks.
- CustodyBridge.IsArrested/IsEscorted: confirmed custody/escort handoff before controller mutation and during release.
- SuiteDiagnostics.SetPluginStatus: duty status for ApexStatus.

The source API has been inspected. The checked-in ApexCommon binary version was not independently verified. Runtime checks required API availability before starting a duty session. CustodyBridge public methods report confirmed custody, not a guarantee of detection by every external plugin. The registry retains dismissal retry and transferable lease logic; SceneCleanup is not a drop-in replacement because it does not support removal, retry or lease renewal. No changes to ApexCommon itself in this phase.

## Source layout

- Infrastructure/CommonServices.cs: bridge to ApexCommon.
- Runtime/DutySession.cs: duty composition and scheduling.
- Entities/OwnedEntityRegistry.cs: owned leases, transfer and retry policy.
- Patrol/PatrolFleet.cs: fleet orchestration; .Claims, .Spawning, .Driving and .Cleanup files hold the corresponding operations.
- Traffic/TrafficStopController.cs: stop state machine; .Spawning, .Roadside and .Cleanup files hold helpers.
- Incidents/AmbientIncident.cs: encounter state machine; .Actors and .Cleanup hold scene resource operations. AmbientIncidentController.SiteSelection isolates site queries.
- Behavior, Districts and Configuration remain separate.

## Future shared library work

Reuse BackupDispatchBridge for Phase 8, CalloutFeed/CalloutSession only where the semantics fit, InteractionPrompt/SmartInteraction for user actions, WorldScanCache when actual ambient scanning is needed. Evaluate promoting reusable model streaming, spawn validation and transferable entity leases after stabilizing their contracts; avoid duplicated lifetime mechanisms and avoid migrating patrol-specific behavior into ApexCommon. Separate backwards-compatible ApexCommon PR only when a genuine shared need exists.

## Validation pending

Compile against ApexCommon 1.6.0 or newer compatible API; check all partial classes and duty startup/unload; test custody handoff, failed cleanup, repeated duty sessions and parity of patrol/traffic/incident behavior. Native bindings and runtime behavior remain unverified. No workflow change.
