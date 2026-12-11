# M01_MOUNTAIN_AUTHORING01 — mission-specific mountain workbench

2026-12-11. User direction: stop adapting a universal ridge mesh. Design the mountain chunks for the real fixed M01 gameplay camera, one at a time, beginning on a mountain-free copy of the original mission. ART01–03 are retained historical comparisons, not an accepted production asset or the new mesh source.

## Install / resume

Exit Play Mode; open one clean saved scene and finish compilation/imports. Invoke `AirCombat.Mission01MountainAuthoring.Install()` or use Air Combat > Authoring > Missions > M01 - Open mountain authoring workbench. The first call copies `Scenes/Missions/Mission01_FirstSortie.unity` to `Assets/_Project/Scenes/Sandboxes/M01MountainAuthoringSandbox.unity`; subsequent calls only open/select the saved workbench, never clear its authored chunks. No Build Settings change.

- Disable both original rock hierarchy roots in the copy: `Mission01 / CL06 rock layout v3` (all nine groups, including R1–R6 and decorative base debris) and `Mission01 / Southern massif extension`. They remain inactive references, not active obstacles. No new mountain proxy or mountain art in this atom.
- Keep the existing F ground (including hills), authoritative ground index, forest and small nature props, airfield, flight camera, daylight, actors, weapon/loadout, mission bounds and logic untouched. Shared assets remain read-only. Add only an empty `M01 / Custom mountain chunks` root for later authoring.
- Require zero active enabled `RadarTerrainObstacle` components, an empty Y78 union, and a valid independent tactical map with zero marked obstacles, zero section triangles, the same operation bounds and new scene GUID. Existing production M01 map stays untouched. Failed installation deletes only the new scene/map, restores the previously open clean scene.

## Next: one chunk at a time

Use the actual fixed flight camera and aircraft scale. Establish coherent large hill/mass first, then local rock exposure, then restrained snow. Judge each chunk from the actual flight approach and along its accessible perimeter, not a universal isolated mesh beauty render. No global lighting, camera or URP adjustment to hide geometry issues. Keep visible closed exterior authoritative for collision, radar and projectile queries; no invisible wall. Once new geometry is authored, rebake only the workbench map. New meshes/materials should live in an owned M01-specific bank; never overwrite approved sources.

LAYOUT01 remains a route/placement reference rather than a mandatory exact mesh template. Retain the large interior F valley, designed ridge joints, and extend both south ends beyond the Z=-1400 operation boundary to prevent a southern bypass (previous accepted layout ends Z=-1620). During the empty workbench phase, mountain blocking is deliberately absent; the sandbox is not a valid balance/route regression. Restore and test the complete barrier before any production integration. Original M01, WALL08J/CLIFF_LOCK01, RIDGE_ACCEPT01, POLISH and previous M01 studies are untouched. No PROD05 completion, final mountain art or cleanup asserted.

## Verification

Source hierarchy and map/empty-union code inspected on master; patch application checked offline. Unity compilation, installation, actual Play Mode map registration and flight remain local checks. Run `python Tools/Geometry/Wall08J/lock_reference.py verify` before/after terrain authoring; do not alter pinned files.
