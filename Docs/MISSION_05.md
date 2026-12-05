# M05 — Airshow

2026-12-05 | Active content prototype. M04 gameplay baseline accepted; its finishing pass is deferred. This is a new noncombat flight experiment, not yet a playable campaign mission. Preserve existing flight tuning and authored M01–M04 scenes.

## Player experience

A peaceful public demonstration of Trident's aircraft, followed by a balloon exhibition challenge. An unexpected attack interrupts the show; the player rendezvouses with the proposed airborne service transport, changes to combat loadout, drops back into flight and fights the attacking group. Do not begin combat implementation until the novel show interactions feel good. See the [original concept](FUTURE_MISSIONS.md).

The pilot routine should take roughly 30–45 s, with little empty straight flight. Use the actual arcade flight modes: cruise, boost, ordinary yaw, wider boosted turns, sharp powered maneuver turns, precision yaw and a shared finite fuel tank. Interesting linked actions and readable asymmetrical turns matter more than long travel or an artificially tight fuel budget. No new flight axes. Errors cost score, not mandatory backtracking or a forced restart. End near the balloon area. Keep the show brief so combat retries do not become tedious. Exact scoring and thresholds are deliberately undecided.

Candidate visual course: physical inflatable pylons, floating gate pairs and chevrons, with minimal projected guides where needed. A simple holographic corridor is a fallback, not the final art direction. Use a recorded feasible reference flight as the centreline; vary human clearance and reaction time after manual tests. Bot quality is not proof of human fun.

## Execution order

| Atom | Deliverable / gate |
| --- | --- |
| AIRSHOW01 | Dedicated flat free-flight sandbox; current Lynx, camera and flight resource behavior, no weapon input or enemies. Repeatable reset. Local compile/Play Mode pending. |
| AIRSHOW02 | Separate input commands from flight application. Keyboard and programmatic pilot use the same controller path, motor and fuel. Regression M01–M04. |
| AIRSHOW03 | Record input, pose, yaw, speed and resource; replay and export telemetry. Provide a fast headless execution path using the same game flight rules; compare with real-play trajectories before using optimization. |
| AIRSHOW04 | Build a course from a feasible reference flight, editable corridor/ordered gates, timer, error count and forward progress despite misses. |
| AIRSHOW05 | Generate several candidate reference runs (Codex or scripted search), compare course density and readability, manually fly them and choose or discard the routine. |
| Later | Colored Trident smoke, harmless exhibition launcher and balloon/confetti scoring, physical show markers, scenery and crowd, service transport rendezvous/docking/drop, combat phase and final mission lifecycle. |

GAMEPAD01 remains required, but no longer blocks M05 prototype work. The free-flight lab is a possible analog-control test bed. No controller changes in AIRSHOW01.

## AIRSHOW01 local installation

1. Apply the patch and let Unity compile.
2. In Edit Mode select `Air Combat > Sandbox > Airshow`. The command creates `Assets/_Project/Scenes/AirshowSandbox.unity` once, or opens the existing scene. It prompts to save modified scenes before switching. It does not touch other scene files, prefabs, materials or build settings.
3. Play. The field is a 4000 x 4000 flat mesh with a low-contrast 100-unit reference grid (major line every 500); Lynx starts airborne at (0, 78, -1000) heading +Z. This is a scale/velocity cue, not a race course. Camera and light are existing prefabs. AIRSHOW01-CAMERA seeds the camera 244 units above the airborne player (authored Y=322), preventing near-plane clipping when the normal camera lead shifts with heading. Existing saved sandbox is patched in place; shared camera behavior is unchanged. Normal W/S/A/D/Shift controls and fuel, LMB/RMB inactive; no tactical map or boundary failure in this free-flight lab. R returns to the start, resets bank, cruise speed and fuel; H is the existing FlightSession debug toggle.
4. Check camera, speed, all turn modes, fuel depletion/recharge, repeated R while maneuvering, and disabled weapon input. Open another scene and use the menu again; saved edits to AirshowSandbox must be retained. No M01–M04 changes.
5. Commit the generated scene and its `.meta` alongside the patch after local verification.

No recording, programmatic pilot, course scoring, smoke or balloons yet. No Unity execution claimed by this patch.
