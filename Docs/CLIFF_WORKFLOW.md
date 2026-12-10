# Cliff workflow — active baseline and constraints

2026-12-10 | Current source: saved `Assets/_Project/Scenes/Sandboxes/Wall04SeamSandbox.unity` at `3a8bf6a` (WALL04RF). The failed WALL05/A/B experiment is archived at [4852b35](https://github.com/elkranio/air-combat/commit/4852b35cef21dcc5d7d50e013f8781fc74f80b10). Do not regenerate or reopen its deleted scene. This is a working visual baseline, not accepted final mountain art or a production collision bake.

## Design intent and next experiment

Mountains are hard geographic separators in an arcade flight game, not background dressing. The player must route around impassable terrain; AA does not replace physical boundaries. Use a single broad massif with angular facets, natural uneven crest, shallow visible fractures and a coherent plateau. Keep the accepted lower ribs, fine upper lip and local seam improvements. Avoid repetitive columns, smooth clay, a flat lid, narrow black slots and little roofs stacked across a plateau. Judge first at actual game camera/flight scale, then inspect overhead and wireframe.

Next: choose two adjacent front chunks on the saved WALL04 mesh, inspect their actual top triangles and overlapping crest profile, and make one local transition in a new comparison scene. Adjust upper vertices or reconstruct a small connected patch with compatible boundary vertices, not a whole-mass crown. Keep lower geometry, lip and existing seam bridges outside the local edit unchanged; compare matching flight views. Do not change all 25 chunks at once. If a robust local edit cannot be made with the Unity helper, export the two source meshes with transforms and work in Blender using a reproducible script or editable .blend; bring back independent native/imported assets with preserved scale, material and reference ownership. No new full canyon generator or global Boolean is commissioned.

## Geometry and topology lessons

| Problem observed | Constraint for the next pass |
| --- | --- |
| WALL02 nominal bounds-based corner cut missed actual vertices | Use real mesh support, adjacency and bounds; require measurable intended change. |
| WALL03 13–25-unit upper cut was excessive | Preserve WALL03A's 20% nominal setbacks (2.6–5 units before variation/retries). |
| WALL04 accepted local valley fill, but still multiple intersecting solids | Keep five separate closed bridges; do not confuse visual infill with a welded union. |
| WALL05 horizontal trim hit non-simple/degenerate cap validation | Do not blindly reuse ear-clipped arbitrary horizontal caps; test actual source faces and boundary loops before authoring. |
| WALL05A 0.4–1.4-unit compression failed closed mesh validation; source checks showed thickness search is not universal | Do not flatten upper shells into tiny triangles or relax closure/nondegeneracy guards to force success. |
| WALL05B visual-only trim + separate crown produced a thick lid and collision divergence above Y78 | Reject the approach, including adding a thinner global lid. A production mesh must share real collision/projectile geometry or explicitly validate an equivalent collision proxy. |

CL06 is an existing faceted triangle kit, not a heightfield or clean editable parametric block. Flat-shaded native meshes may duplicate positions per face; weld for topology inspection without collapsing unrelated nearby edges. World/local transforms and nonuniform scales matter. The closed-oriented-mesh helper uses positional welding and strict area/edge/volume checks; arbitrary cuts on nonconvex overlapping solids can fail. New vertices must be shared consistently across the same topological edge. Do not mistake a passing validation for a good visual result. Validate winding, closed edges, nondegenerate faces, volume sign, material slots, hard normals, and no new exposed gaps; preserve accepted asset GUIDs by using separate copies for review. Existing sculpted meshes do not necessarily retain secondary UV/tangent streams; inspect shader/lighting before changing materials.

## Terrain, collision and radar boundaries

- `RadarTerrainObstacle` reads readable child MeshFilters at enable and caches world-space triangles; slice at requested altitude, cached to 0.001 units. Each obstacle must be a closed solid. These are stationary authored obstacles, not render-only decoration or arbitrary multi-solid parents. Do not rotate/move or mutate them during Play without explicit cache invalidation. Do not attach a second visual MeshFilter under an obstacle as a workaround: it will be read as additional solid geometry.
- `TerrainFlightCollision` sweeps a circular aircraft footprint (wall sandbox radius 3.5) on the flight plane, with broad-phase culling and per-rock edges. `TryProjectileHit` uses real 3D triangles. Ground queries and cliff queries are distinct; an F height index is not a closed cliff volume. Closed-cliff wreck/fragment seating remains production debt.
- `TerrainSectionUnion` exact bake can reject a malformed/unstable section; original exact failure reason was not isolated. WALL04RF tries exact then samples actual section at Y78 in editor on a 2-unit XZ grid, ORs occupancy, merges fill runs and outputs exterior-only edges. Fallback is strictly radar presentation (not warning/collision). Tiny features may be omitted/quantized. Do not use raster approximation as gameplay boundaries.
- `WallRadarSnapshot` stores world-space data, source references, matrices and editor dependency hashes; validates once at Start, registers against obstacle count/revision. Cache is single scene/altitude and revision-sensitive. Changed transforms, assets, registration or altitude can fall back to per-rock drawing. No live union regeneration. Re-bake after editing, and verify startup log `WALL04R: active Y78.0 union` plus mode. Do not assume one clean visual radar means a measured speedup. M01's baked tactical map and exact cache are separate from the sandbox snapshot.
- Current scene has 30 bodies (25 chunks + 5 bridges). Never replace the 30 bodies with one combined un-unioned mesh and rely on even-odd parity: overlapping solids need logical OR, not XOR. Preserve original sources and collision until a real replacement has been validated.

## Performance and local acceptance

No benchmark was captured in this conversation. Before/after same camera, flight route, resolution and render profile; profile `AirCombat.TerrainRadar.Draw`, `AirCombat.TerrainCollision.Sweep`, `AirCombat.TerrainProjectile.Query`, Canvas rebuild, render CPU/GPU and frame-time spikes separately. Separate editor/authoring bake time from Play frame time. If stalls recur, compare snapshot enabled vs disabled in the retained scene, check actual mode and count; re-enable afterwards. Use standalone Windows player and representative mid-range hardware before asserting performance. No per-frame global geometry generation, physics mesh recreation or unnecessary allocations.

Local validation checklist: clean saved Edit Mode; compile; source and new scene paths/asset GUIDs; actual mesh and topology report; inspect game-camera and overhead view; Y78 deliberate contact, warning and radar; R retry, exit/re-enter Play; re-bake radar after change; verify `git status --short` and save only owned scenes. Keep previous accepted scene for A/B. User visual approval precedes production integration.

## Recovery / legacy

WALL05/A/B were rejected and the user's local revert was requested. The remote saved WALL04 YAML is identical at `3a8bf6a` and `4852b35`, with the snapshot present. Unity can keep the removed WALL05 scene in memory after a Git revert; do not save the broken view. Exit Play, import/compile, then explicitly open `Wall04SeamSandbox.unity` from Project or use:

```bash
unity command --project-path "E:/Unity/air-combat" script eval 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Sandboxes/Wall04SeamSandbox.unity");'
```

If local state differs, inspect Git and Console before modifying files; no hard reset/clean, no broad asset regeneration. WALL01–04 docs are retained reference, and ROCK_CLEAN01 is completed cleanup history, not a command to rerun. [Current handoff](../HANDOFF.md).
