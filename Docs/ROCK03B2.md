# ROCK03B2 — Directional facets / pale crest comparison

> RETIRED by ROCK_CLEAN01 — historical review only. The rejected scene/art may no longer exist; do not reinstall it. See [cleanup and current direction](ROCK_CLEAN01.md).

User ranks D2 > D3 > D1, then supplies a low-poly peak reference with stretched downhill faces and pale crest patches. Compare an anisotropic triangulation and coherent long ribs before any production hybrid. Same ROCK03B local sector, same lighting, camera, scale and original collision. Canyon-facing walls prioritize readable steep boundaries; broad massifs may have looser outer slopes. This is a review, not final production geometry or snow biome selection.

## Install

Apply on top of ROCK03B, compile, exit Play Mode with one clean saved scene, run `AirCombat.RockCanyonAnatomyAuthoring.InstallDirectional()` (Air Combat / Authoring / Rocks). Copies the saved RockCanyonAnatomySandbox to `Assets/_Project/Scenes/Sandboxes/RockCanyonDirectionalSandbox.unity`, using its existing collision roots and separate render roots. All source scenes and assets remain unchanged. Meshes and two pale materials are persisted in `Assets/_Project/Art/Environment/RockCanyonDirectional03B2/`. Repeated install opens the existing saved scene; unexpected partial outputs are refused. No Build Settings change.

- 0: exact accepted D2 as the control, 1: E1 long narrow ribs, 2: E2 broad inclined masses with local elongated clefts, 3: E3 identical E2 faces/positions/normals with pale material slots on irregular upper-crest patches, 4: bare ROCK03A. R restarts; G still toggles the optional guide. Default E1. Same local sector around the spawn; the remainder is deliberately unchanged.
- Refine along an across-slope coordinate sheared to follow structural ribs, using up to four conforming shared-edge passes. Avoid isotropic subdivision. E1 target across-span varies around 7–12 approximate track units, E2 8–16 with two localized denser zones. Keep existing large faces where no cut is needed. The Y78 split and buried base are retained; displacement only radially, bounded to 11 units, fades near the original ground and flight plane. Topology and sampled section distance are checked by the existing editor validator. Not a general self-intersection proof, nor a runtime performance result.
- E3 uses the same E2 face sequence and vertex positions, with two provisional near-white stone materials. Color/crest distribution is a separate art test, not a snow system. No new runtime mesh generation or per-frame mesh/material assignments; switching only when the number key is pressed. Geometry off the flight plane differs from the collision source intentionally for the isolated visual study, so projectile or wreck contact is not part of acceptance.

## Acceptance

Compare D2 / E1 / E2 at game scale in the same sector. Do the elongated facets read as downhill rock structure rather than stretched grid? Does the shape still convey mass and maintain a readable pass? Compare E2 with E3 without changing camera or lighting; check whether pale crests improve vertical scale or look pasted on. Fly, approach both walls, R, verify warning and radar still follow the original contour. Source scene and M01 unchanged. Unity compile/install, visual review and profiling pending local execution. If accepted, ROCK03C hybrid + foot integration, palette and shadows as separate decisions.

## Offline geometry check

Float32 reconstruction of ROCK03A source cages and the directional operations (Python, not Unity) found E1 inner/outer 6,600 / 6,854 triangles, E2 4,816 / 4,968 triangles, E3 identical E2 geometry with 126 / 198 pale faces. All oriented edges paired, nondegenerate faces and positive volumes; bidirectional section endpoint/midpoint sampling deviation <0.0013 units at Y78.001. Approximate median slope-span / track-span ratio within the full-strength test sector, excluding ground faces: D2 1.37 / 1.53; E1 2.26 / 2.24; E2 2.07 / 2.12. Unity floating-point results may differ slightly; install validates the actual saved source meshes rather than trusting this reconstruction.
