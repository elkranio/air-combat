# Cliff workflow — active baseline and constraints

2026-12-11 | Current review: `Assets/_Project/Scenes/Sandboxes/Wall08FShoulderStudySandbox.unity`, saved on master before this documentation pass at `4ebd030`. User selected **F6 / A — almost no shoulder**. Next implementation is **WALL08G — Secondary Relief**. Do not scale to the other half or integrate into M01 yet.

## Resume directly with WALL08G (approved direction, not implemented)

Use the actual saved 08F A geometry as the visual target, not the default 08E renderer. Study [08F generator](../Tools/Geometry/Wall08F/README.md), [08E generator](../Tools/Geometry/Wall08E/README.md) and [07 generator](../Tools/Geometry/Wall07/README.md). The 08F review scene has three visual-only alternatives outside its one real obstacle hierarchy; it is **not** a production asset. A is baked in `Assets/_Project/Art/Environment/Wall08FShoulderStudy/WALL08F_Shoulder_A.asset` and `Assets/_Project/Editor/Wall08FShoulderAGeometry.txt`. Source 08E is saved separately. F6 A, F7 B, F8 C, F9 original, F5 freeze/resume.

![WALL08G two-level relief concept — overhead, not measured geometry](WALL08G_SECONDARY_RELIEF.svg)

User feedback: without the shoulder the mass reads more monolithic and brutal. The old continuous lip cuts across natural fracture mouths, looks like a decorative surviving rim and adds no value now. Current edge-only cuts look like ice cream eaten from its edges around a flat center. Keep volume readable from the fixed game camera, particularly the north/rear side.

**Implement in one bounded local pass on the same positive-X test half:**
1. Take A as the reference; remove remaining shoulder geometry with correct topology (straight or naturally broken wall-to-plateau connection). Full 100% removal previously created a tiny face; A is 96% toward a straight loft, not literal 96% width reduction. Reconstruct/retriangulate locally rather than collapse edges blindly. No global rim, no overhang or separate lid. Do not alter the opposite half's fracture composition.
2. Level 1: reduce current large edge cuts by about 20–25% in plan; keep depth where useful, asymmetry and distinct profiles. Add one additional differently shaped/angled edge cut, irregular spacing. Keep the approved short central ramp and macro height differences.
3. Level 2: add broad, gentler inland relief extending some fractures beyond their mouths, plus some independent local relief. Aim for roughly half the depth of primary fractures, large asymmetric planes/steps, not a row of identical pockets. Center may remain calm/flat where the actual camera never reveals it. Avoid tiny facets, stripes, parallel folds and patterned distribution.
4. Save separate WALL08G comparison scene and independent persistent mesh/text/generator; promote the selected geometry to the single real obstacle, remove review alternatives and rebake radar from the actual replacement. Preserve materials, shadows, fixed camera, lower geometry and Y78 gameplay boundary. No props yet. Keep 08E/08F as references.
5. Keep review cheats NoClip, infinite W/S fuel, hold Space x3, scene-local only. Verify the actual fix is present; master at `4ebd030` still has Wall01Flight direct TryHit without NoClip (see below). Do not use runtime isActiveAndEnabled as an Edit Mode authoring guard.
6. Review front, both ends and rear in actual game view; check volume, fracture variation, uninterrupted clean wall transitions and no decorative rim. Also inspect overhead/wireframe. Only user approval authorizes further scaling. Then props, then separately agreed PROD05 integration.

The sketch is conceptual, not a prescribed mesh. Depth/width numbers are starting values. Do not ask for plan approval again: the next chat should implement and deliver the actual checked patch.

## Accepted and rejected lineage

| Pass | Outcome / lesson |
| --- | --- |
| WALL01–04RF | Original 25 CL06 bodies + five bridges; fine lip was appropriate then; radar union display accepted. Historical source, not active resume. |
| WALL05/A/B | Rejected separate crown / thick lid; failed trim/compression due to old topology. Never revive. |
| WALL06/A/B | Clean reconstruction by measured sections beat direct surgery on old degenerate source triangles. Narrow variable shoulder and adjusted roof color. |
| WALL06C–H | Genuine CGAL union of 2 then 3 chunks; coplanar plateaus and 22-unit ramp accepted. Remove interfering bridges 03/04/05, not just hide renderers. Preserve actual shadows, fix localized normals on ramp edge. 06H retained as local reference. |
| WALL07 | All 25 clean bodies genuinely unioned into one exterior (1978 triangles). Technical success, art too flat / engineered at rear and ends. Not final. |
| WALL08A | Large longitudinal/through cuts produced accordion effect. Reject that pattern. |
| WALL08B/C | Local inward wedges work from rear camera. Larger secondary facets improve wedges but repeated profiles look stamped. |
| WALL08D/E | Deep asymmetric cut and broad shallow collapse accepted; fork/M shape rejected, replaced with step collapse. 08E (2522 triangles) preserved north profiles; front cut/shoulder junction and edge-only relief still needed work. |
| WALL08F | A/B/C shoulder study, 2514 triangles each. User chose A (96% straightening), prefers eliminating the shoulder altogether. B/C not promoted. 08G pending. |

## Geometry and topology lessons

Mountains are hard geographic separators, not decoration. AA does not replace physical boundaries. Use broad angular coherent masses, unequal crest elevations, local fractures, large planes, natural inward cuts. Avoid smooth clay, repetitive columns, uniform caps, artificial folds and identical stamp cuts. Render and real gameplay geometry must agree.

CL06 is faceted triangle data, not a clean parametric block. Direct surgery on prior microtriangles failed; reconstruct clean solids from actual transformed sections (Y0.1/38/78/94 in WALL07) and use genuine solid Boolean Union offline (Python/numpy/trimesh/shapely + OpenSCAD CGAL). Inputs are approximations, not identical originals; verify footprint against saved actual meshes. Use scratch directories and reproducible scripts; no destructive regeneration. Blender remains an option when appropriate. For nonconvex cuts, share edge intersections and restrict tessellation to local domains; do not globally slice every face. Preserve source material tags and accepted hard normals. Never relax area/edge/volume checks just to pass; check float32 export, positional weld keys, oriented manifold edges, nondegeneracy, connectedness, signed volume, roof overlap, downward upper faces and inspect possible 3D intersections. A passing validator does not prove art quality or absence of all self-intersections.

## Terrain, collision and radar boundaries

- `RadarTerrainObstacle` reads readable child MeshFilters at enable and caches world-space triangles; slice at requested altitude, cached to 0.001 units. Stationary closed solid; no runtime mesh mutation or second visual MeshFilter under an obstacle. A real union is not a concatenated overlapping mesh (OR vs XOR).
- `TerrainFlightCollision` sweeps circular footprint (sandbox radius 3.5) on flight plane, with broad-phase culling and per-rock edges. `TryProjectileHit` uses real 3D triangles. F height index is not a closed cliff volume; closed-cliff wreck seating remains PROD05 debt. Maintain the hard barrier at Y78; upper cuts are not flyable passes. Offline compare Y78.001 sections and real imported geometry; report drift and fail on excessive change.
- `TerrainSectionUnion` exact bake can reject unstable sections. WALL04RF editor fallback samples real sections on a 2-unit XZ grid, ORs occupancy and emits exterior-only edges/fill. Fallback strictly HUD-only; not warning/collision. No runtime global bake.
- `WallRadarSnapshot` stores source refs, matrices and editor dependency hashes, validates at Start against obstacle count/revision. Re-bake for new geometry/transforms; check startup `WALL04R: active Y78.0 union` and actual mode. Single scene/altitude; if cache rejected, per-rock fallback. M01 tactical map and exact cache are separate.
- Current 08F scene has one real 08E obstacle and three diagnostic alternatives outside it. A/B/C use same Y78 section in offline checks, but upper projectile geometry differs; do not ship this diagnostic divergence. 08G must have a single authoritative visible exterior and matching radar. Previous accepted sources read-only.

## Cheats / authoring guard

`MissionCheats` is editor-only. `Afterburner` honors infinite fuel; `FlightController` samples Space for x3 displacement (not time scale). At checked master `4ebd030`, `Wall01Flight.LateUpdate` ignores NoClip and calls `TerrainFlightCollision.TryHit` directly. The previous chat delivered WALL_Review_Cheats_Fix.patch but the checked branch lacks that fix; inspect local changes and restore the scoped WALL fix if absent. Do not assume saved booleans alone implement NoClip. Suppress WALL warning during NoClip and maintain previous position each frame. R retry and bounds unchanged. Do not change global player prefab or campaign behavior. 08F initial installer threw "expected active scene player cheats"; the saved installer now resolves FlightSession's actual player, checks activeInHierarchy/enabled in Edit Mode and creates/enables missing MissionCheats. Use that corrected pattern.

## Verification and performance

Clean one saved Edit Mode scene; compile; source/new paths and GUIDs; actual mesh/topology report; game-camera and overhead view; Y78 deliberate contact with NoClip OFF, warning, radar; R retry, Play re-entry, all three cheats and F5 comparison where applicable. Explicit radar bake and startup verification. Save only owned changes; no auto-discard, no hard reset/clean, no save of missing-mesh view after revert. Open saved scenes directly. Do not reinstall historical trials as a resume step.

No benchmark captured. Profile same route/camera/resolution/render profile, CPU/GPU/frame pacing, AirCombat.TerrainRadar.Draw, TerrainCollision.Sweep, TerrainProjectile.Query and Canvas rebuild separately. Compare actual cache modes if stalls recur. Distinguish offline checks, Unity compile/install, visual acceptance, contact regression and measured player performance. Representative mid-range Windows hardware needed before performance claims. No per-frame global generation or mesh recreation.

[Current handoff](../HANDOFF.md) | [Historical WALL04](WALL04.md).
