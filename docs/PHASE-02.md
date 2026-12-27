# Phase 2 — Entity lifecycle

Implemented: session-scoped owned-entity registry; bounded capacity including in-flight reservations; unique registration tokens; bounded renewable retention leases; duplicate handle checks; explicit ownership transfer; expiry and retry cleanup; duty stop/unload cleanup; low-FPS spawn admission gate. Cleanup uses Dismiss, not Delete, and protects the player and player-occupied vehicles. No global scans or world entity adoption.

## Integration contract for later phases
- Only call TrySpawn with a factory that creates a new ApexPatrol entity; never return an existing entity. Use DutySession.CanSpawn before every factory invocation, and serialize game-fiber work. The registry does not independently prove native ownership or prevent a caller violating this contract.
- Factories must clean up partially created objects on failure, and later patrol controllers must manage group/vehicle relationships and persistence as appropriate. Retain is a bookkeeping lease, not a native persistence flag.
- Transfer before player or third-party control; no automatic detection of all other plugin ownership. Future verified compatibility adapters are required.
- Engine invalidation, handle reuse, stuck units, native persistence and crash recovery need live testing and/or later controllers. The registry deliberately never force-deletes entities.
- Failed release is retried during a session; shutdown performs one best-effort release per tracked entry and logs failures. No guarantee after a process crash.
- No actual ambient spawning occurs until the patrol controller phase.

## Acceptance tests (pending Windows compilation and GTA V testing)
1. Repeated duty transitions and unload: no old session can restart or clean a new session's entities.
2. Spawn capacity: deny further admissions at the limit; in-flight slots count.
3. Duplicate registration: refuse duplicate handles; expired invalid handles are removed.
4. Retention: renewable lease survives intermediate sweeps; expiration dismisses owned entity.
5. Transfer: no subsequent cleanup of transferred entities.
6. Low FPS: caller admission gate pauses new spawn work; cleanup continues.
7. Player in tracked vehicle: release never dismisses that vehicle while occupied.
8. Invalid entity and release failure: bounded retry; shutdown logs unreleased entries.
9. No spawned entities or world changes in Phase 2 standalone.

Dependencies and build workflow intentionally unchanged.
