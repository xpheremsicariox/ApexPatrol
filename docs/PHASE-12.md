# Phase 12 — Persistent encounters and BOLOs

Local, versioned TSV history in Plugins/LSPDFR/ApexPatrol/Records/Encounters.tsv. Stores terminal claimed traffic encounters and spawned ambient incidents with UTC timestamps, district, fictional plate, outcome and detail. No external database, actual identities, persistent game entity handles or provider records. Bounded record count (default 250; maximum 1000), bounded input, atomic file replacement and dirty-only writes no more often than every 15 seconds during normal updates, plus duty shutdown. Corrupt or unknown input remains untouched; memory-only history and read-only diagnostic. Low FPS defers normal writes.

A simulated vehicle pursuit escape can open a BOLO with a real-time expiry. Latest record for a plate defines its status; simulated detention clears it, uncertain handoff does not. An eligible unresolved plate can be offered in a later controlled civilian encounter in its recorded district, after three minutes, once per duty session per plate and according to the configured chance. This is deliberate fictional recurrence using ApexPatrol-owned actors, not identification of existing traffic or an actual police warrant. Normal contact still requires an observed speeding violation; a returning BOLO contact triggers assistance. An expired or evicted record no longer qualifies. No third-party vehicles are assigned plates or targeted.

Management menu shows history count, active BOLO count, latest outcome and up to three current BOLO plates. Settings in [Records]. Records are separate from ApexCommon and ApexCAD because these are ApexPatrol-specific simulation records. No external publishing or SQLite requirement.

Pending Windows compile and live testing: file creation/reload, malformed input, max count, expiry, repeated escape, no BOLO for failed spawn or cancelled encounter, matching district, simulated detention resolution, menu, disabled records, low FPS, read-only files, off-duty cleanup and native plate setter. Record persistence is local to one installation.

## Model catalogs
Superseded by Phase 15.5: see [JSON model configuration](MODEL-CATALOGS.md). BOLO records now retain ped and vehicle models and plate style; older v1 records are read using their former default models.
