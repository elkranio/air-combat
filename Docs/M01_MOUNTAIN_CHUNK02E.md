# M01 CHUNK02E — controlled paint comparison

2026-12-11. Keep CHUNK02B's broadened crown. CHUNK02D contour shape was too rounded even though subpixel AA removed the staircase. Compare all proposed material approaches before choosing; do not generate or reshape a mountain.

## Run once

Exit Play Mode; open the clean saved `M01MountainAuthoringSandbox` with CHUNK02B and D installed. In Git Bash:

```bash
bash Tools/Blender/M01_MOUNTAIN_CHUNK02E/run.sh --render && unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk02EAuthoring.Install();'
```

If imports are still running, retry only Install after completion. Builder refuses to overwrite an existing editable `.blend`. It takes the saved B source and A masks, checks B export provenance and actual Blender positions, faces and UVs, bakes nine textures and saves an independent `.blend` with two additional UV layers and all material modes. `--render` produces four C-strength comparison images; Blender lighting is a preview, not Unity URP/ACES.

## In-game comparison

Starts with cleaned face regions, zero noise. F4 cycles:

1. Clean face regions — majority sample A coverage on actual B triangles, remove isolated face labels where all three edge-neighbors agree. Continuous intra-material noise, same palette as polygon masks.
2. Faceted polygons — trace original A mask boundaries including holes, simplify into straight segments at nominal 4u rock / 3u snow tolerance, guard area drift and reject self-intersecting polygons, rasterize 4x4 coverage at 2048² without blur. Continuous noise.
3. Protected contour — identical faceted polygons and noise field, suppress noise in a narrow neighborhood around the borders.
4. Flat face noise — same labels and atlas as mode 1, each face samples its centroid colour uniformly.
5. Legacy CHUNK02 original, D subpixel, C binary, A soft, then back to mode 1.

F5/F6/F7 select 0/6/12% linear noise independently in all modes. Start on F5 to compare face versus polygon boundary styles, then F7 to distinguish continuous, gated and per-face noise. Modes 2 and 3 have identical zero-noise PNGs by design; modes 1 and 4 have identical zero-noise face colours. Legacy original uses its original palette and is a reference, not a controlled colour comparison. No lighting, silhouette, UV domain, geometry or gameplay redesign. New polygon tolerances and face label cleanup are experimental, not final authored art.

Unity uses the exact original B mesh for polygon modes; face modes use copies with UV0 alone remapped to a padded atlas (continuous or centroid sampling). Installer verifies original face-corner order, hashes positions/normals/index order/bounds/transform, verifies both copies and exact Y78 arrays before saving. Only the original scene object and obstacle remain; Play Mode changes MeshFilter references only between geometrically identical meshes. No map asset changes, no runtime rebake caused by comparison. Original B asset and legacy material assets unchanged. The 9 uncompressed 2048 atlases are temporary comparison assets; retain only the winner after review and profile before production. Do not select different geometry in this paint study.

Offline verification: full bake from retained synthetic A mask fixtures, identical input B JSON SHA256, valid UV ranges, flat centroid UV equality, polygon/guarded F5 PNG equality and F7 difference; additional contour/face tests at synthetic ground levels -12 and 36. Actual Blender/Unity compilation, installation, real scene masks and visual acceptance remain local checks. No production readiness assertion.
