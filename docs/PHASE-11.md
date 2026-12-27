# Phase 11 — In-game management menu

RAGENativeUI management menu with configurable ApexCommon-friendly keyboard and controller chords. Defaults: Left Ctrl + F10 and RB + DPadDown. None disables either input. A new press after release is required; the menu closes during the pause menu or detected radio PTT. UI runs on a dedicated duty-scoped game fiber; scene work remains on the existing duty loop. UI exceptions do not intentionally stop patrol simulation.

Live toggles: ambient patrols, traffic stops, incidents, assistance, civilian profiles, escalation, external backup and radio protection. Activity cycles 0–200% and maximum patrol count 0–12; district refresh and registry limits apply. Status displays current district, unit count, traffic stage, incident count and registry count. Changes apply to subsequent scheduler updates and new decisions; existing scenes retain their existing ownership and timeout rules. Save settings writes only the menu-managed INI keys; unrelated configuration is left alone. No automatic saving. Menu bindings load at duty startup.

RAGENativeUI API references: https://github.com/alexguirre/RAGENativeUI/wiki/Menus-Events and https://github.com/alexguirre/RAGENativeUI/blob/master/Source/Examples/MenuExample.cs

Pending: Windows compile and live verification with RAGENativeUI, actual INI persistence, keyboard/controller input, pause/PTT overlap, no stuck menu after duty cancellation, status updates, setting transitions and failure handling. The menu does not yet offer per-incident selection, all INI fields, or rebinding from inside the menu.
