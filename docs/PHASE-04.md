# Phase 4 — Ambient AI patrols

- One driver and cruiser per patrol unit, matched to the current LSPD/LSSD district.
- Configurable models, speed, spawn interval and distance limits.
- Bounded asynchronous native model streaming; validate model types before construction.
- Up to four road-node candidates per spawn attempt; reject visible, occupied, out-of-radius and wrong-district nodes.
- Two entity slots required; pairs registered separately with rollback on partial construction; leases refreshed during active patrol.
- Normal GTA roaming task. Stationary recovery reissues the task at most twice before retiring the unit; no teleporting.
- Retire out-of-range and surplus idle units; dismiss via the owned-entity registry. Transfer pairs when a foreign occupant enters; no forced deletion.
- Close fleet before registry during duty shutdown. Later encounter controllers must use explicit ownership claims and Busy state.

## Pending validation
Windows compile and real GTA V testing are required for native signatures, road node and camera checks, model streaming, correct driver seat, patrol behavior, stuck detection, lease renewal, low FPS, rapid duty transitions, district changes, custom models, failed partial spawning, player entry and unload. A release is not a forced deletion; the game may keep dismissed vehicles visible. The current implementation cannot detect every external plugin task or ownership change; future compatibility adapters must coordinate. Highway patrol, stops, pursuits and incidents are not implemented in this phase.
