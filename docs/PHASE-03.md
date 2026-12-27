# Phase 3 — District and patrol management

Eight configurable gameplay districts with LSPD or LSSD defaults. The manager samples the player's native zone and game clock, requires two consecutive observations to confirm a district, suspends new patrol admission during transitions, and exposes a session-local plan to later controllers. Unknown zones produce no plan. Unit targets respect configured patrol and entity caps (two reserved entities per planned unit); actual spawn admissions must still check lifecycle capacity.

ActivityPercent scales target units and relative event weights. At night crime weight increases while traffic/community weights decline. These values are gameplay tuning, not incident probabilities. No actual events or AI units are generated yet.

Zone reference: https://docs.fivem.net/docs/game-references/zones/

Highway patrol routing/road detection, full zone coverage, weather influence, agency vehicle models, actual dispatch and patrol spawning remain future work. Current agency assignments are proposed gameplay defaults, not official LSPDFR jurisdiction data.

## Verification pending
- Windows compilation with real dependencies.
- Confirm native zone/clock values in GTA V; verify city/county transitions and unsupported zones.
- Check configurable limits, zero activity, night/day transitions, pressure admission, duty reset.
- Phase 4 must check live CanSpawn and CurrentPlan before spawning, and reconcile unit groups against the registry rather than assuming target capacity guarantees admission.
