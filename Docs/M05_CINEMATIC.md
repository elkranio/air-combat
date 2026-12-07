# M05 cinematic — current handoff and atom plan

2026-12-07. Active next work for Trident Elite. This is a fixed fictional cinematic and visual presentation, not a physical weapon simulation. M01–M04 gameplay stays frozen. Preserve the accepted show score, Atlas docking lifecycle, shared camera, inputs and all saved scenes.

## Accepted baseline

- M05 Airshow and Atlas automatic docking/release: Good Enough. The real story hold, emergency rearm, checkpoint and expanded combat phase are not implemented.
- A2 carrier is placed in the saved `Assets/_Project/Scenes/Missions/Mission05_Airshow.unity`. C02a compact decorative deck and C02b scenic sequence are accepted. Review in M05 Play with F10, F11 and F12.
- DC03b exterior and DC03c scenic fragment art accepted. C03 reveal is accepted as a first pass; C03b full-size longitudinal reveal is ACCEPTED (Good Enough) by the user; further polish deferred. Open `Assets/_Project/Scenes/Sandboxes/DC03SeparationSandbox.unity` or Air Combat > Sandbox > Art > Carrier > DC03c separation review. F6 scale, F7 rotate, F12/R replay, Space pause, arrows scrub. No mission integration yet.
- Bulwark clean and damaged variants accepted. Deferred polish: fire sits too far inside the damaged prop. Preserve both prefabs and their review scenes.

## Cinematic atoms

| Atom | Scope | Acceptance |
| --- | --- | --- |
| C03b (accepted) | DC03c graphic reveal now reveals the accepted longitudinal row at full size as the exterior opens (no scale-in), then eases into the accepted final composition. External shell artwork and independent scrub/replay retained. | Clear visual composition at close and game scale; reversible playback. |
| C04a (visual composition rejected) | The original compact service complex is superseded by C04a.2; its saved root is removed by the replacement installer. | User declined the original composition. |
| C04a.1 (relocation complete) | Move the show inland as one ensemble. | Unity batch Play and visual capture complete. See verification below. |
| C04a.2 (six sites saved; visual acceptance pending) | Six separate coastal art props on individual plain pads, with a loose visual rhythm and varied setbacks; supersedes the five-site trial. | Coast-wide composition and individual game-scale framing; inland show and mission state unchanged. |
| C04b (accepted) | Independent Bulwark scenic motion preview: authored turret/pitch poses and short graphic flash cues. | Readable motion/flash at both scales; reversible scrub and replay; no combat or targeting systems. |
| C04c.1 (accepted) | Independent render-only sequence: preserve the full-size longitudinal reveal and add separate visual motion beats for the three scenic accents. | Readable composition in close/game framing; scrub and replay reproduce every pose; original DC03c stays unchanged. |
| C04c.2 (accepted) | Continuous cosmetic light strokes and flash accents in the existing BulwarkScenicSandbox; F8 compares the accepted C04b flashes. | Readable graphic effects at both scales; reversible scrub and replay; no simulated rounds or contact queries. |
| C04c.3–4 (accepted as rough baseline) | Continuous coastal storyboard at mission scale, reused in the real M05 environment. | User accepts the prototype with substantial visual polish deferred. No further iteration now. |
| C04d (deferred) | Full six-site ensemble; use a single representative coastal shot for the current rough cinematic. | Revisit the final world-state presentation later; no additional visual review now. |
| C05a | Carrier initial tableau: lift lowered, six accepted Harrier B visuals, covers closed. | Correct initial pose and deterministic reset. |
| C05b | Reuse the accepted cover and scenic departure animation. | Fixed presentation playback and reset. |
| C05c | Animate the lift rising and sequential visual aircraft departures. | Readable staged movement; no live combat actors. |
| C05d | Connect the carrier and single coastal shot in a rough editor-only M05 timeline. Cut away during the lift/launch sequence rather than waiting for all aircraft to depart. | Clear sequence and restoration of the gameplay camera; no runtime story trigger yet. |
| C05e | Review combined timeline, replay, exit and restoration. | Rough Good Enough pass; no extended polish. |
| C06 | Atlas story integration: hold at boarding, story playback, emergency rearm and return of control; preserve show result and retry contract. | Repeatable mission transition, no regression to existing show or docking. |
| C07 | Presentation polish: sound, smoke, fire, flashes, dialogue and final framing. | User visual/audio acceptance. |

## Architecture and review gates

Separate the authored story event list (Scenario), scene-local visual playback (Presentation), and camera choreography (Director). The event list fixes the narrative outcome; it does not calculate real-world engagement behavior. Do not introduce gameplay weapons, targeting or damage simulation for this cinematic. Maintain a debug replay entry and full state restoration. Author new integrated review scenes under `Scenes/Sandboxes/`; standalone packages go under `Assets/Experiments/`.

Each atom is reviewed as a small patch with docs and local Unity validation before committing. Six C04a.2 sites are saved in M05. The user accepted C04b, C04c.1, C04c.2 and the C04c.3–4 rough baseline, with substantial cinematic polish deferred. Proceed to C05a; C04d is parked. Keep the existing F4 and F10 independent reviews available. The next combined storyboard is debug-only, with player/mission time paused; preserve the saved airshow, Atlas cycle and existing map. The final story has one rearm to combat Gauss + BOMB03, not two. See [revised M05 campaign flow](MISSION_05.md#planned-campaign-flow--coastal-airshow--assault-carrier).

## C04a.1 Inland Relocation

Translation `(-730, 0, 0)` in world units. The airfield, venue, player, initial camera rig and course anchor move in the saved scene. The runway center is now `(-1160, 0.052, -1430)`, and Staircase starts at `(-730, 78, -1000)` with its original +Z heading. The venue's east edge is X −318, at least 695 units west of the beach. The airfield's west edge is X −1258, about 742 units inside the operation boundary. The −700 trial put a fixed outcrop across a footpath. With −750 and −760, floating-point accumulation left F8 about 0.0014–0.0015 units short of the finish plane, outside the existing 0.001 tolerance. The selected −730 placement clears all outcrops and passes the original gate test.

| Coordinate dependency | Source after relocation |
| --- | --- |
| Takeoff, spectators, exhibitions and decorations | The saved airfield and venue roots carry their existing children. Player and camera match the new runway spawn. |
| Staircase, 93 gates, ribbon, recovery and finish | Course placement derives from the authored start anchor. Distances, headings and durations are sampled in reference space before translation. Recovery and finish use the translated gates. |
| Eight balloons and F6–F8 QA | Balloons share the course translation. F6 uses the start anchor, and the original F7/F8 commands run from that anchor. Telemetry, command and balloon files retain their original reference coordinates. |
| Atlas, Skip Airshow and post-show rendezvous | Atlas retains its authored route. Finish unlocks capture, and Skip Airshow continues to derive its start from the rear mouth. The eastbound leg supplied a valid post-show intercept. |
| Radar, Tab, boundaries and review cameras | Radar and Tab read live navigation and gates. The rebaked map updates the runway marker and fingerprint. The 4000 × 4000 bounds, terrain, water and geography texture are identical. F10–F12 frame the existing carrier position. |

Unity 6000.6.10f1 batch on master base `fb29ffb`. The unmodified `bash Tools/Unity/Regression/run.sh` passed before and after the patch (20 Play scenarios, editor authoring and render-profile probes). The final run included `--build-player`, which built the two configured Windows player scenes with zero errors and 16 compiler warnings in unchanged files. M05 was tested in Play Mode. Its regression checks cover Skip Takeoff, Skip Airshow, F6 entry, F7 one hit, the gate 5 miss and recovery guide, F8 and retry. Recovery matched baseline at 2.4520 s actual, 0.3333 s outside and 1.1187 s adjusted.

An isolated Play Mode probe flew continuously from the runway through all 93 gates with zero penalty after a 4.7000 s takeoff. F8 returned 93/93 in 40.0451 s with zero outside time. All eight balloons unlocked at their authored gates and credited pulse hits from staged firing poses, yielding 24.0451 s adjusted. After the clean F8 finish, the flight motor steered to the moving Atlas, captured from astern at 83.2 units, boarded, released at Y78 and preserved the score through handoff. The probe also exercised Radar targeting, the Tab map pause, all three F11 views, the F12 scene reset, F10 exit and restart after docking. The Unity editor's Search indexing exception also appeared on the baseline. The targeted Play checks produced zero gameplay errors. Physical key presses and a human-flown sortie were outside the background batch check.

Visual review used the full 4000 × 4000 Tactical Map and a shot from the standard flight camera 8.6 s into the show. [Tactical Map](M05C04a1/TacticalMap.png) · [Airshow at gameplay scale](M05C04a1/Airshow.png).

## C04a.2 Coastal visual composition

The user rejected the compact workshop-and-three-props arrangement. Keep the existing inland show and placeholder airfield; a larger airbase is a future art pass. The five-site trial established the visual direction; the user requested six sites with slightly irregular spacing and varied setbacks from the water. Six separated render-only coastal sites now establish the fictional setting in wide shots. Each site contains only a plain pad and an instance of the accepted clean Bulwark prefab. No shared service area, roads, fences, buildings or gameplay components. Site count and placement are provisional visual choices, not derived from simulated coverage or engagement rules.

- Open **Air Combat > Authoring > Bulwark > M05 Replace coastal visual set (C04a.2)**. The existing installer source is repurposed, not duplicated. It validates the saved ground under each pad and the existing set hierarchy, builds the six-site set, then removes only the superseded compact or five-site root and saves M05. Re-running with six sites preserves the installed placement; the saved scene is not regenerated.
- **M05 Review coastal set - wide framing** shows coast and inland show in Scene View; **M05 Review coastal set - game framing** frames the selected site (or the middle one by default). These editor-only views do not take control of the gameplay camera.
- Inspect six sites and the absence of the old complex; run the installer again to confirm no duplicates. Verify pads sit on the ground, then Play and check the existing F8 show result, Tab and F10 review. Commit the saved scene after visual approval. No new Unity compile or Play result is asserted by this patch; the C04a.1 test record above remains historical evidence.

## C04b Scenic motion review

`AirCombat.BulwarkScenicAuthoring.OpenOrCreate()` opens or creates `Assets/_Project/Scenes/Sandboxes/BulwarkScenicSandbox.unity`. Use the Unity CLI or Air Combat > Sandbox > Art > Bulwark > Bulwark scenic motion review (C04b). The 5 s preview samples two authored poses and decorative flash windows; no shots, targets or damage are simulated. F6 toggles close/game scale, F7 rotates the review, Space pauses, arrows scrub and R/F12 replay. Existing art and M05 stay unchanged. User confirmed the motion/flash pass in Unity (Good Enough).

## C04c.1 Scenic sequence motion review

`AirCombat.DC03SeparationAuthoring.OpenMotionReview()` opens or creates `Assets/_Project/Scenes/Sandboxes/BulwarkSequenceSandbox.unity`. The first 6.5 s visual study retains the original full-size longitudinal reveal and reuses the accepted render meshes/materials without rebaking them. The three accents sample distinct local graphic poses and the review camera follows their composition. This is a staged motion-graphics shot, not world-space flight, ballistics, or targeting. The original DC03c scene retains its 5 s preview; its existing authoring menu remains available. No M05 or Bulwark prefab changes.

Save any unrelated scene edits and stop Play Mode before the CLI command. Review F6 close/game, F7 rotate, Space pause, arrows scrub and R/F12 replay. Check the transition across the reveal and the staggered motion at several times; all three stay at full scale. Confirm the original C03b review still uses its accepted fan. User accepted this visual pass (Good Enough).

## C04c.2 Cosmetic light-stroke review

Open the existing `BulwarkScenicSandbox` with `AirCombat.BulwarkScenicAuthoring.OpenOrCreate()`. No scene migration or regeneration is required. The preview defaults to moving amber/pale light dashes, with a continuous decorative cue during the existing authored turn and sweep. Each dash is sampled from the review clock; no collision, targets, physical rounds or outcomes are implemented. The original C04b poses and flash-only mode remain available via F8. F6 close/game, F7 rotate, Space pause, arrows scrub, R/F12 replay. Check the sequence at both scales and scrub backwards through the cue. User accepted the timing, color and legibility for now (Good Enough).

Visual tuning follow-up: light-dash length increased by 50% and display motion speed doubled. Cue cadence, lifetime, color and widths remain unchanged. Review in both camera framings; the longer travel may leave the close frame. User accepted the tuning (Good Enough); possible further speed/length polish deferred.

## C04c.3 Cinematic action and visual feel

Open the existing `BulwarkSequenceSandbox.unity` and enter Play Mode. The 7.3 s sequence uses the M05 gameplay projection measured in Play Mode. Pitch is 50°, yaw is 0°, and orthographic size is 80 throughout the default shot. At 16:9 the camera shows about 284 × 160 world units. Bulwark is at 10% of frame width and release is at 84%, 212 world units away. The wider Game View was checked at 2.14:1. F6 widens the view for inspection, F7 rotates it, Space pauses, arrows scrub and R/F12 replay.

- The intact shell enters from the right and opens in a cool flash at 1.00 s. The three full-size actors then occupy separate lanes and cross the water. Both shell halves retain their scale as they leave frame.
- Bulwark starts the long streaks at reveal. Short gaps between runs and small authored changes of the turret angle give each run a distinct shape. At 2.16 s Unity measured 19 visible strokes spanning 168 units from the installation along the screen axis.
- The air flashes occur at 2.68 s and 3.82 s. The last actor continues to shore, where the 5.65 s flash covers the swap to the accepted wreck. The last 1.65 s holds the fire and smoke at the same camera scale. The previous streaks dissipate through the art swap.
- The sandbox references the existing M05 coastal mesh as render-only scenery and uses a local plain pad. A single clock samples the air cues, streaks and camera. Flight paths, turret poses and outcomes are authored for the image. The saved M05 mission, coastal sites and shared assets stay outside this pass.

The M05 reference frame established the scale before edits. The first sandbox pass placed the actors and streaks across the whole shot. Frame review showed the streaks passing too high on screen at both air cues. The correction brought the staged poses together and verified the composition against the coastal backdrop. Final Play Mode captures show the [release](M05C04c3/MissionScale/Reveal.png), [long burst](M05C04c3/MissionScale/LongBurst.png), [first air cue](M05C04c3/MissionScale/FirstAirCue.png), [second air cue](M05C04c3/MissionScale/SecondAirCue.png), [final flash](M05C04c3/MissionScale/Impact.png) and [aftermath](M05C04c3/MissionScale/Aftermath.png).

Verified with the installed `unity-pipeline` skill and Unity CLI on Unity 6000.6.10f1. Compilation and Console checks reported zero errors. Playback finished in 7.32 s at normal speed. Eight checkpoints reproduced across five reverse passes with no object accumulation. The probe checked the fixed projection, full-size release, both air cues, final swap, paused clock and replay restoration. The independent DC03 separation and Bulwark scenic previews started successfully in Play Mode. Clock and state checks used CLI evaluation. Physical hotkeys and the full campaign were outside this pass.

Remaining for user review are the spacing of the beats at normal speed and the contrast of the smaller actors and smoke in the gameplay frame. The shot has no dedicated audio pass. The sandbox is saved and ready for visual review.

## C04c.4 M05 coastal framing review (rough baseline accepted)

The user considers the latest sandbox a usable interim baseline, not final visual acceptance. Reuse its 7.3 s fixed storyboard and sampled effects in the real M05 environment. Open the saved mission with `AirCombat.M05CoastalStoryboardReview.OpenMission()`, enter Play and press F4. The editor-only review acquires `MissionPause.Reason.VisualReview`, creates a separate camera and a temporary visual stage at the fourth existing coastal site, and hides only the original decorative model. The same presentation clock runs at 1.5x (about 4.9 s total); the sandbox remains at 1x. The shot uses the gameplay camera orientation and near-gameplay scale (up to 10% adjustment for the viewport), with the prop pivot at 15% width and the reveal approximately at 85% depending on aspect. The existing storyboard poses and visual effects are not recalculated. F12 replays; Space pauses; arrows scrub; F4 exits, removes the temporary stage/camera, restores the original art and releases pause ownership. R exits the review. The mission scene and prefabs are not rewritten.

The user accepted the result as a rough Good Enough baseline, not a final visual pass. Further timing, effects and staging polish are deferred. The saved sandbox checks remain historical evidence; do not infer additional regression coverage from the user's visual acceptance. This review is not the final Atlas cinematic trigger. C04d stays parked; C05a–e is next.

## Cleanup and deferred audit

The one-time SCENES01 and EXPERIMENTS01 migrations are archived outside Assets; the regression and active authoring tools remain. The C03 preview owns transient visual objects and cloned meshes; clean them up if the component is removed, and hide its visual group while disabled. No saved scenes, production assets or GUIDs are removed by this cleanup. All current review scenes are still useful for later polish. Before a destructive asset cleanup, run Air Combat > Tools > Audit scene reachability (CLEAN-03C) and review `Temp/AirCombat-scene-reachability.txt` against dynamic loads and authoring sources. Unreferenced by a scene is not proof of safe deletion.
