# CANYON01 — S-Pass / Poly Canyon form study

2026-12-10 | User parks standalone mountain studies ROCK05–06 and chooses A1 (Poly Canyon) for a flyable S-shaped pass: steep inclined flat-shaded cliffs, not perpendicular walls; sandy dry floor, no water. Reference found again under the same title: https://www.pinterest.com/pin/blender-poly-canyon--480196379007861146/ (original previous image ref unavailable; visual language, not an exact model copy). Independent sandbox, no campaign or previous study edits.

## Build and install

From the repository root:

```bash
bash Tools/Blender/CANYON01/run.sh --render
unity recompile
```

Exit Play Mode, save any intended scene edits or explicitly discard by reopening a saved scene. Wait for import and compilation to finish. Execute `unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Canyon01Authoring.Install();'` or select Air Combat / Authoring / Rocks / CANYON01 - S-Pass flight sandbox. Uses the existing saved ROCK03A flight template `RockCanyonLoopSandbox.unity`. Copies it to `Assets/_Project/Scenes/Sandboxes/Canyon01SPassSandbox.unity`; retains player, camera, HUD, daylight, global URP and shared flight tuning. Only the copied walls, guide, encounter and floor material are replaced. No Build Settings change. The existing destination opens unchanged rather than regenerating. Guard reports each editor state separately; never silently saves or discards edits.

Blender output: `Resources/Blender/CANYON01/CANYON01_SPass.blend`, optional oblique, game-angle and inside-gorge renders, `Assets/_Project/Art/Environment/Canyon01SPass/CANYON01_SPass.fbx`. Full meshes remain individually editable in the blend. The new material assets are under `FlightMaterials/`; floor stays flat with a sand material. No vegetation, water, route ribbon, snow or enemies. Colors provisional warm sandstone/sand based on A1, not final biome choice.

## Art and geometry

Two independent closed banks with asymmetric S passage and open entrances, about 1428 units overall (1200-unit measured central stretch). Broad outer shoulders, independently placed crest/toe/face breaklines, four pronounced blade-like buttresses with setback shoulders, tapered end masses. Constrained triangulation of independent authored bands (no repeated station grid or repeated modular blocks). Each complete bank is exported as one mesh with three material slots. The 244/248 triangles include the buried underside; both peak at Y180. Full-scale bounds approximately 1014 x 188 x 1428. The heights are provisional, slightly taller than initial 110–160 proposal to give the blade peaks enough emphasis. Backside and exact 3D geometry are authored interpretations.

`author_cage.py` uses Shapely 2.1 offline to construct the checked-in `cage.json`; `verify_cage.py` uses numpy and Shapely for developer-only validation. `build.py` uses Blender bundled Python only, no extra packages. The two closed bodies passed offline nondegenerate-face, directed edge-pair, positive-volume and projected-top no-overlap checks. At Y0.001 and Y78.001 each body has one closed section polygon, the two polygons are disjoint, and the sampled x-width across Z -600..600 (2-unit step) is 89.75–129.62 / 131.84–169.98 units respectively. Minimum Euclidean clearance from the sampled midpoint to either wall is 40.56 / 55.36 units respectively. These are geometric samples, not a proof of every boundary, player turning radius, or actual visible corridor under the tilted camera. Floor and flight widths differ deliberately due to inclined faces; the radar is authoritative for collision geometry.

Unity importer enables readable meshes and disables mesh compression on the new FBX only. Installer verifies the actual imported world-scale bounds and samples sections at Y0/Y78 before saving; the player approach is derived from imported flight-plane sections. One `RadarTerrainObstacle` per full closed bank uses existing radar and swept collision (3.5-unit footprint). Material slots remain in the full mesh, not separate open render partitions. No runtime mesh generation, new colliders or new physics bodies. Existing ROCK03A-style encounter freezes movement on a collision; R retries; warning arc/chime and HUD use existing components. No custom map, race, objectives, forced route following, or guide.

## Local acceptance

1. Compile/install, check reported imported section widths and bounds; ensure exactly two obstacles. Open the saved scene and press Play; starts outside the entrance at Y78. A/D steer, W boost, S tight turn, R restart. No weapons.
2. Fly through both curves without a guide. Compare what the player sees against radar contours; deliberately hit each bank, verify warning and stop, press R and repeat. Try both travel directions. Check if camera occludes the jet or obscures a turn.
3. Judge A1-like blade forms from actual game view first. If still feels like two extruded walls, change the mass composition rather than simply adding triangles. No production placement until art and flight are accepted.
4. Blender render, Unity compilation/import/Play and performance are unverified by patch author; the offline geometry checks do not replace them. Preserve previous studies. No HANDOFF rewrite in this additive experiment to avoid conflicts with unpushed local art passes.
