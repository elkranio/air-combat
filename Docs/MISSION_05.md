# M05 — Airshow

**Phase 01 transition (2026-12-08):** user treats M01–M05 as the prototype Good Enough first act and starts playtest preparation. STRIKE03/MORAY08 without carrier AA confirmed locally by user; CARRIERAA04 compiled locally, combined balance and installer/scene state still require verification. Preserve 110s SB02 timing and existing combat. Story promotion to player build, checkpoint/result lifecycle and art/audio are finishing work, not new mission production. See [Phase 01 polish](PHASE01_POLISH.md). Earlier entries below are historical implementation notes.

2026-12-08 | User confirmed LIFECYCLE01 normal and skipped opening. COMBAT01 adds Inspector post-release start, real Gauss + BOMB03 rearm and the first mixed 3+3 wave; user cleared the first wave but with too little time margin. SEA01 moves the carrier offshore, exposes the existing sea for combat testing and rebakes Tab; the final staged map expansion is deferred. Any surviving bomber entering the authored runway arrival circle fails the mission. Live Moray and radar discovery now integrated (below); further waves, checkpoint persistence and player-build story promotion deferred. [SEA01](M05_SEA01.md). [COMBAT01](M05_COMBAT01.md) / [LIFECYCLE01](M05_LIFECYCLE01.md) / [OBJECTIVES01](OBJECTIVES01.md).

BOMBER02: user reports SEA01 fighter encounter is manageable; slow bombers 10% and add shallow proximity-dependent course deviations. Next: one-shot moving group zones, four Moray allocated in pairs, placement A/B, radar discovery pings, combined balance. See [BOMBER02](M05_BOMBER02.md). No Moray added in this atom.

MORAY01: user reports evasive weaving is a nonfactor; retain it and revisit in a sandbox. Two moving zones and four reserved Moray placement slots now have a debug-only map view; no combat actors yet. See [MORAY01](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_MORAY01.md) for placement, fallback and next integration steps.

MORAY02: live SUB10 units and rounds now consume the reserved slots; lateral/fore-aft Inspector comparison, delayed reveal, water-only movement and radar contacts. Install bindings and playtest the 3+3+4 encounter. See [MORAY02](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_MORAY02.md). RADAR01 discovery pings and narrative remain deferred.

MORAY03: M05-only open-water hunt, stationary wait over land, coastal steering and debug full-range live contacts. [MORAY03](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_MORAY03.md). SUB10 sandbox unchanged.

RADAR01: user provisionally accepts the 3+3+4 balance with a caveat, including a fair-feeling defeat during relaxed testing. Keep current tuning. Add three visual discovery rings per M05 Moray on first in-range HUD observation. [RADAR01](M05_RADAR01.md). Narrative explanation and further joint testing remain separate.

MORAY04: remove static local/carrier spawn diamonds and their legends from Tab; retain live Moray contacts, pending-zone rings and debug counters. Local spawn radii reduced 20% to 240/288/336u; carrier fallback lateral offset reduced to 256u (longitudinal positions unchanged). Water, clearance, offscreen and separation checks unchanged. Retest both placements; no rebake or installer.

MORAY05 + checkpoint clock: M05-only submerged hunt speed is 1.25x Lynx cruise with provisional 315 deg/s yaw, via per-attempt tuning copy. Existing combat age is visible in the objectives HUD from actual/debug post-Atlas handoff, pauses with Tab, resets on R and holds on defeat. No scene rebake or SUB10 changes. User tested the speed change; pursuit still fails when the player flies away during surfacing. [Task](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_MORAY05_TASK.md).

MORAY06: test 1.75x cruise, 440 deg/s and an inner 80u commit radius; require projected launch distance inside the existing outer radius, and pursue moving projected points with four fixed offsets. SUB10 and the actual launch/attack cycle are unchanged. User reports sustained pressure and a fair-feeling defeat during relaxed flight; deliberate air-target-first clear took about 60s without destroying Moray. The saved mission had stale 1.25 / 315 overrides; the intended 1.75 / 440 / 80 profile is now serialized on Moray.prefab and read by M05, with old scene fields removed. Retest balance with LAUNCH02. [MORAY06](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_MORAY06.md).

MORAY07: user reports endless pursuit when a faster Moray is ahead of Lynx. Test projected 80u commit rather than incompatible current/forecast maxima; keep current minimum distance and all movement constraints. +2s exposed dwell after lids close, serialized on Moray.prefab; SUB10 unchanged. Local verification pending. Next: two friendly strike aircraft, timed sortie, redundant one-shot strike on carrier bridge, return, and Moray target priority over sea; no carrier PVO yet. [MORAY07 / finale queue](M05_MORAY07.md).

LAUNCH01: isolated DC01 second-wave timing review, six scenic aircraft (4 fighters + 2 bombers), temporary hangar cutaway, lowered loading, raised lift, staggered VTOL, asymmetric hover formation and two bomber departures. Analytical release times 18.31s / 20.21s / 21.41s; both bombers clear bow marker at 25.64s. User accepted the timing sandbox. No M05 mission integration yet. [LAUNCH01](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_LAUNCH01.md).

HANGAR01: real A2 hangar, aft passage and six hidden taxi sockets installed in master. [HANGAR01](M05_HANGAR01.md).

LAUNCH02: integrate 4 fighters + 2 bombers from actual A2 at checkpoint age 35s. Same visual roots become existing combat actors after each airborne acceleration; total objectives 7 fighters, 5 bombers, 4 Moray. Original reserve zones remain wave-one-only. Compile and combined playtest pending; deck damage and carrier PVO deferred. [LAUNCH02](M05_LAUNCH02.md).

BOMB04: fix cross and actual bomb surface contact on the saved A2 carrier using its visible native mesh triangles, including the moving lift. M05 only; no scene changes. Next CARRIERAA01 sandbox (4 cyclic slots, 3s interval, Picket range, one-bomb modules), then friendly strike sortie, Moray priority and finale integration. No additional Moray. [BOMB04 / current queue](M05_BOMB04.md).

CARRIERAA01/02: isolated A2 AA sandbox reuses BOMB04, four 3-HP modules and one cyclic scheduler (430u per site, 2.5s minimum shot interval). CARRIERAA02 uses a standalone DC11 missile and carrier loadout, Picket-style three-pulse audio and red player-local warning, no orange ring. West approach, live Tab/radar contacts, R reset. InstallLoadout migrates the saved lab; playtest pending. No M05 AA integration. [CARRIERAA01/02](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_CARRIERAA01.md).

STRIKE01: user accepted CARRIERAA02; isolated spectator range review of two original Kestrels (1 HP each, 75% Lynx cruise, 2s gap) on the real M05 runway-to-bridge line. Default farthest-only AA, selectable all-four and no-AA control. Shared cyclic controller and unchanged DC11 loadout. Provisional release line 135u before bridge, no real friendly missile; log actual down/release crossing. [STRIKE01](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_STRIKE01.md).

STRIKE02: STRIKE01 farthest-only killed the lead but the trailing aircraft crossed the release line before being destroyed. User approved 90% Lynx cruise and a fixed 450u-to-135u attack run at 50% Lynx cruise, with existing maneuver plumes and unchanged AA. Both aircraft preserve their 2s time gap, continue straight, and return to cruise after the provisional release. Saved lab values updated; playtest whether both are down BEFORE release. No sortie integration yet. [STRIKE02](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_STRIKE01.md#strike02--attack-run-current-test).

STRIKEART01: user reports STRIKE02 farthest-only acceptance (lead down 95.4u before release). Static Gannet strike-airframe and separate large round visual review, with Lynx scale reference. Working name and art pending review; do not replace the proven range-lab aircraft or touch M05 until accepted. [STRIKEART01](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_STRIKEART01.md).

STRIKEART02: user requests compact flying-wing alternative after viewing Gannet. New SB02_StrikeWing with internal payload socket, no visible rocket, no vertical tails. Separate visual review with Lynx, Gannet retained. No changes to STRIKE02 combat or M05. [STRIKEART02](M05_STRIKEART02.md).

STRIKEART03: user requests one final flying-wing art pass. Bury engines, retain rear outlets and sockets, tidy trailing edge, thickness and canopy. RebuildAirframe updates existing SB02 mesh in place; no prefab/scene replacement or combat changes. Review then proceed to range-lab substitution. [STRIKEART03](M05_STRIKEART02.md#strikeart03--integrated-engines--final-good-enough-pass).

STRIKEART04: STRIKEART03 visual review rejected. Wider, sharper SB02 planform with pronounced W trailing edge, smaller canopy and rectangular integrated exhausts. RebuildAirframe updates existing native mesh; preserve prefab, sockets and accepted STRIKE02 combat. User accepted Good Enough; polish deferred. [STRIKEART04](M05_STRIKEART02.md#strikeart04--swept-w-wing-redesign).

STRIKEBOMB01: user confirms the range lab with SB02 internal bomb release and one-shot bridge damage works; redundant second impact and art polish retained for later review. [STRIKEBOMB01](M05_STRIKEBOMB01.md).

CARRIERAA03: shared carrier AA scheduler explicitly restarts a fresh acquisition on an eligible replacement target in the same tick as loss of the current lock. No transferred progress or launch interval changes. Local retest pending. [CARRIERAA03](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_CARRIERAA01.md#carrieraa03--fresh-lock-on-target-loss).

STRIKE03 / MORAY08: user skips the separate full-sortie sandbox and requests M05 integration directly. Two friendly SB02 spawn airborne over the runway at checkpoint 110s, use the accepted approach profile, drop once each and turn home. All surviving Moray prioritize an eligible SB02 over water, including the return leg. Both lost with intact bridge fails after pending drops settle; destroyed bridge succeeds when both aircraft have returned or been lost. Player and airfield failure retain precedence. [STRIKE03](M05_STRIKE03.md). Local compile/Play pending; carrier AA remains a separate integration atom.

The inland relocation (-730,0,0) and C03b/C04/C05a–d rough presentation are accepted. [Cinematic plan](M05_CINEMATIC.md) · [visual passes](M05C01.md). Preserve earlier missions and saved scenes.

## Current show baseline and next work

A peaceful public display for civilian morale, inland from a protected coast. Precision flying and balloon shooting share one adjusted time. The score starts at actual time, adds an outside-corridor penalty and subtracts balloon credits. One Trident girl challenges the player to beat her record (optional binary result, no medals). The show continues whatever the result. Keep the accepted roughly 40-second Staircase. The record holder and threshold remain undecided.

- **Accepted:** Staircase (03), 93 ordered gates, eight optional balloons, x3 outside, -2 s/hit; UX01–UX05 accepted as a gameplay pass. No course shortening, scoring changes or new show mechanics. [UX review](M05_AIRSHOW_UX_REVIEW.md) · [polish/regression history](MISSION_05_POLISH.md).
- **Visual:** Ribbon Vector (07C) and SHOW PULSE Good Enough. Keep lab comparison modes. A displaced recovery-guide issue was reported before overall acceptance; no subsequent fix is claimed.
- **AS01 accepted:** [reusable grandstand and animated instanced crowd](AIRSHOW_STAND01.md) good enough from local screenshot. Performance of several stands not yet measured. Defer art, audio and crowd-reaction polish.

| Next | Deliverable |
| --- | --- |
| OBJECTIVES01 review | One compact objective renderer for all five missions; validate HUD only, no new phase transitions. |
| LIFECYCLE01 | User confirmed normal and F9-skipped opening. |
| COMBAT01–MORAY04 | Playable 3+3+4, static offshore map, dynamic Moray allocation/hunt, discovery pings and tighter spawn. Provisional balance; see next task. |
| MORAY05 + clock | User tested pursuit; speed alone insufficient. Clock retained. [Task](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_MORAY05_TASK.md). |
| MORAY06 | User confirms sustained pressure; provisionally retain. [MORAY06](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_MORAY06.md). |
| LAUNCH01 | Carrier turnaround and 4+2 timing sandbox accepted by user. [LAUNCH01](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M05_LAUNCH01.md). |
| HANGAR01 | Real A2 hangar, taxi entrance and six spawn sockets installed. [HANGAR01](M05_HANGAR01.md). |
| LAUNCH02 | Integrated 4+2 at 35.0s; compile and playtest pending. Then destruction/early-carrier edge cases. [LAUNCH02](M05_LAUNCH02.md). |
| Expand slice | Candidate later waves, carrier pressure, friendly final event. Playtest pacing before locking counts. |
| Finish lifecycle | Staged map reveal, real checkpoint persistence, finale, regression and final polish. |

## SERVICE04 — current saved scene and controls

Open the saved scene for ordinary play. Skip Takeoff is on and Skip Airshow is off, so editor Play/R begin on approach. Turn both skips off to launch with W. Enabling `Mission05Airshow > M05 / Atlas rendezvous > Skip Airshow` starts Play/R aligned 122 units behind RearMouth at Y78 with the show unscored. F6 with Mission Cheats enabled retries the show. F7/F8 are pre-entry QA controls.

Atlas patrols continuously at 45 u/s, 1520/1010-unit straights and R180 quarter turns around the inland show and runway (ROUTE02, centerline X -1450..-80, Z -1700..180, at least 225 units from the effective show corridor); no deadline for the show. Tab shows its actual position and heading and pauses movement. Capture and rear opening unlock after FINISH; existing navigation leads to Atlas. The accepted 0.5 s alignment, climb clearance and remaining-straight guard are retained. LIFECYCLE01 boards, holds Atlas on the capture straight with doors closed, plays the existing C05d combined storyboard on its unscaled clock, restores the camera and releases through the belly. F9 skips only the automatic story in editor Play. One docking per M05 attempt; AtlasSandbox still repeats. COMBAT01 equips Gauss + BOMB03 before the actual release and starts the first wave at manual control; persistent checkpoint deferred. `Start After Atlas` skips the opening for Play/R in editor only (see COMBAT01). The real show result stays frozen; show weapon/HUD are suspended. AtlasSandbox retains the short stadium and separate F6/F7/F8 route tests. See [SERVICE04](SERVICE04.md) for parameters and acceptance/regression checklist.

## AS07 — exhibition weapon

M05 uses a display pulse (temporary name SHOW PULSE), not the lab hitscan. The fixed-direction projectile travels at 400 units/s, with 135 range, 36 sight, 5.5 balloon radius, 2 s cooldown and -2 s per valid in-course hit. It can fire after takeoff; GO resets practice cooldown. SERVICE04 suspends it at FINISH. The shared CombatHUD primary slot reads readiness through IWeaponHudStatus, with RMB EMPTY during the show; no combat input adapter is enabled. The lab remains unchanged. Historical atom descriptions below document their original behavior; current SERVICE04 and UX rules take precedence.

## UX01–UX05 — current play controls

- Approach from the south and cross the entry within ±15° of its direction. After a rejected crossing, follow the approach marker back for another pass.
- When a gate is missed, follow the recovery marker to the inbound side and then through the active gate. Tab shows the same target. OUT ×3 still indicates the outside-time rate.
- GO clears any practice pulse and cooldown. The HUD highlights actual time in flight and the adjusted result after FINISH, with the penalty and balloon bonus shown separately.
- F6 in the editor with Mission Cheats enabled begins a fresh attempt at cruise 100 units before entry. R uses the normal retry path. F7 and F8 remain editor QA controls. [Technical checks and manual acceptance](MISSION_05_POLISH.md)

## AS08a — M05 balloon placement

The existing serialized `StaircaseBalloons.bytes` now matches the independent `mission05-balloons.json` source in the Staircase Tools folder. The original lab layout is untouched. All eight targets are 32–34.5 units from the whole reference centerline; three direct-reference shots and five small yaw corrections (~6 degrees). Geometry/aim windows and estimated projectile impacts are documented in the layout and [polish plan](MISSION_05_POLISH.md). User accepted the placement. F7 uses the same shot threshold but releases at 1.95 s to allow the farther B1 impact.

## AS08b — staged balloon appearance

`revealAfterGates` now controls ordered progress: 1/7/19/32/44/56/68/78 (AS08b tuning: about one third less advance notice) completed gates. Hidden targets cannot be hit; revealed targets inflate from 12% to 108% and settle at full size in 0.8 s, with the hit radius matching the visual scale. Pausing freezes growth, R restores hidden state, and FINISH hides all balloons. Unpopped revealed targets remain available. No time-based or proximity-based unlock, no new scene binding, and no change to the lab. F7/F8 expectations remain unchanged. Manual review pending.

## AS04 — shared mission systems / Tab map

After applying AS04, run **Air Combat > Authoring > Legacy > Missions > M05 Bind shared systems and map (AS04)** in Edit Mode or batch `-executeMethod AirCombat.Mission05AirshowLifecycleAuthoring.BindShared`. This edits only the existing M05 scene and its generated map asset; it does not reimport the AS03 resources or change player/camera poses. Commit the scene and `Assets/_Project/Generated/MissionMaps/Mission05_Airshow_*.asset` plus its `.meta`. Auto Bake Map uses the existing refresh path; save any refreshed scene references after Play.

The common MissionCheats component is enabled, preserving each flag. Skip Takeoff on Play/R uses the exact shared roll/climb endpoint, not the course entrance; timer stays zero until entry. With the flag off, W and R retain the runway cycle. Triple Speed (Space), Infinite Afterburner, No Clip and Invulnerable use the normal editor-only player systems; Allow Early Landing is not applicable before an RTB phase exists. Reference QA F7/F8 can run from Ready or pre-entry Approach; turn off Infinite Afterburner for parity. The combat trigger remains disabled, while shared HP/boost, radar, engine mix, boundary and terrain warnings are installed. The navigation marker points to the entrance or return setup point. The initial operation rectangle is 4000 x 4000, leaving the east sea extension for later. Boundary/terrain failure uses standard flight safety, and R releases failure pause and resets show/FX. The finished score stays frozen during post-show free flight.

Tab uses the standard pausing TacticalMapView, with coast from the actual water mesh, player, airfield, entry, route, next gate, finish and show status. Check Tab/Escape in each phase (clock, flight, QA and audio pause), retry after boundary exit, W with Skip Takeoff off and Play/R with it on, F8 parity and F7 balloon/penalty. Check the existing Shared Settings audit; M05 intentionally starts with flight and combat trigger disabled. No art, combat or landing expansion in this atom.

## AS03 — noncombat lifecycle

Open the saved `Mission05_Airshow` scene and enter Play Mode. To rebind the saved scene from source, use **Air Combat > Authoring > Legacy > Missions > M05 Bind lifecycle (AS03)** in Edit Mode, or with the Editor closed:

```bash
mkdir -p Library
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod AirCombat.Mission05AirshowLifecycleAuthoring.Bind \
  -logFile "$PWD/Library/as03-authoring.log"
```

AS03 binds `Mission05Airshow` on the existing `FlightSession` root, connects the two AS02 anchors and three TextAssets, starts the player at the takeoff anchor and preserves camera clearance (244). The combat trigger and flight at rest are disabled; the common editor-only cheats remain enabled after AS04. The importer copies the versioned Staircase gzip telemetry, command JSON and M05-specific `mission05-balloons.json` as `StaircaseTelemetry.bytes`, `StaircaseCommands.bytes`, `StaircaseBalloons.bytes` in `Assets/_Project/Art/Environment/Mission05_Airshow/AS03/`. Serialized shader references retain the show shaders. The saved scene loads the resources directly at runtime. The AS02 section below describes the earlier airborne review.

Normal play: W on the runway starts the shared 2.2 s roll / 2.5 s climb to Y78. Fly manually to the marked entrance `(0,78,-1000)`, heading +Z, from the south. The entry HUD gives distance/bearing and the gold start gate is visible near entry. Cross forward within 13.5 units of the centre at show altitude; reverse and remote crossings do not start the timer. The time is zero until the crossing, then integrates only the remaining part of that flight step. The entrance is not an extra scored gate. No teleport, automatic approach, fuel refill at entry or flight tuning change. The show retains 93 ordered gates, eight balloons, x3 outside time and -2 s per hit. LMB practice is available from flight handover; only in-course launches and hits award credit. Completion freezes course and balloon results even at 0/8, hides course/targets and leaves free flight; R from any phase resets everything and returns to the runway (or the takeoff endpoint when Skip Takeoff is enabled). FlightSession alone handles R. AirshowSandbox retains its original immediate-start, candidate selection, replay and diagnostic files.

QA in Editor Play Mode:

- W, wait through climb, approach the entrance from south, deliberately pass outside its width or in reverse, verify time remains zero. Turn back, cross forward, verify clock starts. Fly the course and try LMB. R during takeoff, approach, show and after finish; verify clean time, 0/93, 0/8, full fuel and runway pose.
- R then F8 from Ready: isolated editor-only airborne QA, explicitly not the normal launch path. Replays committed commands with the real flight controller fixed steps, starts on the entrance plane, first positive step arms the course. No auto shooting. Expected 93/93, about 40.0451 s, outside 0, 0/8; result stable while flight continues. R returns to runway.
- R then F7 from Ready: same isolated replay, fire ordinary exhibition shot at B1's reference aim time (1.478 s), log the result, release to manual at about 1.95 s (expected impact ~1.80 s). Expect 1/8 and -2 s credit; steer away from the active corridor until the HUD shows OUT x3 and outside time accrues, then turn back to the current gate. Verify no skipping, repeat R and confirm all eight targets restored. This is a separate shot/penalty QA scenario, not an automatic completion claim.

Local Unity 6000.6.10f1 Play Mode QA on 2026-12-06 called the production launch and retry methods because batch mode has no focused Game view. It drove the normal flight motor from the runway across the entrance and through 93/93 gates in 40.0458 s, with zero outside time and 0/8 balloons. The result stayed fixed during free flight. A separate probe rejected remote and reverse entry, hit B1 for exactly 2 s of credit, accrued 1.565 s outside at x3 and verified reset of position, course, targets and boost. Physical keyboard input and flight balance still need manual review.

## AS02 — separate coastal scene

Open the saved scene from **Air Combat > Authoring > Legacy > Missions > M05 Airshow (AS02)** in Edit Mode. The create-only authoring method is also available from Git Bash at the repository root with the Editor closed (`UNITY` is the actual Unity.exe path):

```bash
mkdir -p Library
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod AirCombat.Mission05AirshowAuthoring.Create \
  -logFile "$PWD/Library/as02-authoring.log"
```

This synchronous method copies the saved AirshowSandbox into `Assets/_Project/Scenes/Missions/Mission05_Airshow.unity`, replaces its flat field with a continuous coastal ground/bed and WATER09-derived sea, and saves only the new scene and M05 art under `Assets/_Project/Art/Environment/Mission05_Airshow/`. Subsequent invocations open the saved M05 unchanged; no regeneration, no source-scene, shared prefab/material, render-settings or Build Settings writes. Missing source assets or existing orphan M05 paths cause an error rather than overwriting them. Commit the new scene, generated art, and their metas after local review.

The preview preserves the lab's airborne Lynx pose `(0,78,-1000)`, heading +Z, shared flight/camera/lighting, and existing course/balloon behavior. Only M05 disables the practice grid and selects the committed Staircase for F7/F8/F9. The original lab retains scratch-candidate selection and grid. The lab's diagnostic output files under `Library/AirshowRuns/` remain shared scratch files. Play the new scene, F9 manual or Shift+F8 reference, F12 compare, R retry. On 2026-12-06 the Unity Play Mode reference replay with Ribbon Vector completed 93/93 gates in 40.05 s with zero outside time. Eight targets loaded and six AS01 instances initialized 1,267 spectators. The flight-camera capture shows the corridor clear of the venue geometry at entry. Full manual flight, shooting balance and crowd profiling remain to be checked.

The existing Airfield_B used in M03 is placed with a 45-degree runway heading at XZ centre `(-430,-1430)`, with its authored pavement height, aligned toward the show start. `M05 / friendly runway center` and `M05 / takeoff spawn` are scene-only children of the airfield; `M05 / Phase anchors/Staircase start (airborne)` preserves the reference pose. AS03 can bind the existing scripted launch to those anchors; AS02 intentionally starts airborne and has no mission phase machine. Keep takeoff and course reset origins distinct when integrating. The coast is east of the show, with water geometry to X6000; current lab extent remains unchanged and no expanded map or combat actors are enabled. Six AS01 prefabs have independent seeds; tents and fencing use shared materials, flags/planters, static Kestrels/Lynx, Mantis hardware, cargo and low CL06 outcrops reuse existing geometry without gameplay components. Colored smoke, final environment art, spectator reaction/performance polish, and mission lifecycle remain deferred.

## Planned campaign flow — coastal Airshow / Assault Carrier

1. **Show (accepted):** peaceful public display and optional record. Preserve score regardless of later outcome; no deadline for starting.
2. **Atlas (motion accepted):** manual boarding for an apparent routine transfer after FINISH. Existing loop and capture guards remain. Freeze earned show score.
3. **Interruption (rough storyboard accepted, integration pending):** existing carrier-to-coast cinematic, then only one rearm to combat Gauss LMB + BOMB03 RMB, belly release and handoff. No second mandatory Atlas visit. Expanded bounds/map reveal later; use pre-authored terrain rather than regenerate it. Eventual checkpoint at manual handoff preserves actual show result and correct world/encounter state; allow checkpoint retry or full restart. Debug skipped score is not a real result.
4. **Airfield defense and counterattack (candidate):** first wave 3 fighters + 3 bombers, fighters visually lead; bomber role/objective beat still needs implementation. Candidate wave two 4+2; reserve 2–3 fighters if useful, not six by default. Advance the encounter toward the carrier between waves as pacing permits. Exact spawn timing, count, overlap, failure threshold and third-wave presence depend on combined playtest. Protect special friendly aircraft at the airfield. Use accepted role liveries; no permanent wingmen. Contextual Gauss cue hint remains planned. Do not equate difficulty with enemy count.
5. **Naval phase (candidate):** Moray SUB10 Good Enough in isolation, radar-only hidden contact, surfaced window, accepted departure and live arcade round. Preserve tuning for first combined pass; hidden silhouette rejected for now. Carrier's own fictional defense is supplemental pressure. Mix types rather than make any single unit overwhelming; no fixed counts or carrier defense values approved. [Moray](MORAY.md).
6. **Friendly counterattack (candidate):** special friendly aircraft carry the authored final event, not the player destroying the hull. Prefer conspicuous command/sensor module on the carrier and a readable destruction/retreat story beat. Exact target model, event and effects are TBD. Compare one versus two friendly aircraft. For two, proposed one successful strike counts as primary success with losses; both succeed = ideal; both lost before strike = failure. Not approved outcome rules. Surviving Moray may prioritize the friendly aircraft in a scripted escort phase; consider an urgent departure branch when time expires. Player should retain agency; do not make friendly losses depend on uncontrollable RNG. No exact deadline set.

### Development order (2026-12-08)

- Freeze accepted show, Atlas motion, rough cinematic, Harrier fighter/role art and Moray SUB10. Retain their independent review scenes and accepted assets.
- Prototype bomber route/objective and first mixed 3+3 wave. Create post-cinematic debug start, use normal Lynx flight/HUD/Gauss+BOMB03, independent retry. Verify a playable short slice before adding scope.
- Expand wave pacing and route toward carrier; add Moray and carrier pressure, then friendly event and outcome tests. Exact wave counts and success rules are hypotheses. Playtest in context, not isolated tuning.
- Connect full lifecycle, expanded map, real rearm, checkpoint, dialogue and final art after combat slice works. Keep M01–M04 frozen. First-act finale should be substantial but approachable. No full hull HP boss, no new permanent wingman system. All encounters are stylized fictional game systems, not realistic tactics.

## Sandbox and flight lab

Open existing `Assets/_Project/Scenes/Sandboxes/AirshowSandbox.unity` via `Air Combat > Sandbox > Flight > Airshow`. Do not regenerate. 4000 x 4000 flat field, 100-unit grid, airborne spawn (0,78,-1000), +Z heading. Camera authored Y322 gives 244 clearance (AIRSHOW01-CAMERA). R restores pose, bank, cruise and fuel; H debug toggle. Normal W/S/A/D/Shift. F4 short scripted demo/manual; F5–F8 lab controls below; F9/F10 course, F11 clear, F12 compare styles. Shift+F8 reference with course/balloons. Exhibition LMB only while matching Staircase is active. No campaign boundary or tactical map yet. GAMEPAD01 is required but deferred; sandbox can be used for analog tests.

`FlightInput` (signed steer, boost, maneuver, precision, editor triple-speed request) is intent; `IFlightInputSource.Read(dt)` supplies one sample per enabled unpaused Update. `FlightController.SetInputSource(source)` selects the source; null restores keyboard. S priority, focus, pause and ordinary motor/fuel rules unchanged. No direct Transform driving or separate simulation equations. F4 demo ~6 s and returns to keyboard at completion; R clears source. Preserve M01–M04 input regression (W handover, S priority, A/D, Shift, Space cheat, pause/focus/R/landing).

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

AIRSHOW06A-FIX: user confirms the time penalty and red feedback work, but reports a jump three or four gates ahead after leaving the corridor. The previous lookahead could re-arm after a recovery crossing. Remove lookahead and its latch entirely. Only a swept forward crossing of the current gate advances, exactly one gate at a time. A non-final gate accepts a modest near miss up to 4 units beyond the effective half-width (still subject to continuous outside-time penalty); the final gate requires the effective width. Remote crossings, reverse crossings, preview gates and elapsed time cannot advance progress. A larger miss requires returning to the current gate, not to the start. No gate/skip points in the player result.

The corridor test uses XZ distance to the cached centreline of the active section only. The next four gates and rails remain visual previews; a later branch cannot clear the penalty before the current gate is crossed. Width plus edge tolerance is used for classification. Each actual flight step contributes time at x1 inside, x3 outside, using midpoint integration with subdivisions of at most about one unit / 20 ms at ordinary speeds (128 slices maximum). Gate crossing splits the final step at the actual crossing fraction. Both rails, gate markers and time label turn red outside and restore normal colors on re-entry. No change to physical speed, fuel, pause or Time.timeScale. Adjusted time freezes on the last crossing; the sandbox logs actual time, outside seconds and near misses. R resets all progress, time and colors. Scratch `course.json` schema v2 stores width, tolerance, multiplier and geometry; reference timestamps are informational only.

The constructor rejects a reference unless it crosses every gate with essentially zero outside time. Local regression: F9 Staircase, leave current section, cross preview gates 1–4 (must not advance or clear penalty), return to current gate and cross forward, try a modest near miss, larger miss, reverse crossing, long turn, final gate and R/F11. Check that clean flight still has no penalty and 2 s outside adds about 6 s to displayed time. User reports the jump appears fixed and accepts continuing to 06B.

## AIRSHOW06B — exhibition balloons and time credit

F9 with the committed Staircase reference (or a byte-identical copy in `Library/AirshowRuns/candidate.json`) loads all eight positions from `Tools/Airshow/AIRSHOW05/03-staircase/balloons.json`. Match the command SHA-256 before loading the layout. Other candidates and F10 recordings remain course-only. No scene edits or installer. The target coordinates and flight commands are unchanged. The authored aim timestamps are reference guidance, not activation deadlines; the player may hit a remaining target at any time before finishing. A target can be hit only once per attempt. No separate combat weapon, player damage, physical collisions or damage to other actors.

LMB pressed (not held auto-fire) fires a single yaw-aligned hitscan from the centreline nose position. Default range 135 units, aim line 36 units, cooldown 2 s measured on ordinary course time, not adjusted time. The sight is green when ready and dimmed while reloading. The brief bright shot stops at the first sphere intersection or maximum range; no aim assist or projectile travel in this feel test. The colored balloon envelopes have a matching spherical hit radius of 5.5 units (11 diameter), small decorative knots, and a lightweight confetti burst on a hit. Misses still consume cooldown. The Inspector exposes radius, aim length, range, cooldown and bonus for the next course build. All these values are provisional. Hits outside the corridor are allowed, but do not stop the existing x3 time penalty. Geometry and cooldown, not a one-attempt script, constrain shooting opportunities.

Adjusted time = actual elapsed + outside elapsed * (outside multiplier - 1) - balloon time bonuses (2 s each by default). Display is clamped at zero without discarding credit. The timer, gate order and penalty from 06A-FIX are otherwise unchanged. The HUD shows balloons hit, earned time credit and ready/reload/hit/miss. Finish freezes the time and disables the exhibition visuals/shots. R resets all eight targets, cooldown, effects and credit along with the course; F11 and F4–F8 dispose of the exhibition, and rebuilding loads fresh targets only for matching commands. No shared flight, camera, weapons or campaign changes.

Local gate: F9 Staircase, inspect the first balloon at the turn exit, verify a shot along its centre hits and a visible near miss does not, confirm a held button does not repeat and cooldown is about 2 actual seconds even outside, confirm a hit subtracts exactly 2 s of credit once, test R and F11, finish and confirm the result freezes. Check F10/other candidates are still target-free. Test visibility, radius and sight length before tuning. Unity compile, particle appearance and combined gameplay remain local review gates.

## AIRSHOW07 — сравнение виртуальных коридоров

Откройте существующий AirshowSandbox через **Air Combat > Sandbox > Flight > Airshow** и нажмите **Play**. **F9** загружает текущего кандидата. Если в `Library/AirshowRuns/candidate.json` лежит другая трасса, скопируйте туда `Tools/Airshow/AIRSHOW05/03-staircase/reference.json`.

| Управление | Действие |
| --- | --- |
| **F12** | Цикл **Original → A → B → C → D → E → F → Original**. Режим отображается в строке коридора. Переключение доступно в ручном полёте и во время воспроизведения. |
| **Shift+F8** | Эталонный полёт текущего кандидата с его коридором и шариками при совпадении хеша Staircase. Прицел виден, выстрелы во время воспроизведения отключены. Телеметрия сохраняется в `Library/AirshowRuns/course-replay-result.json`. |
| **F8** | Обычное воспроизведение кандидата в свободном полёте. |
| **R / F11** | Повторить курс вручную с выбранным стилем / снять курс и вернуться к свободному полёту. Стиль сохраняется до выхода из Play Mode. |

- **A · Holographic Ribbon** — прозрачные ленты вдоль краёв, тонкие светлые кромки и шевроны по обе стороны от линии прицела.
- **B · Floating Beacons** — пары парящих ромбов с более крупными маяками у ворот. Там, где узкий поворот поглощает внутреннюю кромку, несколько одиночных маячков очерчивают внешнюю дугу.
- **C · Energy Corridor** — вертикальные полупрозрачные стенки высотой около 5 ед. с градиентом к верхнему краю и слабой волной яркости.
- **D · Aviation HUD** — светлые штрихи и угловые скобы, привязанные к трассе в мире игры.
- **E · Ribbon Lite** — шевроны реже и слабее. Непрерывная лента на стыках и внутренних радиусах.
- **F · Ribbon Vector** — тёмное полупрозрачное полотно, бирюзовые края с тонкой светлой кромкой и янтарный акцент на подходе к активным воротам.

В новых режимах видны текущая секция и до четырёх следующих, дальние показаны слабее. Новая секция плавно проявляется. Предыдущая затухает не дольше 0,16 с, а на финише коридор скрывается. Янтарные метки обозначают текущие ворота. Когда расчёт курса отмечает выход, коридор и строка времени краснеют. При возвращении в текущую секцию восстанавливаются обычные цвета.

Новые границы строятся по тем же отсчётам центральной линии и эффективной полуширине, которые использует курс. Они визуально стыкуют ближайшие секции. Штраф продолжает рассчитываться только по активной секции, поэтому соседняя видимая ветка сама по себе штраф не снимает. Небольшой вертикальный сдвиг разметки оставляет отдельный слой для Lynx, шариков и короткой линии прицела. В Original сохранены исходные линии на номинальной ширине.

### Скриншоты Staircase

Каждое сравнение снято с игровой камеры в одном состоянии полёта, с одинаковыми положением Lynx, курсом и масштабом. В подборках показан вывод камеры. Служебная панель песочницы видна в Play Mode.

- [Смена направления на связке, 20,48 с](AIRSHOW07/staircase-reversal.png)
- [Выход на B5, 21,67 с](AIRSHOW07/staircase-balloon.png)
- [Длинный разворот перед B8, 35,41 с](AIRSHOW07/staircase-long-turn.png)
- [Красная индикация при отклонении от первого участка](AIRSHOW07/staircase-outside.png)

В Unity 6000.6.10f1 с D3D11 воспроизведение прошло 93/93 ворот за 40,0451 с с нулевым временем вне коридора. Экспорт геометрии совпал побайтно с исходным курсом, телеметрия совпала с прогоном до изменений. При смене режимов проверены положение самолёта и камеры, номер ворот, фактическое и скорректированное время и состояние выставки. Отдельное отклонение показало красный цвет и рост скорректированного времени. Вызов штатного сброса очистил время, прогресс и признак выхода из курса.

Ограничения: на длинном развороте часть следующих секций может уйти за край кадра при штатном движении камеры. Стенки C видны тоньше, если проекция камеры совпадает с их плоскостью. На тесных дугах стыки разметки показывают общую форму маршрута, а HUD остаётся ориентиром для штрафа и текущих ворот.

### AIRSHOW07B — Ribbon Lite

Шаг пар шевронов вырос с 16 до 24 ед. Это примерно на треть меньше отметок на единицу длины. Яркость цвета и непрозрачность шевронов составляют 75% от Ribbon, чтобы края оставались основным ориентиром.

В исходном Ribbon отдельные полупрозрачные полосы на сгибах могут пересекаться и давать поперечные полосы. Lite рисует весь видимый участок одной поверхностью по расстоянию до тех же отрезков центральной линии. На стыке соседние секции сходятся к общей прозрачности. Границы, красное состояние и затухание используют данные курса и существующее окно видимости. Исходный Ribbon остаётся в цикле **F12**.

На эталонном воспроизведении Staircase сравнили обычный поворот около 12,36 с, смену направления около 20,48 с и длинный разворот около 35,41 с. Отдельно проверили красную разметку при выходе и уменьшение непрозрачности пройденной секции до нуля. Эталон прошёл 93 из 93 ворот за 40,0451 с без штрафа. Экспорт геометрии и телеметрия совпали с AIRSHOW07.

- [Ribbon и Ribbon Lite на трёх поворотах](AIRSHOW07/ribbon-lite-turns.png)
- [Красная индикация в обоих режимах](AIRSHOW07/ribbon-lite-outside.png)

### AIRSHOW07C — Ribbon Vector

Отдельный вариант на той же непрерывной поверхности, что у Ribbon Lite. Кромка показывает силуэт поворота, внутренний пунктир даёт ощущение направления, а парные указатели оставляют свободной линию прицела. На прямых указатели реже. Короткий янтарный акцент перед текущими воротами отделяет их от следующих. При выезде лента становится красной. Сохраняются штатные окно видимости и затухание пройденных участков.

В Unity проверены смена направления, выход на B5, длинный разворот и красная индикация. Эталон Staircase прошёл 93/93 ворот за 40,0451 с без штрафа. Геометрия и телеметрия совпали с AIRSHOW07B. [Кадры с игровой камеры](AIRSHOW07/ribbon-vector.png)

Ribbon Vector — предварительный фаворит по скриншотам; пользователь также предпочитал Beacons. Не удалять варианты и не тратить время на дальнейшие итерации в пустом поле. Следующий тест — AS02, фон из простых объектов и трибун, затем AIRSHOW06C. Окончательный выбор только в движении. Быстрый снаряд вместо hitscan остаётся возможным, если первый проход окажется слишком лёгким или визуально неудачным.
