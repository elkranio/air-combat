# WALL02B — actual vertical cliff-rib bevels

**Historical reference only.** The active cliff reference is [WALL08J / CLIFF_LOCK01](CLIFF_LOCK01.md). The saved scenes and installers described below are retired into Git history, not current setup.
2026-12-10 | User confirms the triangular recess repairs in WALL02A but sees no useful softening along the wall. The former cuts targeted the four outside corners of the entire massif, not the protruding vertical edges of the constituent CL06 blocks. This pass targets the latter. No new canyon geometry, no new props, no plateau or seam pass.

## Install

Compile and invoke `AirCombat.Wall02BAuthoring.Install()` (Air Combat > Authoring > Rocks > WALL02B - Bevel individual cliff ribs) with one clean saved scene in Edit Mode. The input is the saved `Wall02SculptSandbox.unity` after WALL02A. Output: `Wall02BEdgeBevelSandbox.unity`, 25 independent native mesh assets under `Assets/_Project/Art/Environment/Wall02BEdgeBevel/`. It does not repair the triangular pockets a second time. Original WALL02A, WALL01, CL06 prefabs/assets, M01, transforms, lighting and materials remain unchanged. The shared flight review component now accepts an optional scene-local title; existing scenes retain their original title.

## Operation

Use welded adjacency from each actual repaired mesh. Select convex side-wall edges at least 18 units long and 23% of chunk height, within approximately 35 degrees of vertical, with two steep adjacent faces and a dihedral normal difference of at least 24 degrees. Exclude roof/base perimeter edges, concave valleys, small chips and nearly coplanar triangulation diagonals. The cut plane follows the local adjacent face bisector and existing ridge, not the assembled bounds. Nominal face setback is approximately 6–12 units adjusted by chunk width and slight deterministic variation. A small optional tilt gives different facet widths at the two ends of the ridge. One planar facet per accepted ridge; no smoothing. Roof/base may be locally trimmed where the cut reaches them; their overall shape is not redesigned.

For each candidate, try the full setback then reduced setbacks, with a parallel-plane fallback. Reject a plane that removes remote vertices, no longer cuts a live portion of the target ridge, runs too near an existing vertex, or causes a topology/volume validation failure. Roll back each rejected trial. The actual cap is ear-clipped with all boundary vertices preserved; keep material slots and UV0/vertex colors, recalculate hard normals as in WALL02. No repeated beveling of freshly made facets. Changed meshes are independently baked in Editor; unmodified chunks are copied without re-triangulation. All 25 chunks are evaluated; not every edge can safely be handled by the supporting-plane method on a nonconvex mesh. Logs report candidates, accepted and skipped edges per chunk, and front-row coverage. An entirely unchanged front row aborts without output; partial coverage is explicitly reported, not claimed complete.

## Review

Compare WALL02A and WALL02B at the same camera angle in the actual game. Fly along the south/front wall at Y78 using the same Lynx and controls, R resets. Confirm the former knife edges now show visible narrow faceted planes, still blocky and angular, no reintroduced triangular dents, no holes or collision/radar divergence. Check the Console report and inspect any skipped ridges. No Unity execution or actual CL06 visual verification by the patch author. Upper shoulder, continuous plateau and joining chunks remain separate passes after approval.
