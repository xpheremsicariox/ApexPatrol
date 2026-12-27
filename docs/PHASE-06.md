# Phase 6 — Civilian and suspect behavior

A stable fictional profile is generated once per owned civilian encounter. Nervousness, simulated impairment, simulated warrant status and flight use independent configurable probabilities. Nervous or impaired drivers may hesitate before stopping; an impaired profile varies requested cruise speed while being observed. Fleeing drivers decline the initial stop and are followed briefly with ordinary game driving tasks, then the encounter ends. No native LSPDFR pursuit is created yet.

A completed contact produces warning, simulated citation or AssistanceRequired. Nervousness alone does not affect warning/citation selection. Impairment and warrant flags are simulation-only; no real LSPDFR record queries, arrests, charges, backup calls or persistent evidence are generated. Assistance-required contact currently logs the flag and returns to patrol; a later assistance/escalation phase must consume the outcome before actor cleanup if it needs the entities. LastOutcome exposes the latest terminal result within the duty session.

## Validation pending
- Windows compilation and in-game native tasks.
- Disable behavior: all profiles cooperate; probability endpoints 0/100 behave as configured.
- Hesitation delays only once; recompute roadside position before parking.
- Flight expires within configured deadline or ends earlier on loss of ownership/range.
- Impairment speed changes are limited to the owned observed civilian.
- Warrant/impairment contact produces AssistanceRequired; nervous-only contact preserves warning chance.
- Off-duty, low FPS, unit invalidation and player handoff preserve lifecycle guarantees.
