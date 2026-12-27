# Phase 7 — Dynamic ambient incidents

District-weighted scheduling, configurable interval and simultaneous incident cap (default one, maximum three), bounded road/sidewalk site search, model streaming, duplicate proximity checks, owned actors, AI unit assignment, response/contact/return and cleanup. Shared Busy state prevents traffic stops and ambient incidents from claiming the same officer. No player acceptance needed.

Initial scene library: two-person low-level disturbance (social scenario, not actual combat), suspicious person/welfare contact (loitering scenario), roadside breakdown (parked vehicle, engine off, hazards, motorist waiting). These are authored ambient simulations, not detection of existing GTA crimes. Breakdown assistance and officer contact are simulated; no real tow or repair operation. No actual shoplifting, vehicle theft or vandalism scenes yet; those require location-specific assets/behavior and are future event library additions.

Only owned entities are modified. Nearby player or unexpected vehicle occupant triggers conservative handoff; integration with other plugins will require later verified adapters. Session timeout bounds the incident; failed routing/parking/contact ends the scene. No external dispatch or player assistance request in this phase.

## Pending tests
Compile Windows with genuine references; test safe-coordinate/road-boundary natives, off-screen spawn, model streaming, per-type weights, capacity, busy-unit exclusivity, low FPS, player intervention, timeouts, partial spawn and off-duty cleanup. Validate AI routing and scenario animations in GTA V. Actual crime escalation and assistance requests are next phases.
