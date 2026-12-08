# GAUSS / Harrier — current accepted sandbox baseline

2026-12-08 | VTOL06d fighter behavior and VTOL07c role art provisionally accepted for M05 combined review. Do not retune alone. This is a sandbox, not integrated campaign combat. SHOW PULSE and M01–M04 stay unchanged.

Open saved `Assets/_Project/Scenes/Sandboxes/GaussSandbox.unity`, or `AirCombat.GaussSandboxAuthoring.OpenOrCreate()` in Edit Mode. Standard Lynx flight/camera/HUD. LMB Gauss, R retry, H counters. Player one-shot practice balance, fresh press, 2.5 s cooldown, 320 range. Three Harriers start at (0,0,420) and (+/-110,0,490) relative to player spawn. Use actual Inspector/code for authoritative values. Enemy ZIP GROW orange warning .55 s, final .25 s committed; cue starts with camera-width limit (65%) and no visibility gate. Keep existing accepted flight passes and correction behavior. Contextual cue-crossing hint planned, not implemented.

Role art: `DC07_B_Harrier_Fighter.prefab` (cool lighter slate) and `DC07_B_Harrier_Bomber.prefab` (darker warm olive), shared role-only UV mesh and two paint maps. Original carrier Harrier unchanged. Fighter used in GaussSandbox; bomber is art only, not a behavior yet. `HarrierLiveryAuthoring.Rebuild()` refreshes role art; saved `HarrierLiverySandbox` remains a reference. No rebake required for mission integration.

Magnetron and Burst Pods were rejected and detached in VTOL06a. They are not active gameplay. Cleanup deletes their standalone trial classes and metas only if project-wide name/GUID search finds no other references; otherwise report and retain. Historical prototypes recoverable from Git. Do not restore them to the live encounter automatically.

COMBAT01 now reuses the accepted fighter and weapon code in M05 with the first bomber role; see [COMBAT01](M05_COMBAT01.md). Keep fighter baseline until combined feedback. Full Unity regression not newly run in this cleanup.

Historical atom chronology and exact trial variants: https://github.com/elkranio/air-combat/blob/60cde2706fa14843683f344c91228f4e1f7eb416/Docs/GAUSS01.md
