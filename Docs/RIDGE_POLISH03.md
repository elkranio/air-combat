# RIDGE_POLISH03 — bare grass slope grammar (optional, unapproved)

2026-12-11 | User reports POLISH02 still reads as props added to mask the mountain. Test the terrain itself before further vegetation. Derived directly from the saved accepted RIDGE09A, not the incised POLISH02 geometry. No trees, extra rocks or other new props in either variant. No changes to RIDGE_ACCEPT01, POLISH01/02, WALL08J, shared F ground, camera, lighting, URP or M01.

Install from one clean saved Edit Mode scene using `AirCombat.RidgeTreesAuthoring.InstallSlopeGrammar()` after compile (POLISH02 code is a prerequisite). Reinvocation opens `Assets/_Project/Scenes/Sandboxes/RidgePolishSlopeGrammarSandbox.unity` without rebuilding. Mutable mesh/material copies in `Assets/_Project/Art/Environment/RidgePolishSlopeGrammar/`.

- F5 A (default): exact accepted bare mountain.
- F6 B: same mountain with a single remeshed patch, on the south side near X -60..60, Z approximately -146..-77. Fly south of the central ridge, compare from the same heading and distance. No trees in either mode.
- F9/F10 actual collision probes; no-clip OFF. Both meshes are closed, freshly baked for exact Y78 radar, outline and fill area must match. Only one physical ridge is active. No runtime mesh generation or bake.

## Geometry experiment

Use the largest connected patch of upward slot-0 grass faces wholly inside X ±60, below Y65. The saved source has 17 candidate faces. Keep the patch rim, footprint, every outside triangle (including rock/snow), materials and all peaks unchanged. Internal vertices and shared-edge/interior samples form a contour-oriented triangulation with target XZ metric 18:8.5; finer cross-slope spacing than along the ridge. Optimize internal triangle diagonals across old facet borders only if they improve the anisotropic shape quality. Use two broad, coherent cross-slope depressions rather than independent per-face bumps. Cut depth capped at 4.2 units, tapered to zero at the original perimeter and near the sampled F ground. No added volume or separate apron. A full projected overlap check bounds each new triangle against the exact old patch (at overlap polygon vertices, hence throughout each linear overlap), with 0.003u numeric tolerance. Check projected coverage, unchanged bounds and non-grass geometry, welded closed orientation and exact Y78 radar parity. Guard failures abort and remove only the new unsaved outputs.

Offline numerical port using the actual 17 slot-0 face coordinates and hypothetical flat floor levels -5..20 produced 117 patch triangles, 30–33 accepted internal flips, unchanged rim, maximum cut about 4.165u and no envelope/coverage failures. This is a geometry sanity check, not execution of the Unity C# or a test of the actual F ground. Local installer is authoritative for final counts. No measured rendering, shadows, gameplay, or performance claims.

Review whether the grass itself now reads as a separate terrain scale without a visible quilt of facets, isolated pits, repeated steps or fake embankment. Compare A/B in actual flight camera, no props. If not useful, stop this optional study and keep accepted RIDGE09A; do not extend the patch to the whole ridge or promote into M01 without explicit acceptance and technical signoff.
