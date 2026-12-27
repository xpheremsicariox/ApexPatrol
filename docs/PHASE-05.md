# Phase 5 — Independent AI traffic stops

One managed stop per duty session. A district-weighted, cooldown-limited encounter generates an owned civilian sedan/driver off-screen near a roaming officer. The officer must observe sustained speed above the configured gameplay threshold, within range and line of sight, before initiating a stop. This is a controlled scenario, not enforcement of all world traffic or actual legal road speed limits. Native follow, roadside parking, exit, approach, simulated warning/citation, return and roaming tasks advance through bounded stages.

Only ApexPatrol-created entities are tasked; no ambient civilian adoption. Patrol busy state prevents roaming task overrides. Two civilian entity slots are required. Low FPS blocks new encounters, existing stages retain deadlines, and player proximity/foreign vehicle occupancy triggers conservative handoff. Cleanup resumes normal civilian driving when safe, requests registry dismissal or transfers when ownership is uncertain. Officer claims and lights are released on resolution or abort. No real citation record, dispatch provider call, arrest, pursuit or player intervention workflow yet.

## Pending testing
Windows compilation; real native bindings and model spawning; stop location, safe parking, LOS/speed detection, driver cooperation and officer approach/return; timeout, foreign occupant, duty transitions, low FPS, nearby player and invalid entities. No guarantee of a stop when the engine cannot find a suitable spawn/roadside position or reach the speed threshold. Other plugin ownership is not comprehensively detectable yet.

Native reference: https://docs.fivem.net/natives/
