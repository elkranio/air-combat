# ROCK05B — connected massif / scale review

> RETIRED by ROCK_CLEAN01 — historical review only. The rejected scene/art may no longer exist; do not reinstall it. See [cleanup and current direction](ROCK_CLEAN01.md).

2026-12-10 | The user successfully flew ROCK05 and provided six images: full scale (1–2), x0.5 (3–4), x0.3 (5–6; last rotated). Smaller compositions suggest a usable landmark. Refine the original reference clone without replacing it or promoting anything to M01.

## Build and fly

Prerequisite: ROCK05 installed locally, its original scene saved. Exit Play Mode, save any dirty scene, then apply the incremental patch. Run `bash Tools/Blender/ROCK05B/run.sh --render` from repo root in Git Bash. `BLENDER_EXE` override supported, as in ROCK05. Produces independent `Resources/Blender/ROCK05B/ROCK05B_Massif.blend` and `Assets/_Project/Art/Environment/Rock05BMassif/ROCK05B_Massif.fbx`. Optional reference and game-angle overview PNGs are Blender renders, not gameplay. Wait for Unity FBX import and script compile, then run `AirCombat.Rock05BMassifAuthoring.Install()` via the Unity CLI or menu Air Combat > Authoring > Rocks > ROCK05B - Massif comparison.

The installer copies the original saved ROCK05 flight sandbox into `Assets/_Project/Scenes/Sandboxes/Rock05BMassifSandbox.unity`. The copy retains the real Lynx, Y78, camera, HUD and free-flight behavior; it contains the original and revised FBX instances, but only one is active. The original instance's transform in the copy is normalized to the imported full-scale bounds so previous manual scaling/rotation is not compounded. Both versions use the original FlightMaterials read-only, with their front apron anchored at Z-120. No new materials, production meshes, obstacle components, terrain query, weapons, URP changes or Build Settings changes. Source scene and original FBX unchanged. Existing destination opens without regeneration.

| Key | Action |
| --- | --- |
| 1 | x0.3 entire composition (nominal summit Y92.4) |
| 2 | x0.5 entire composition (default, Y154) |
| 3 | x1 entire composition (Y308) |
| B | Switch original ROCK05 / ROCK05B, same scale and aircraft pose |
| A/D, W, S, R | Standard steer, boost, tight turn, restart from shared southern approach |

Scale affects terrain and baked pines together, matching the user's manual scale test; aircraft size and height are unchanged. This is intentionally a *visual-only* sandbox. Passing through rock is possible; the green strip is not an authoritative collision boundary. Do not infer flyability or promote the scaled shape from visuals alone. Re-exporting the new FBX updates only the new art; original scene remains a reference.

## Geometry pass

- Retain the original pair of central summit peaks, overall 1220 x 830 footprint, asymmetrical long profile and 308-unit crown. Add individually placed longitudinal ribs, ravines, subordinate spurs, shoulder/hollow pairs, and lower selected apron anchors. Do not use global fractal noise or isolated rocks.
- The original cage assigned entire large triangles to rock/grass/snow. B cuts triangles at continuous interpolated elevation contours, with deliberately varying thresholds along the strike; no texture masks or overlapping skirts. Flat normals, fewer bright warm-rock expanses on the main faces, same palette. This changes snowline and green/rock contact, not just tessellation.
- Pine geometry uses the same style, with clusters redistributed over revised grassy foothills. Keep scale comparison independent of camera or flight tuning. No expensive bake.
- `author_cage.py` reads original checked-in cage JSON (read-only) and reconstructs the new closed cage using NumPy/SciPy offline. Blender script consumes the checked-in JSON with bundled Python, requires neither dependency. The editable mesh is saved as one connected terrain object; Unity export uses material partitions for the visual study, not collision solids.

## Verification

Offline generation: 451 vertices, 856 surface triangles, 898 total; no degenerate triangles; two opposite directed incidences per edge, positive volume. Source geometry preview inspected from low and oblique views; it is not a Blender render or a Unity flight screenshot. The new surface has increased local facet density (especially around the apron and material boundaries); whether the new ribs read at actual gameplay scale must be assessed locally. Blender and live Unity Editor unavailable to patch author; `.blend`, FBX, optional renders, scene import/compile/Play Mode and performance unverified. No collision or production acceptance implied. Compare 1 and 2, toggle B over the same approach, then fly along the feet and around the far side. If the smaller geometry still reads as a single mountain and the feet look integrated, select a scale and next test actual collision cross-sections separately.
