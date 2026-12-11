# M01 CHUNK02G3 — Deeper Rock Exposure

Review decision: keep F geometry, B broadened crown, E whole-face paint and 12% default noise. G2 improved the camera-facing rock mass, but needs about one more increment and fewer long grass/rock teeth. G3 is a trial, not approved production art.

## Build and install
From the saved M01MountainAuthoringSandbox with G2 selected, run `bash Tools/Blender/M01_MOUNTAIN_CHUNK02G3/run.sh --render`, `unity recompile`, then `AirCombat.Mission01MountainChunk02G3Authoring.Install()` using the Unity pipeline. Existing G2 editable Blender and Unity assets are read-only. If Unity installation needs a retry, do not rerun Blender.

F4 compares G2/G3 in the same flight; HUD identifies the active mesh. F5/F6/F7 select 0/6/12% noise, default 12%. Editor-only SelectBase/SelectExposure persist G2/G3. F4 is safe only because G3 uses identical geometry, normals, topology and section, not the geometry-changing F comparison.

## Material-only method
Read actual F and G2 exports. Estimate the previous increase in projected rock area using the fixed 50-degree camera and the same approximate facing direction as G2. Expand by a comparable area using weighted world-unit distances along existing faces, more strongly in the middle and tall peak, less toward the ends. Preserve green foot; close short concave notches by shared-edge length and shave newly added narrow tips. Never recolor snow or existing G2 rock. Reassign only grass UVs to the adjacent rock tile in the existing E atlas. No new textures, no geometry rebuild. Log actual face count, projected-area proxy and rock/grass boundary lengths.

Unity verifies G2 source positions, UVs and index order; copies only UVs into a derived mesh and checks vertices, normals, tangents, submesh indices, bounds and Y78. F/G/G2 assets and campaign scene stay intact.

## Offline checks
`python Tools/Blender/M01_MOUNTAIN_CHUNK02G3/test_exposure.py` reconstructs four synthetic F/G2 surfaces using the previous source generators. All four passed: projected rock +31.7–45.8% of G2 (116–119% of preceding gain), rock/grass boundary length -16–42%, 41–59 grass faces converted, geometry and snow UVs exact. These are geometry-based proxies on synthetic surfaces, not actual screenshots or measured Unity pixels. Actual Blender/Unity compilation, installation and review remain local checks.
