# ROCK01 — six green-biome cliff form studies

2026-12-10 | Base master `e077254`. User accepts M01PROD04 forest and ENGINE07. M01's existing powerful desert mesas work as obstacles but the giant flat caps, overlapping blocks and extremely dark/sharp shadows need production polish. Retain the ridge's route-separation function and optional Overlord detour. Future Black Ops canyon runs need narrow authored corridors and readable alternate exits during telegraphed, variable wall collapses; they must never randomly leave no reachable path. No new missions or collapse gameplay in this atom.

Apply/compile, invoke `AirCombat.RockShapeReviewAuthoring.Install()` (menu Air Combat / Authoring / Rocks). Generates a new integrated visual-only saved scene `Assets/_Project/Scenes/Sandboxes/RockShapeReview01.unity` and six real persistent flat-shaded meshes under `_Project/Art/Environment/RockShapeReview01/`. Does not overwrite an existing review, alter original M01, the F banks, global URP, production prefabs, map or collision. Source assets read-only. Uses actual M01 sun/ambient/Daylight Clear and camera projection settings (fixed 50 degrees, yaw zero, optional game-scale ortho 80), shared Locked meadow and one extracted original pine mesh, render-only production Lynx at Y78 as scale reference. Ground intentionally flat; no forest density, slope integration, flight physics or gameplay in this comparison. The palette is shared provisional warm stone, not a color study.

Six individually authored cross-section cages, same 240-unit X extent, roughly 140–170-unit Z extent, highest point 125, buried closed base Y-4. Each has 11 longitudinal stations and 11 profile points; flat faces, coherent material bands, no random triangle color. The authoring validates nondegenerate faces and two-face incidence of every indexed cage edge before persisting. Closed cage topology is not yet a production collision approval.

| Variant | Direction |
| --- | --- |
| A1 | Continuous asymmetrical broken ridge, narrow crest and tapering shoulders |
| A2 | Twin high points and saddle, shifted crest, sharper end transitions |
| B1 | Near-vertical limestone buttresses, recurring ribs and broad summit slope |
| B2 | Fractured wall, irregular alternating teeth and jagged crest |
| C1 | Inclined rock bands with stepped front and sloping rear |
| C2 | Stronger terraces and irregular elongated escarpment |

Open review and Play. `0` overview, `1`–`6` select variant, `G` switch full specimen framing / exact nominal game scale. Camera fixed world yaw. Evaluate power/scale, silhouette, large/medium facet hierarchy, shadow readability, potential for precise passage boundaries, not realism. Current shadow settings are deliberately identical; shadow/palette trials follow selection. These are isolated single-piece masses, not an already integrated canyon kit. No Unity execution or profiler results asserted; check Console and visual comparison locally. After choosing shape, test palette, lighting/shadows (including GPU frame-time), joins and actual corridor construction, then production collision/radar/map/wreck impacts.

### ROCK01A — installer recovery

Local compilation passed but activation of the new additive review scene failed. The installer now captures M01 ambient settings, creates a single empty review scene, and reads the saved M01 light/camera/volume through an isolated preview scene. It closes the preview and verifies scene ownership before saving. No geometry, palette, production scene, or runtime changes. Apply this incremental patch on top of ROCK01, compile and rerun `AirCombat.RockShapeReviewAuthoring.Install()`; do not reapply the original patch. If the original failure left the output folder without a scene, inspect it rather than deleting existing assets blindly. Local Unity retry pending.
