# M05 cinematic — current handoff and atom plan

2026-12-07. Active next work for Trident Elite. This is a fixed fictional cinematic and visual presentation, not a physical weapon simulation. M01–M04 gameplay stays frozen. Preserve the accepted show score, Atlas docking lifecycle, shared camera, inputs and all saved scenes.

## Accepted baseline

- M05 Airshow and Atlas automatic docking/release: Good Enough. The real story hold, emergency rearm, checkpoint and expanded combat phase are not implemented.
- A2 carrier is placed in the saved `Assets/_Project/Scenes/Missions/Mission05_Airshow.unity`; keep its provisional placement for now. C02a compact decorative deck and C02b scenic sequence are accepted. Do not rebake or change them as part of C03b. Review in M05 Play with F10, F11 and F12.
- DC03b exterior and DC03c scenic fragment art accepted. C03 reveal is accepted as a first pass; C03b full-size longitudinal reveal is ACCEPTED (Good Enough) by the user; further polish deferred. Open `Assets/_Project/Scenes/Sandboxes/DC03SeparationSandbox.unity` or Air Combat > Sandbox > Art > Carrier > DC03c separation review. F6 scale, F7 rotate, F12/R replay, Space pause, arrows scrub. No mission integration yet.
- Bulwark clean and damaged variants accepted. Deferred polish: fire sits too far inside the damaged prop. Preserve both prefabs and their review scenes.

## Next atoms, in order

| Atom | Scope | Acceptance |
| --- | --- | --- |
| C03b (accepted) | DC03c graphic reveal now reveals the accepted longitudinal row at full size as the exterior opens (no scale-in), then eases into the accepted final composition. External shell artwork and independent scrub/replay retained. | Clear visual composition at close and game scale; reversible playback. |
| C04a (installer ready; local review pending) | Add three Bulwark exterior prefab instances and render-only service-area dressing to the saved M05. | Looks like an inhabited location, reads in a wide shot; show area and mission state unchanged. |
| C04b | Separate cosmetic animation pass for Bulwark: authored poses, decorative rotation and stylized visual effects. | Each prop plays and resets reliably, without combat or targeting systems. |
| C04c | Independent coastal story test using render-only stand-ins, without carriers. Author visual cues for airborne flashes and transitions to damaged props. | Repeatable visual sequence; no collision, ballistics or adaptive engagement logic. |
| C04d | Full ensemble review (18 scenic actors in the initial storyboard). Verify that the authored X-of-Y visual events occur once and the final visual state resets. | Same scripted event counts on replay, independent of frame rate. Final X is a storytelling choice, not a simulated interception metric. |
| C05 | Camera director: connect existing carrier shot, reveal and coastal scene. Skip the long water crossing. | Clear action and transitions; camera restores standard gameplay view. |
| C06 | Atlas story integration: hold at boarding, story playback, emergency rearm and return of control; preserve show result and retry contract. | Repeatable mission transition, no regression to existing show or docking. |
| C07 | Presentation polish: sound, smoke, fire, flashes, dialogue and final framing. | User visual/audio acceptance. |

## Architecture and review gates

Separate the authored story event list (Scenario), scene-local visual playback (Presentation), and camera choreography (Director). The event list fixes the narrative outcome; it does not calculate real-world engagement behavior. Do not introduce gameplay weapons, targeting or damage simulation for this cinematic. Maintain a debug replay entry and full state restoration. Author new integrated review scenes under `Scenes/Sandboxes/`; standalone packages go under `Assets/Experiments/`.

**C04a local installation:** apply the patch, let Unity compile, then run Air Combat > Authoring > Bulwark > M05 Install coastal visual set (C04a). The installer opens the existing M05, checks that the proposed scenic footprint is on flat ground outside the show rectangle, adds one scene-local group, and saves only that scene. Re-running selects the existing group without rebuilding it. Existing Bulwark prefab instances retain their visual hierarchy; the service workshop, quarters, cargo and flag use mesh/material copies only. Pavement and low rails have no colliders. No new gameplay actors, map changes, runtime components or shared asset edits.

Use the two adjacent M05 Review coastal set menus for approximate game-scale and wide orthographic Scene View framing, without changing the saved gameplay camera. Inspect the three props, pad edges, service area, perimeter, ground contact and overall readability; placement and framing are provisional visual choices. Run the existing M05 Play review (show, Atlas, F10/F11/F12) to confirm no regression. Commit the saved scene after visual acceptance; C04b is next. No Unity execution or generated scene is claimed by this patch alone.

Each atom: one small patch with docs, `git apply --check`, local Unity compile/Play review, commit green. The post-relocation regression is still pending: `bash Tools/Unity/Regression/run.sh --build-player`. Do not claim a new Unity result without executing it.

## Cleanup and deferred audit

The one-time SCENES01 and EXPERIMENTS01 migrations are archived outside Assets; the regression and active authoring tools remain. The C03 preview owns transient visual objects and cloned meshes; clean them up if the component is removed, and hide its visual group while disabled. No saved scenes, production assets or GUIDs are removed by this cleanup. All current review scenes are still useful for later polish. Before a destructive asset cleanup, run Air Combat > Tools > Audit scene reachability (CLEAN-03C) and review `Temp/AirCombat-scene-reachability.txt` against dynamic loads and authoring sources. Unreferenced by a scene is not proof of safe deletion.
