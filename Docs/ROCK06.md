# ROCK06 — stepped massif reference study

2026-12-10 | Independent study from the user's second reference (cool gray angular rock, broad broken summit, foreground buttresses and talus blocks). Not another iteration of the ROCK05 snow peak, not a canyon. Target: reusable standalone landmark / natural map divider. Keep ROCK05/05B/05C, campaign, lighting, URP, camera and flight settings unchanged.

## Build and review

In the repo root, after applying the patch:

```bash
bash Tools/Blender/ROCK06/run.sh --render
unity recompile
```

Exit Play Mode; save any intended scene edits (or reopen/discard explicitly). Wait for FBX import, then run `unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Rock06ReferenceAuthoring.Install();'` or choose Air Combat / Authoring / Rocks / ROCK06 - Stepped massif fly-around. Requires the saved original ROCK05 flight sandbox. Creates `Assets/_Project/Scenes/Sandboxes/Rock06ReferenceSandbox.unity` by copying the original flight scene and replacing only its mountain instance. Reuses the meadow, lights, shared Lynx/flight/HUD and reference-flight encounter; no weapons or collisions, no Build Settings changes. Existing destination opens without regeneration. Dirty-scene checks report individual states, never silently save or discard.

Play: A/D steer, W boost, S tight turn; 1/2/3 select x0.3/x0.5/x1 (default x0.5), Q/E rotate the imported model by 30 degrees, R restart from common approach. Rotation changes the model, not the camera. No collision, radar obstacle, or terrain contact added. Uniform scale affects height: nominal peak 81.9/136.5/273 versus flight Y78. Judge silhouette, footprint, large-scale hierarchy and readability first, not final obstacle boundaries.

## Geometry and assets

`Tools/Blender/ROCK06/author_cage.py` contains authored height/footprint anchors and reproducible offline triangulation (numpy/scipy only needed for editing the cage). `cage.json` is the checked-in source for `build.py`, which uses Blender's bundled Python with no external packages. One connected stepped massif and six independent small talus fragments. The main body has 326 triangles including the buried underside, total 370 triangles. Offline validation checks each body for nondegenerate faces, positive volume and closed oppositely wound edges. No wireframe texture, random per-triangle color, snow or tree pass; cool gray stone family with subtle crown and talus tone. The warm plain preview ground is Blender-only, not exported. The Unity scene keeps the green ROCK05 meadow for comparison in game context.

Generated editable source and optional two reference renders: `Resources/Blender/ROCK06/`. Exported three render partitions: `Assets/_Project/Art/Environment/Rock06Reference/ROCK06_Reference.fbx`. New URP materials saved under its `FlightMaterials/`. FBX bounds about 1070 x 281 x 606 checked at install. No new runtime generation, no new physics. The backside and exact depth cannot be recovered from a single reference; they are authored interpretations. Blender execution, Unity compile/import/Play and performance are not verified by patch author; test locally. Compare x0.3/x0.5 first, then rotate and review the north and south profiles. Keep this study separate until visual acceptance.
