# OBJECTIVES01 — common campaign objective HUD

2026-12-08 | Based on master dba833f5343d36554eb6dd302e7f67f5bb9ede28. Presentation-only migration. No authored scene, prefab, map, weapon, scoring, actor lifecycle, target selection, win/fail, time or retry changes.

`MissionObjectiveRow` supplies a label, explicit display state, optional flag and short value. `MissionObjectivesView.Draw` is the single compact, screen-scaled IMGUI renderer (top-left, 370 px at 1080p, 24 px per row, translucent dark panel, thin cyan rule, fixed right-aligned state/progress rail, OPT rows). A missing or unbound source displays N/A rather than completing. `Counter` is a presentation helper, not a gameplay objective service. Explicit target escape, incomplete resolution, skip and pending are distinguishable. Use the same view in future missions; do not duplicate drawing code or let a HUD mutate gameplay. No UI prefab/scene migration is necessary; current runtime IMGUI integration avoids altering authored assets. Future player show/hide setting can be added centrally, not bound in this atom.

| Mission | Read-only sources and rows |
| --- | --- |
| M01 | Mission01LaunchSequence.PrimaryProgress, OverlordTarget.ObjectiveState; reveal optional target when present; show RTB after actual primary completion. Existing landing/results UI retained. |
| M02 | Existing convoy count, warehouse count, CargoEvacuation outcomes and PrimaryComplete; no escort/cargo RTB requirement added. Normal sortie compact; `Show Objective Diagnostics` Inspector opt-in restores the original debug panel. Existing assault/deployment/range reviews keep diagnostics. |
| M03 | Wave.DestroyedCount/TargetCount/IsComplete and Overlord, conditional interceptor response. Closed incomplete waves are distinct from victory; no final victory/RTB policy. `Show Objective Diagnostics` restores legacy data. |
| M04 | Ship trial combines the existing timed editor Flamingo review state, ship count (existing RTB gate only), and station damage/escape readout. Optional tanks: actual destroyed count, any escape means failed display, countdown read from existing clock. CM02 remains editor-only; no fabricated primary outcome in a player build. Keep PiP and parked review controls. F3 station debug remains. |
| M05 | Actual ordered gate count, frozen adjusted time and optional balloon count/credit; debug show skip explicitly SKIPPED. Atlas read-only dock/release milestones from existing phases and completedCycles. LIFECYCLE01 now reports the actual editor story outcome (pending, completed, skipped, failed or unavailable outside editor); never infer story completion from the service timer. Release is authorized by story completion or explicit F9 skip. |

Map pause guards and existing results/landing behavior are preserved. M02/M03 omit live rows after landing capture to avoid displaying cleared actors as a new failure; frozen results remain the source of truth. M04 retains story progression even after landing. No future combat objectives are invented in M05. GO, recovery guidance, outside ×3, penalty/score and exhibition shot feedback remain visible in M05; repeated control tutorials condensed. Existing debug modes still have their legacy overlays, not a production alternative style.

## Local verification gate

- Compile/reopen each existing M01–M05 scene, no reauthoring. Compare at 720p and 1080p (and narrow Game View if used); check no overlap with radar, reticle, boundaries, PiP, landing/results and Tab pause. No UI capture of mouse clicks.
- M01 kill Watchers, destroy/lose optional Overlord, RTB, early-landing cheat and R.
- M02 convoy/depot independent counters, C1/C2 cargo kill vs escape, optional not required, RTB, retry, debug Inspector/range.
- M03 both waves resolve with/without all destroyed, Overlord ETA/escape/destruction, response only when attempted, early landing and retry.
- M04 timed launch/arrival/loss from existing editor test; station countdown, destruction/escape and ship RTB; confirm PiP, F3/F6/F8 and frozen station at landing.
- M05 normal W/approach/start, gate/balloon progress, outside rate and recovery, score freeze, Atlas approach/dock/placeholder service/release, repeat docking, R, skip show and F6 retry. Cinematic deliberately not connected in OBJECTIVES01.

Local Unity compilation and runtime/art acceptance are pending. New HUD is not a completion authority. Next: rough M05 opening lifecycle, then bomber/mixed wave.
