# M01_MOUNTAIN_CHUNK01 — Blender / reference colour study

2026-12-11. First small bespoke chunk on the saved clean M01 mountain workbench. The second generated reference (green broad shoulder, exposed warm grey rock and cream snow) is the art target, not a geometry source. No inherited RIDGE mesh, new chain, copied universal chunk or production promotion. The editable cage is authored in `Tools/Blender/M01_MOUNTAIN_CHUNK01/cage.py`, built in Blender by `build.py`. It is an initial interpretation, not a visually accepted sculpt.

## Run once

Exit Play Mode; save unrelated work. From the repository root in Git Bash:

```bash
unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk01Authoring.Prepare();' && bash Tools/Blender/M01_MOUNTAIN_CHUNK01/run.sh --render && unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk01Authoring.Install();'
```

The first command opens the saved `M01MountainAuthoringSandbox.unity`, checks both old mountain roots are inactive and the new root is empty, exports actual F triangles around X=-150, Z=-720, camera settings, directional light and saved Lynx renderer dimensions. It does not change the scene. The script locates Blender on PATH, via `BLENDER_EXE` or the installed Windows Blender Foundation folders. Blender 4.x/5.x is intended; local executable/API compatibility not yet tested. The builder refuses to overwrite an existing editable `.blend`.

Blender saves `Resources/Blender/M01_MOUNTAIN_CHUNK01/M01_Mountain_Chunk01.blend`, three 1440x810 game-angle renders `CHUNK01_A_GameAngle.png` / B / C, the exact exported mesh JSON and nine baked colour maps under `Assets/_Project/Art/Environment/M01MountainChunk01/`. The .blend opens on B, with packed textures and all three material sets retained. Context and preview renders are generated locally, not supplied by this patch. The F ground geometry is the real triangle excerpt; its preview material and the sized Lynx silhouette are approximations. The Blender camera uses actual orthographic size, pitch and yaw but an authored review focus, not exact live camera lead. Lighting direction/intensity is captured but Blender shading/ambient/view transform is not Unity URP/ACES.

Unity imports the closed Blender exterior with flat normals, shared UVs and the three material sets, validates the buried rim against the actual F bank, validates closed topology and a nonempty local Y78 section, then bakes the workbench's own map. In Play Mode F5 = A (no noise), F6 = B (+/-3% linear albedo), F7 = C (+/-6%). Default B. Same geometry, lights, materials except colour field amplitude, collision and map. No gameplay or production render setting changes. Only one chunk, full mission barrier deliberately absent. Existing scene and source banks are retained; repeat Install only selects the installed chunk. To author later, preserve the editable .blend; do not rerun this first cage builder to overwrite it.

## Reference palette

13x13 pixel median samples of the original 1672x941 second generated reference, top-left pixel origin. These are rendered RGB observations, not measured physical albedo. Use as starting sRGB texture colours and adjust only after game-camera review.

| Role | Sample | sRGB |
| --- | --- | --- |
| Sunny slope | (1540,720) | `#82944B` |
| Medium warm rock | (1245,620) | `#726766` |
| Cream snow | (1490,138) | `#E2D1BF` |
| Open grass, Blender preview only | (350,150) | `#798E4A` |
| Shadowed rock, observed not a separate material | (1065,665) | `#4E4D52` |

B/C use a seeded continuous two-frequency colour field over 500u of local world XY in Blender (Unity XZ), 512px baked sRGB maps; the amplitude is in linear brightness, not per-triangle random tint. Shared coordinates across triangles and materials, no normal map, no displacement, no geometric randomization. Unity uses mipmapped trilinear textures and opaque URP Lit, not a new global shader. A/B/C share the field and the same three palette colours. Noise is an experiment, not a fix for geometry.

## Initial shape and verification

A small asymmetric NE-facing continuous hill: 10 longitudinal stations, 11 cross-section controls, one main high mass on the valley side, secondary green shoulder, localized rock windows and snow. 180 surface triangles plus buried closure (436 total). Hand-set cross-sections and material cells; diagonal choice follows normal continuity; no old ridge deformation. Fit the perimeter below the actual F surface; no extra raised base strip. The footprint is about 404u across its local world bounds (game screen width about 284u at 16:9). Its anchor is chosen from the prior western route study; no new final layout is implied. Later chunks remain unbuilt, and trees/actors are not moved in this study.

Offline: Python syntax, shell syntax, oriented edge incidence, UV bounds and sampled Y78 blocking passed with synthetic ground functions. Actual Blender execution/render, real F sample/footprint seating, Unity compilation, installation, map cache, visual result and gameplay require local checks. The installer enforces real F and section validation; this is not a claim of completed tests. Original M01, accepted RIDGE banks and WALL08J remain unchanged. Run the existing CLIFF_LOCK01 verification before/after terrain authoring.
