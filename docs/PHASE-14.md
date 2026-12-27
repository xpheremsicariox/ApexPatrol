# Phase 14 — Stability and performance

Source review against the current ApexCommon 1.6.0 project identified an obsolete FrameTaskBudget reference (not included in that project). Remove the required type and use the configurable FPS threshold locally; retain Common entity validation, custody, diagnostics and lifetime services.

PerformanceGovernor samples FPS once per duty cycle, doubles the sleep interval under low/invalid FPS, requires three healthy samples before new admission resumes, and rate-limits slow-cycle warnings (40 ms or longer, at most once every 30 seconds). Registry cleanup rotates through up to eight entries per low-FPS cycle; normal cleanup uses the configured entity cap. Hidden management menu polls every 25 ms and avoids needless radio probes; visible menu renders every frame. No world-wide scan added. These are designed safeguards, not measured FPS gains.

Ownership checks validate tracked actors and protected pursuit handles; failed entity inspection relinquishes rather than dismissing. Native pursuit uncertainty at shutdown conservatively protects tracked actors and suppresses scene tasks. This may leave persistent entities for another owner or the game to manage. Confirmed pursuit protection remains. Failed model streaming no longer calls a risky model-loaded native in a finally block; traffic streaming state is set before model requests. District transitions require two matching samples. Explicit handle values and initialized native out locals reduce interop ambiguity. Traffic handoff avoids changing an externally controlled siren; medical wait expiry preserves possible provider patients.

Unexpected duty-loop errors stop the session rather than retrying partially completed native operations. ApexCommon PluginLifetime handles ordered cleanup. No guarantee against native crashes. Windows compilation and in-game performance tests are still pending.

## Acceptance checks for phases 15–16

Compile with actual references, verify plugin discovery and package paths. Test repeated on/off-duty, no player, invalid models, low/invalid FPS recovery, high entity caps, cleanup progress, pursuit query failure at unload, participant handoff, medical timeouts, failed partial spawns, menu/input, record reload, and long mixed-mod patrols. Inspect RPH logs, slow-cycle warnings, residual entities and frame times.
