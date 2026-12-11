# M01_MOUNTAIN_CHUNK02A — continuous paint only

2026-12-11. CHUNK02 is the working visual baseline (user confirms direction, density, form); CHUNK03 rejected (reconstructed geometry, reduced density, regular grid and triangular snow). Preserve CHUNK02 mesh, transform, normals, UVs, submesh/index order, collider/radar and lighting exactly. No new mountain object. No new cage, no geometry generation. Local rock geometry detail deferred to a separate pass.

## Run once

Exit Play Mode; open one clean saved scene. After applying patch:

```bash
unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk03Authoring.Select02();' && bash Tools/Blender/M01_MOUNTAIN_CHUNK02A/run.sh --render && unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk02APaintAuthoring.Install();'
```

The existing fixed CHUNK03 selector switches back to CHUNK02 and bakes its isolated map (the last geometry selection). The paint installer itself neither selects geometry nor bakes the map. Do not use the older CHUNK02 selector with three objects present. If imports are still running, retry only `Install()` after they finish. If already baked, don't rerun Blender; source `.blend` and export must remain unchanged.

The builder reads the actual `chunk02_mesh.json`, `palette.json` and editable CHUNK02 `.blend`. Validates all positions, indices, flat flags and loop UVs against the export; rasterizes top faces into the existing 500u UV projection; closes gaps, smooths material boundaries, removes small islands, expands rock only near existing steep exposure and suppresses narrow snow tips. Continuous rock/snow mask PNGs and a new editable `.blend` (three packed atlases) are under `Resources/Blender/M01_MOUNTAIN_CHUNK02A/`. The same albedo atlas is assigned to all three original material slots without editing any face material index. Grass remains sampled F `#709B58` on the reported local run; snow unchanged `#E2D1BF`; rock trial `#818086` versus `#69686D`. No emission, global light change, normal map or displacement. Same noise field/seed/weights as CHUNK02 at 0/6/12%; increased atlas resolution 1024. The mask and base rock tone change together; exact appearance in Unity not yet approved.

The Unity installer checks the exact original native mesh path and exported positions/UV/index order; preserves the original review materials, and adds three independent material assets in a new bank. Verifies mesh SHA256 (positions, normals, UV, submesh indices, bounds, world transform), exact before/after Y78 edge/fill arrays, native mesh and map bytes. Saves only workbench scene. Auto-map may later refresh its fingerprint on Play as usual; geometry unchanged. F4 toggles original/continuous paint at the same noise amplitude, F5/F6/F7 selects 0/6/12% on either. Default new paint B; compare F5 with F4 first. No additional obstacle or runtime mesh work.

Offline verification: synthetic CHUNK02 exports tested separately; actual local .blend, mesh, real F ground, Unity compile/installation and art review must be checked on the user's machine. Do not claim art acceptance from a successful bake. Preserve original M01, F assets, WALL08J and RIDGE sources. Whole barrier remains incomplete.
