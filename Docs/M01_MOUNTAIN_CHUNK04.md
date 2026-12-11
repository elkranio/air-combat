# M01 CHUNK04 — southern continuation / first joined pair

G3 with E face atlas C (12% noise) accepted by user for the first chunk. Keep its exact Unity mesh and Blender source. CHUNK04 is a new adjacent solid, not another variant or a rebuild of G3. CHUNK03 name belongs to a rejected study.

## Run once

Exit Play Mode; open clean saved `M01MountainAuthoringSandbox.unity`, with G3 selected. From repo root:

```bash
unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk04Authoring.Prepare();' && bash Tools/Blender/M01_MOUNTAIN_CHUNK04/run.sh --render && unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk04Authoring.Install();'
```

Prepare exports the expanded actual F ground excerpt. Blender builds the new shape using the accepted G3 mesh as its join reference. Outputs: `Resources/Blender/M01_MOUNTAIN_CHUNK04/` contains the pair `.blend`, mesh JSON, manifest, and Join/South/Overview renders. No new textures. Existing G3 source files and asset are read-only. Retry only Install if the build finished; do not overwrite a completed Blender output.

## Shape / join

Locate the southern high flank from actual G3 geometry, select the crest of a sampled section, extend almost straight south with a gentle X bend and two broad peaks, saddle, steep rock exposure and green foot. The new chunk spans 373u along Z including a 65u overlap collar; 1364 upper / 2940 closed-solid triangles. Whole-face labels, flat normals and existing E atlas. Near the join, material labels follow the old surface where possible. New top blends from sampled G3 into the authored cross-section over 55u. The solids overlap, they are not welded. The collar is buried or crosses G3 obliquely; visible seam / shading mismatch / flicker must be judged in Unity, not inferred from a manifold check.

## Runtime and validation

Only the two new-style chunks active. Old G3 review disabled; pair review controls both materials with F5/F6/F7 (0/6/12%, default 12%). No F4 mesh switching. Unity checks G3 export against native positions, UVs and index order, exact native asset bytes, real F rim burial, closed new mesh, both individual Y78 sections and exact two-solid union, common overlap and continuous southern ridge samples, isolated map obstacle count 2; failure rolls back scene, generated map and new mesh. Previous single-obstacle authoring/select commands do not support this pair. No production scene modifications. Southern mission barrier still unfinished (must extend beyond Z=-1400).

Offline `python Tools/Blender/M01_MOUNTAIN_CHUNK04/test_shape.py`: four synthetic F height surfaces with broadened B predecessor and one full synthetic B/E/F/G2/G3 chain. Each produced 1364/2940 triangles, nine common blocked probes and 32 southern ridge probes, with source unchanged. Actual placement, Blender/Unity compile and installation, exact Unity union, seam visual quality and performance remain local tests.
