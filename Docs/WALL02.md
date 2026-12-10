# WALL02 — first sculpting cut

**Historical reference only.** The active cliff reference is [WALL08J / CLIFF_LOCK01](CLIFF_LOCK01.md). The saved scenes and installers described below are retired into Git history, not current setup.
2026-12-10 | User asks to eliminate the ugly triangular recesses and then soften the outside corners of the rectangular WALL01 block, retaining hard low-poly planes. WALL01 is a prefab-instance assembly, not independent source meshes. Never edit CL06 in place.

## Install

Compile and invoke `AirCombat.Wall02Authoring.Install()` in a clean saved Edit Mode scene (Air Combat > Authoring > Rocks > WALL02 - Sculpt outside corners). Requires saved `Wall01ChunkMassifSandbox.unity`. Copies it to `Wall02SculptSandbox.unity`, unpacks only the copied instances, writes 25 independent native mesh assets in `Assets/_Project/Art/Environment/Wall02Sculpt/`. Existing WALL01 scene, shared FBX, materials, prefabs, M01, other scenes and pipeline settings remain read-only. Repeated install opens the existing WALL02 scene without rebaking. If authoring fails, the new output is rolled back; the source is not saved or changed.

## Geometry

- Actual source triangles transformed to root-local coordinates and position-welded for topology inspection. Require a closed oriented nondegenerate source and nonzero volume.
- Remove only isolated three-triangle inward fans whose apex projects inside a triangular rim, with limited depth/span and a wall-facing rim. Replace the three faces by their oriented rim triangle using neighboring material. Do not remove all concavities or rebuild a convex hull. The exact two marked spots were not attached to this turn, so this is a conservative topology-based repair; compare the locations with WALL01 locally. Log count per chunk; zero matches is a warning rather than fabricated success.
- WALL02A: the original AABB-radius planes missed every actual CL06 vertex in the installed WALL01 scene. Replace them with support-plane cuts anchored to the live mesh vertices after pocket repair and after each preceding cut. Two vertical directions (30/60 degrees) per corner; target inset is 6.5% of measured depth, capped at 16 units per plane. A lower projection limit protects every chunk against complete removal. Planes too close to an existing vertex are skipped; alternative offsets and smaller insets are attempted if topology validation fails. A failed trial restores all affected in-memory meshes before retrying. Require real geometry removal in all eight directions or abort the install before creating output assets. Per-plane support, distance, actual inset and chunk count are logged. This is a shallow faceted outline pass, not smoothing or a bevel of every triangle. The actual FBX shapes and visual quality remain to be verified locally.
- Preserve source material slots, UV0 and vertex colors on retained/interpolated face corners. Changed chunks use flat normals and do not retain secondary UV/tangent streams; unchanged copies retain their original streams. Check lighting/materials in Unity. Native mesh geometry and the existing per-chunk RadarTerrainObstacle remain on the same hierarchy; no merged union or new collision system.

## Review

Select the root to rotate in Edit Mode. Same flight setup as WALL01, Y78; WASD/R. Compare with WALL01 from identical angle, in particular the two rejected depressions and the four end corners. Check Console for per-chunk pocket/cut counts, inspect caps at corners and verify radar/warnings/collision/retry. Do not call the visual or gameplay result accepted solely because closure validation passed. Author has not run Unity or accessed the actual source FBX geometry; local checks are required.

Only after this shape pass is accepted: upper edge transition to plateau, plateau surface and chunk joins. No second bank, corridor or detail pass yet.
