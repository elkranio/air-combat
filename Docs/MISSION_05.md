# M05 — Airshow

2026-12-05 | Active content prototype. M04 gameplay baseline accepted; its finishing pass is deferred. This is a new noncombat flight experiment, not yet a playable campaign mission. Preserve existing flight tuning and authored M01–M04 scenes.

## Player experience

A peaceful public demonstration of Trident's aircraft, followed by a balloon exhibition challenge. An unexpected attack interrupts the show; the player rendezvouses with the proposed airborne service transport, changes to combat loadout, drops back into flight and fights the attacking group. Do not begin combat implementation until the novel show interactions feel good. See the [original concept](FUTURE_MISSIONS.md).

The pilot routine should take roughly 30–45 s, with little empty straight flight. Use the actual arcade flight modes: cruise, boost, ordinary yaw, wider boosted turns, sharp powered maneuver turns, precision yaw and a shared finite fuel tank. Interesting linked actions and readable asymmetrical turns matter more than long travel or an artificially tight fuel budget. No new flight axes. Errors cost score, not mandatory backtracking or a forced restart. End near the balloon area. Keep the show brief so combat retries do not become tedious. Exact scoring and thresholds are deliberately undecided.

Candidate visual course: physical inflatable pylons, floating gate pairs and chevrons, with minimal projected guides where needed. A simple holographic corridor is a fallback, not the final art direction. Use a recorded feasible reference flight as the centreline; vary human clearance and reaction time after manual tests. Bot quality is not proof of human fun.

## Execution order

| Atom | Deliverable / gate |
| --- | --- |
| AIRSHOW01 | Dedicated flat free-flight sandbox; current Lynx, camera and flight resource behavior, no weapon input or enemies. Repeatable reset. AIRSHOW01-CAMERA correction user-confirmed. |
| AIRSHOW02 | Implemented input-source seam and F4 programmatic demo; User confirms sandbox demo works; M01–M04 input regression still pending. |
| AIRSHOW03 | Implemented manual recording, exact step replay, generated command JSON, fast and headless batch runs. User reports local smoke test good enough to proceed; explicit batch/parity metrics not supplied. |
| AIRSHOW04 | Implemented reference-derived course preview and ordered gate scoring; Unity local course review pending. |
| AIRSHOW05 | Generate several candidate reference runs (Codex or scripted search), compare course density and readability, manually fly them and choose or discard the routine. |
| Later | Colored Trident smoke, harmless exhibition launcher and balloon/confetti scoring, physical show markers, scenery and crowd, service transport rendezvous/docking/drop, combat phase and final mission lifecycle. |

GAMEPAD01 remains required, but no longer blocks M05 prototype work. The free-flight lab is a possible analog-control test bed. No controller changes in AIRSHOW01.

## AIRSHOW01 local installation

1. Apply the patch and let Unity compile.
2. In Edit Mode select `Air Combat > Sandbox > Airshow`. The command creates `Assets/_Project/Scenes/AirshowSandbox.unity` once, or opens the existing scene. It prompts to save modified scenes before switching. It does not touch other scene files, prefabs, materials or build settings.
3. Play. The field is a 4000 x 4000 flat mesh with a low-contrast 100-unit reference grid (major line every 500); Lynx starts airborne at (0, 78, -1000) heading +Z. This is a scale/velocity cue, not a race course. Camera and light are existing prefabs. AIRSHOW01-CAMERA seeds the camera 244 units above the airborne player (authored Y=322), preventing near-plane clipping when the normal camera lead shifts with heading. Existing saved sandbox is patched in place; shared camera behavior is unchanged. Normal W/S/A/D/Shift controls and fuel, LMB/RMB inactive; no tactical map or boundary failure in this free-flight lab. R returns to the start, resets bank, cruise speed and fuel; H is the existing FlightSession debug toggle.
4. Check camera, speed, all turn modes, fuel depletion/recharge, repeated R while maneuvering, and disabled weapon input. Open another scene and use the menu again; saved edits to AirshowSandbox must be retained. No M01–M04 changes.
5. Commit the generated scene and its `.meta` alongside the patch after local verification.

## AIRSHOW02 — programmatic pilot

`FlightInput` is an immutable intent sample: signed steer (-1..1), boost, maneuver, precision and the existing editor-only triple-speed request. `IFlightInputSource.Read(float deltaTime)` supplies one sample per unpaused, enabled `FlightController.Update`; `SetInputSource(source)` installs a runtime source, `SetInputSource(null)` restores keyboard. No extra movement tick, simulated key press, new serialized fields, prefab changes or tuning changes. Maneuver overrides boost as before, the existing motor and fuel consume the same commands, and the keyboard adapter retains focus and W/S/A/D/Shift/Space behavior. Programmatic sources do not require keyboard focus; mission pause still gates sampling and movement. A caller owns its source lifetime; the sandbox clears it on R. Triple-speed still requires the existing Editor cheat, disabled in this lab.

Local test: open the existing AirshowSandbox, Play and verify manual flight. R restores the initial pose, speed, bank and fuel. F4 starts a short ~6 s demonstration from the current state (boost, maneuver left, cruise, maneuver right, precision turn); keyboard flight commands no longer drive the aircraft during the demo. F4 again returns to manual input; the demo also returns to manual automatically at completion. R cancels the demo and resets. The top-left HUD identifies KEYBOARD / DEMO PILOT / SCRIPT. This is a command-path smoke test, not a scored routine or deterministic replay. Regression M01–M04: normal W takeoff, held W handover, S priority, A/D cancellation, Shift, Space cheat, focus, pause, R and landing.

For Codex, write a C# implementation of `IFlightInputSource` (e.g. return `new FlightInput(-1f, maneuver: true)` for a left maneuver) and install it on the active `FlightController`. Do not drive Transform directly or tick the motor/fuel separately. AIRSHOW02 demo user-confirmed. AIRSHOW03 adds the recorded command format and explicit step clock described below. No course scoring, exhibition smoke or balloons yet.

## AIRSHOW03 — recorded and generated flight runs

Open the existing AirshowSandbox; no scene changes or installer. All runs start from the saved airborne spawn with normal cruise speed, neutral bank, full fuel and cheats disabled. Ordinary keyboard flight still uses the original variable-delta Update. The lab records each actual `FlightInput` and delta immediately after the shared controller step. During replay/fast evaluation it owns the step clock and suppresses automatic controller Update, but calls the exact same flight logic, motor and fuel. It does not duplicate flight equations. Replay consumes the recorded steps in order, paced by frame time; fast evaluation consumes them in one synchronous loop. This is a flight-path test, not a simulation of every rendered frame, camera, audio or physics subsystem.

| Control | Action |
| --- | --- |
| F4 | Existing demo/manual toggle; release a completed/replaying run back to manual control. |
| F5 | Reset and begin manual recording; F5 again saves. Recording is capped at 120 s or 99999 steps. |
| F6 | Reset and replay the last recording, compare all trajectory samples against its saved telemetry. |
| F7 | Reset and evaluate the candidate immediately without rendering intermediate steps. Keep final pose. |
| F8 | Reset and replay the same candidate in real time; compare to the last fast run if the input hash matches. |
| R | Cancel any active run or unsaved recording, reset normally. Last saved files remain. |

All scratch files are under `Library/AirshowRuns/` (not Assets; not intended for Git). F5 writes `last-recording.json` and `last-recording-result.json`; F6 writes `last-replay-result.json`. F7/F8 read `candidate.json` in that folder, falling back to the committed `Tools/Airshow/example.json` if absent. They write `candidate-fast-result.json` and `candidate-replay-result.json` respectively. Do not edit the candidate between F7 and F8 if testing parity. Each result includes input SHA-256, elapsed time, total path length, minimum fuel and one sample per actual step plus the initial sample: time, world position, yaw, speed, fuel (0..1), boost/maneuver active. Parity compares maximum position, yaw, speed and fuel errors, reports PASS/FAIL in HUD and Console; tolerance .02 units / .02 degrees / .001 speed / .0001 fuel. If a reference is missing or belongs to different input, report DONE rather than claiming parity. Failed or cancelled runs do not establish parity.

Candidate contract (see the committed six-second example): `version: 1`, `stepSeconds: 0.008333333` (nominal 120 Hz), `commands: [{"duration":1.2,"steer":0,"boost":true},{"duration":0.8,"steer":-1,"maneuver":true}]`. Optional flags `boost`, `maneuver`, `precision` default false. Steer -1..1. Each generated segment uses fixed steps and a final remainder if necessary; `stepSeconds: 0` instead preserves recorded per-step durations (<= .5 s). Generated step range .001.. .5 s, run limit 120 s/100000 steps. No cheat flag. Candidate paths are not scored or constrained to the practice field yet.

### Batch mode for Codex

Close the interactive Unity Editor for this project first. Set `UNITY` to the actual Unity.exe path (Git Bash). From the repository root:

```bash
mkdir -p Library/AirshowRuns
"$UNITY" -batchmode -nographics -projectPath "$PWD" \
  -executeMethod AirCombat.AirshowBatch.Run \
  -airshowInput "$PWD/Tools/Airshow/example.json" \
  -airshowOutput "$PWD/Library/AirshowRuns/batch-result.json" \
  -logFile "$PWD/Library/AirshowRuns/batch.log"
```

Do **not** add `-quit`: the bridge opens the saved sandbox, enters actual Play Mode, evaluates after its normal bindings initialize, then exits Unity itself with code 0 on success or 1 on error. To evaluate many candidates in one Unity startup, pass a directory of command JSONs as `-airshowInput` and a separate output directory as `-airshowOutput`. Each input produces `<name>.result.json`; first error stops the batch. No saved scene writes. Batch initialization timeout 2 minutes after entering the method. Startup/import/compilation time is separate from step execution; measure actual throughput locally. The headless path runs on Unity's main thread, not an external reimplementation.

Acceptance: F5 record several maneuvers and F5 save; F6 should show PARITY PASS. F7 runs the example immediately; F8 should visually follow that path and show PARITY PASS. Confirm R and F4 return control, saved outputs exist and use ordinary fuel. Then run the same example in batch mode, compare result samples with F7 (same project/scene/tuning), and try a folder of candidates. AIRSHOW02 demo accepted; AIRSHOW03 compilation, Unity parity and batch launch remain unverified here. No timing/balance changes in campaign scenes. User reports AIRSHOW03 works sufficiently to continue; no explicit parity metrics or batch confirmation supplied.

## AIRSHOW04 — reference course blockout

F9 evaluates the current candidate (same path/fallback as F7/F8), then resets the Lynx and builds a course from the resulting telemetry. F10 does the same for the saved F5 recording. Both re-evaluate commands through the shared controller at current tuning; no stale telemetry used. The existing six-second example is only a smoke test, not the intended 30–45 s show. Record a longer linked sequence or supply a candidate JSON for a longer manual test. R retries the loaded course from spawn, with speed and fuel reset; F11 removes it and keeps manual flight. F4–F8 leave course mode before starting a demo/recording/replay/evaluation. No changes to the saved scene or flight rules.

The AirshowSandbox Inspector fields set provisional half-width 12 (24 total), nominal gate spacing 28, and grace 5 s; change them before pressing F9/F10 to rebuild. Gates are evenly spaced by distance along the real path, including the final sample; the corridor is resampled at roughly four-unit intervals. Before displaying it, run the same scoring code on the reference samples and reject a course if its own reference cannot score every gate. Reference outside the practice field (1950-unit XZ limit) or shorter than 12 units is rejected. Bright amber is the current gate, cyan the next four; two thin rails show the upcoming flight-altitude corridor. No physical pylons/colliders yet. HUD shows next gate distance and relative bearing. Course geometry and reference result are written to `Library/AirshowRuns/course.json` and `course-reference-result.json` (scratch files).

Scoring is ordered, one decision per gate: forward swept crossing inside width = hit; a nearby forward crossing outside width (up to three half-widths) = miss; otherwise each gate expires at its reference arrival time + grace. Expired gates advance automatically, so missing a gate never requires backtracking. The corridor lines are guidance, not continuous off-track penalties. Reverse crossings do not count. Time is summed from actual pilot steps; score freezes at final hit/miss, manual flight continues. This is a deliberately provisional timing/width policy, not final mission scoring. Tight turns and self-intersections may need gate-spacing/readability adjustments in AIRSHOW05.

Local gate: F9 with the default short candidate, then manually fly through a few gates, intentionally miss one and verify forward progress; R retries, F11 clears; F5 record 15–30 s and save, F10 builds that route; try narrower/wider Inspector settings and ensure F6–F8 still work. Check timeout without flying gates and a complete run. Next AIRSHOW05: Codex generates dense feasible 30–45 s candidates; user tests readability, retry friction, resource and precision challenge. No final art, balloon phase or combat changes yet. Unity compile/visual and scoring playtest pending.
