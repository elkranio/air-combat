# M01_MOUNTAIN_CHUNK02 — denser, stepped Blender mountain

2026-12-11. CHUNK01 Blender 5.3 export and Unity visual installation confirmed by the user's screenshots; its huge facets, acid olive grass, brown rock and isolated snow faces were rejected as art. The user's existing F hill is the density/material benchmark, the second generated alpine image remains the mountain art reference. CHUNK02 is a new shape at the same X=-150, Z=-720 anchor in the saved `M01MountainAuthoringSandbox.unity`. It is not a second adjacent mountain and is not approved art.

## Run once

Exit Play Mode; resolve dirty scenes. In Git Bash from repo root:

```bash
unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk02Authoring.Prepare();' && bash Tools/Blender/M01_MOUNTAIN_CHUNK02/run.sh --render && unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk02Authoring.Install();'
```

Prepare reexports the actual F/camera/light/aircraft context and the dominant local shallow green F material's `_BaseColor` (area weighted, radius 320u). It writes `palette.json` with the exact source path and RGB; the F asset is not changed. The builder creates an independent `.blend`, three renders and mesh JSON in `Resources/Blender/M01_MOUNTAIN_CHUNK02/`, nine textures in `Assets/_Project/Art/Environment/M01MountainChunk02/`. It refuses to overwrite an existing .blend. If Blender finishes and the Unity install fails, retry only `Install()` after addressing the error; don't rerun Blender.

## Geometry and review

- 34 longitudinal stations x 27 cross positions, irregular bounded planform: **1716 top triangles / 3668 closed-solid triangles**, vs CHUNK01's 180/436. Main region ~9–13u spacing, outer skirts ~15–18u, versus F's 22u base and 16–18u localized density. Explicit two summits, saddle, a green shoulder, rock scarps, recessed benches and localized gullies. No random height scatter or subdivision of the old mesh. Contiguous snow regions are determined by relief and slope, not a random white triangle pattern.
- Grass starts from the actual nearby F material input, not a rendered screenshot RGB. Rock trial `#69686D`, snow `#E2D1BF`; Unity lighting/ACES remain unchanged. Actual color match is a visual test, not guaranteed (F uses multiple materials and the mountains have different normals). Blender preview shading is still approximate.
- F5/F6/F7 = 0%, ±6%, ±12% continuous linear albedo variation (three seeded spatial frequencies). Default B. Review A first for geometry and colors. Same mesh and lighting in all three.
- CHUNK01 stays intact, disabled. Installer verifies real F rim burial, closed exterior, one active obstacle and nonempty Y78 map, and samples core blocking. The existing independent workbench map is rebaked. Switch between variants in saved Edit Mode via `AirCombat.Mission01MountainChunk02Authoring.Select01()` / `Select02()` or their editor menus. These commands toggle both variants and rebake the map together; do not toggle hierarchy manually. Repeated Install selects CHUNK02. No runtime geometry switching or additional collision mesh.
- Keep original mission, actors, F/forest, camera/light, URP, original mountain roots, accepted RIDGE and WALL08J untouched. Whole southern barrier remains incomplete, no production promotion.

## Verification

Offline: Python/shell syntax, oriented closed mesh, UV bounds, float32 weld/area, sampled buried rim and Y78 sections on synthetic ground. Actual Blender run, Unity compilation, real-ground placement, map bake, Play Mode, visual acceptance and performance remain local checks. Run lock verification before/after terrain authoring. If a check fails, keep CHUNK01 and investigate; do not relax validation. Judge density, altitude and readable forms before tuning noise or authoring the next chunk.
