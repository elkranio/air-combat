# M05 — Airshow

2026-12-05 | Active content prototype. M04 gameplay baseline accepted; its finishing pass is deferred. This is a new noncombat flight experiment, not yet a playable campaign mission. Preserve existing flight tuning and authored M01–M04 scenes.

## Player experience

A peaceful public demonstration of Trident's aircraft combining precision flying and balloon targets in one short timed routine. An unexpected attack interrupts the show; the player rendezvouses with the proposed airborne service transport, changes to combat loadout, drops back into flight and fights the attacking group. Do not begin combat implementation until the novel show interactions feel good. See the [original concept](FUTURE_MISSIONS.md).

The pilot routine should take roughly 30–45 s, with little empty straight flight. Use the actual arcade flight modes: cruise, boost, ordinary yaw, wider boosted turns, sharp powered maneuver turns, precision yaw and a shared finite fuel tank. Interesting linked actions and readable asymmetrical turns matter more than long travel or an artificially tight fuel budget. No new flight axes. A single adjusted time replaces points: normal elapsed time, accelerated while outside the corridor, minus time bonuses for balloons in AIRSHOW06B. One of the Trident girls challenges the player to beat her record; the optional objective is binary (record beaten or not), not gold/silver/bronze. Exact record, character and balance are deliberately undecided until the combined routine is tested. The show continues regardless of result. Keep it brief so combat retries do not become tedious.

Candidate visual course: physical inflatable pylons, floating gate pairs and chevrons, with minimal projected guides where needed. A simple holographic corridor is a fallback, not the final art direction. Use a recorded feasible reference flight as the centreline; vary human clearance and reaction time after manual tests. Bot quality is not proof of human fun.

## Execution order

| Atom | Deliverable / gate |
| --- | --- |
| AIRSHOW01 | Dedicated flat free-flight sandbox; current Lynx, camera and flight resource behavior, no weapon input or enemies. Repeatable reset. AIRSHOW01-CAMERA correction user-confirmed. |
| AIRSHOW02 | Implemented input-source seam and F4 programmatic demo; User confirms sandbox demo works; M01–M04 input regression still pending. |
| AIRSHOW03 | Implemented manual recording, exact step replay, generated command JSON, fast and headless batch runs. User reports local smoke test good enough to proceed; explicit batch/parity metrics not supplied. |
| AIRSHOW04 | Reference-derived course preview manually tested. User reports deadline-based progress continuing incorrectly after leaving the course; replaced in AIRSHOW06A. |
| AIRSHOW05 | Codex evaluated five candidates; see [report](AIRSHOW05.md). User chooses **03-staircase** for further work. Keep other candidates for experiments. |
| AIRSHOW06A | Spatial-only progress and continuous outside-time penalty, red corridor/HUD. Local Unity review pending. |
| AIRSHOW06B | Combined Staircase and eight balloon targets; exhibition railgun (first pass hitscan), cooldown, short aim line, hit feedback and time bonus. Not implemented. |
| AIRSHOW06C | Tune combined time challenge, useful boost opportunities and the character's optional record. No medals. Not implemented. |
| Later | Colored Trident smoke, polished balloons/confetti, physical show markers, scenery and crowd, service transport rendezvous/docking/drop, combat phase and final mission lifecycle. |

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

All scratch files are under `Library/AirshowRuns/` (not Assets; not intended for Git). F5 writes `last-recording.json` and `last-recording-result.json`; F6 writes `last-replay-result.json`. F7/F8 read `candidate.json` in that folder. From AIRSHOW06A, the fallback is `Tools/Airshow/AIRSHOW05/03-staircase/reference.json`; the committed six-second `Tools/Airshow/example.json` remains available for an explicit short test. They write `candidate-fast-result.json` and `candidate-replay-result.json` respectively. Do not edit the candidate between F7 and F8 if testing parity. Each result includes input SHA-256, elapsed time, total path length, minimum fuel and one sample per actual step plus the initial sample: time, world position, yaw, speed, fuel (0..1), boost/maneuver active. Parity compares maximum position, yaw, speed and fuel errors, reports PASS/FAIL in HUD and Console; tolerance .02 units / .02 degrees / .001 speed / .0001 fuel. If a reference is missing or belongs to different input, report DONE rather than claiming parity. Failed or cancelled runs do not establish parity.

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

Acceptance: F5 record several maneuvers and F5 save; F6 should show PARITY PASS. F7 runs the example immediately; F8 should visually follow that path and show PARITY PASS. Confirm R and F4 return control, saved outputs exist and use ordinary fuel. Then run the same example in batch mode, compare result samples with F7 (same project/scene/tuning), and try a folder of candidates. AIRSHOW02 demo accepted; AIRSHOW03 compilation, Unity parity and batch launch remain unverified here. No timing/balance changes in campaign scenes. Codex subsequently reports successful headless evaluations in an isolated project copy (AIRSHOW05); no independent batch rerun or explicit local F6/F8 parity values supplied here.

## AIRSHOW04–05 — reference course and selection

F9 evaluates the current candidate (same path/fallback as F7/F8), then resets the Lynx and builds a course from the resulting telemetry. F10 does the same for the saved F5 recording. Both re-evaluate commands through the shared controller at current tuning; no stale telemetry used. R retries the loaded course from spawn, with speed and fuel reset; F11 removes it and keeps manual flight. F4–F8 leave course mode before starting a demo/recording/replay/evaluation. No changes to the saved scene or flight rules.

Gates are evenly spaced by distance along the real path, including the final sample; the corridor is resampled at roughly four-unit intervals. Reference outside the practice field (1950-unit XZ limit) or shorter than 12 units is rejected. Bright amber is the current gate, cyan the next four; two thin rails show the upcoming flight-altitude corridor. No physical pylons/colliders yet. HUD shows next gate distance and relative bearing. Course geometry and reference result are written to `Library/AirshowRuns/course.json` and `course-reference-result.json` (scratch files).

Codex's [AIRSHOW05 report](AIRSHOW05.md) describes 236 exploratory runs and five feasible final reference routes, with proposed balloon positions and no-maneuver alternatives. User prefers **03-staircase**, including the long turn. The report's gate counts and no-S comparisons used AIRSHOW04's old deadline policy; keep them as historical experiments, not AIRSHOW06A score baselines. Do not change the five reference command files yet. A previous bug advanced gates when the player's elapsed time exceeded each reference arrival plus grace; flying outside and rejoining could therefore consume the entire course without physical crossings.

## AIRSHOW06A — spatial progress and adjusted time

Inspector settings (next F9/F10): `Course Half Width` 12 (24 total), `Course Gate Spacing` 28, `Course Edge Tolerance` 1.5 units (small allowance on the flight-root centreline, not a wing-mesh collision test), `Course Outside Time Multiplier` 3. No reference-arrival grace or deadline remains. F9/F7/F8 use the selected scratch `candidate.json`, falling back to Staircase when absent. Explicitly load Staircase from Git Bash if an earlier candidate is still installed:

```bash
mkdir -p Library/AirshowRuns
cp Tools/Airshow/AIRSHOW05/03-staircase/reference.json Library/AirshowRuns/candidate.json
```

Only actual swept forward crossings of finite gate segments advance progress. Reverse or remote plane crossings and elapsed time alone cannot do so. The active gate is preferred. After an outside excursion, or an actual near miss within four units of the tolerated gate edge, crossing either of the next two gates can resume progress; intervening gates are recorded as skipped, never hits. Recovery never searches the whole route and never advances on re-entry alone. If a pilot flies far away, they must return to the still-visible local portion, not the beginning of the course. Last gate must be physically crossed; no automatic finish after the reference time. No gate/skip points in the player result.

The corridor test uses XZ distance to the cached centreline sections belonging to the current and four preview gates (the same ordered samples used to render rails). Width plus edge tolerance is used for classification and gate acceptance. No whole-route nearest-branch search; overlaps within the local visible ribbon are still possible and should be tested. Each actual flight step contributes time at x1 inside, x3 outside, using midpoint integration with subdivisions of at most about one unit / 20 ms at ordinary speeds (128 slices maximum). Gate crossing splits the final step at the actual crossing fraction. Both rails, gate markers and time label turn red outside and restore normal colors on re-entry. No change to physical speed, fuel, pause or Time.timeScale. Adjusted time freezes on the last crossing; the sandbox logs actual time, outside seconds and skipped-gate count. R resets all progress, time, colors and recovery state. Scratch `course.json` schema v2 stores width, tolerance, multiplier and geometry; reference timestamps are informational only.

The constructor now rejects a reference unless it crosses every gate with essentially zero outside time under the new rules. Local acceptance: compile, F9 Staircase, fly accurately, test partial wing overhang/true exit and re-entry; verify 2 s outside adds about 6 s to the displayed time, not 2 s; loiter outside longer than the old 40 s reference (progress must not advance or finish); rejoin near one of the next two gates; try a distant branch, reverse crossing, and the long turn; confirm R/F11, F10 and F6–F8. Complete a run and check frozen time. Bounded recovery may still permit some shortcuts; tune only after human tests. Unity compilation, rendering and actual Staircase reference acceptance remain local review gates.

## Next: AIRSHOW06B / 06C

Use the eight existing Staircase `balloons.json` positions as the first target layout. Combine aiming and piloting; the targets should reward a good exit from a turn without leaving the corridor. First pass exhibition railgun: LMB single hitscan shot (agreed as a feel experiment, not final; a fast projectile remains an option), short ~30–40-unit aim laser, ~2 s cooldown, visible shot and balloon hit/confetti feedback. A hit provisionally subtracts 2 s from adjusted time; miss simply loses the opportunity, no separate score. The cooldown and geometry should encourage first-shot hits without an artificial one-attempt lock. No real combat loadout or new physics in this phase. Check target visibility from the actual game camera and whether aim windows are fair.

After combined manual playtests, tune corridor/penalty, balloon bonus, opportunities for boost with fuel reservation, and one character's record target. Beating the record is the optional binary result; losing it must not block the rest of the mission. No gold/silver/bronze tiers. Character identity, record time and exact challenge thresholds are not chosen. No final mission, dialogue, railgun or balloon implementation in AIRSHOW06A.
