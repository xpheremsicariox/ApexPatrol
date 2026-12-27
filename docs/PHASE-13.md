# Phase 13 — ApexTactics compatibility

ApexTactics v2.7.1 source manages native LSPDFR pursuits using Functions.GetActivePursuit, IsPursuitStillRunning, GetPursuitPeds and GetPursuitCops. ApexPatrol uses those same read APIs to defer to the active native pursuit, without referencing ApexTactics.dll, registering a pursuit, or changing ApexTactics settings.

While a native pursuit is active, new ambient spawns, traffic stops, incidents and backup requests pause. Existing ApexPatrol encounters are cancelled without assigning new driving tasks. The fleet releases its own nonparticipating units through the normal registry; confirmed pursuit participants and their occupied vehicles are relinquished, not dismissed. Scene actors with confirmed membership are handed off. No interrupted encounter opens an escape BOLO. After a native pursuit ends, new activity resumes after the configurable cooldown.

If native pursuit sampling fails, ambient mutation and normal sweep pause until sampling recovers; the last known protected handles are retained. Off-duty cleanup uses the last known participant protection and a fresh sample when available. A sampling failure at shutdown cannot establish new membership. This is conservative compatibility, not a universal cross-plugin ownership lock: external mods can still modify unrelated actors and membership can change between ticks. No new third-party dependency. Diagnostics use ApexCommon SuiteDiagnostics, not presumed cross-domain static bus state.

Configuration: [TacticsCompatibility], RespectLspdfrPursuits=true, ResumeDelaySeconds=15. Works without ApexTactics installed, because native pursuit ownership is independent of that plugin. ApexTactics itself is unchanged.

Pending Windows compilation and in-game verification: native pursuit starts/ends, participant vehicle transfer, off-duty during pursuit, sampling failures, cooldown, no pursuit, ApexTactics absent/present, local backup, no duplicate tasks and no erroneous BOLO. Existing simulated AI pursuits are not native LSPDFR pursuits.
