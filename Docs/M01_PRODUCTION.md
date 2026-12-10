# M01 production integration

2026-12-10 | Base master `1604d23`. User chooses the original M01 mission as the active production work surface; retain existing F and destruction workbenches as read-only regression/reference scenes. Do not copy entire missions for ordinary iteration.

## M01PROD01 — saved F visual promotion

Compile and invoke `AirCombat.Mission01LandscapePromotion.Install()` in saved Edit Mode. The editor installer opens the existing `Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity` (preserves its GUID), loads the saved F workbench additively, checks its render-only ground and decoration roots and persistent Daylight Clear volume, and transfers those three roots at their original world coordinates. It retains prefab instances and overrides, checks that mesh/prefab counts survive, closes the source without saving, and saves only M01. Removes the superseded 169-chunk Phase01 visual ground root; retains original assets, hidden legacy Terrain/TerrainData, disabled faceted/boundary renderers, existing cliffs, field sites, base, gameplay actors, patrols, mission owner and baked tactical map. Does not change camera pose/projection, global URP, Build Settings, weapons, HP, objectives, flight safety or collision. Reuses saved F daylight/ambient/post-processing settings for consistent material appearance; the existing mission sun and camera components remain in place. The command refuses dirty/multiple open scenes, unexpected roots or nonvisual components, and repeated execution is a no-op after successful install.

F currently contains 529 serialized ground MeshFilters plus baked nature and stone prefab placements. Actual transferred counts are logged by Unity; no geometry regenerated or runtime components introduced. The promoted scene references the existing persistent F mesh banks/materials and stone assets to preserve GUIDs and avoid duplicated mesh payloads. Treat the workbench and its bakers as read-only from now on: do not run the old F bake commands against shared banks. Later targeted terrain edits must use an explicitly production-aware authoring path or separate mutable banks. No project asset relocation in this atom.

**Important limitation:** this is a visual promotion only. F is not yet the authoritative height/collision surface. The terrain mesh can differ in height from the retained gameplay data; do not treat visually seated debris, terrain warnings, projectile contacts or ground actors as validated. Keep the existing map (no gameplay obstacle change yet). M01PROD02 resolves this intentionally short-lived mismatch. No mountain redesign, forest destruction or Watcher VFX migration in this atom.

### Local acceptance

1. Save unrelated work, compile, run installer. Check Console for errors and actual ground/decoration/prefab counts; M01 should be the only scene saved. `git status --short` should show the patch files and original M01 scene, not changes to F, banks, shared prefabs, other missions or global settings.
2. Open M01 normally and take off (W); verify the new ground, forest, stone groups, no old ground overlay, coherent lighting at the actual camera, no obvious gaps/seams. Existing cliffs/base are provisional; do not use this visual pass to change their layout.
3. Check takeoff, existing Picket/Watcher gameplay, Tab map, R retry and landing. Ground contacts remain legacy until M01PROD02. Review frame timing and obvious render stalls. Compare the F reference only if needed; no rebake.
4. Commit after successful Unity compilation/installation/Play Mode review. Re-running the installer must not duplicate or overwrite production content. No Unity execution or performance measurement is asserted by this patch.

## Following atoms

- M01PROD02: multi-chunk GroundSurface with explicit authoritative height/normal/type, legacy Terrain consumers and cliff/flight/projectile/map contract audit. Keep indexed, bounded queries; don't create per-tree colliders.
- M01PROD03: promote accepted HIT03/DAMAGE02/BREAKUP01/CRASH01/TERRAIN01 to production Watcher and shared mission-owned services. Retain kill timing/objectives; retry and scene disposal must reset all state.
- M01PROD04: production nature index, bounded local damage of baked tree instances (no per-healthy-tree GameObjects/Update), shared dry-land/rock/water and building responses, persistent charred remains. Choose mutation/instancing strategy from measured behavior.
- M01PROD05: mountain/cliff art and actual contact integration; retain encounter layout until separately agreed.
- M01PROD06: full normal sortie, retry/teardown, map/landing and standalone CPU/GPU/memory profiling on representative hardware. No sound, new airfield composition or changes to M02–M05 in this sequence unless explicitly commissioned.
