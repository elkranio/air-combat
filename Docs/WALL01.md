# WALL01 — existing CL06 chunk massif / assembly baseline

**Historical reference only.** The active cliff reference is [WALL08J / CLIFF_LOCK01](CLIFF_LOCK01.md). The saved scenes and installers described below are retired into Git history, not current setup.
2026-12-10 | The user resets the canyon study: first assemble a single horizontal, approximately rectangular volume from the original M01 cliff kit. Stop for review after assembly. Do not start chamfers, joins, continuous plateau work, or a second bank yet.

## Source and layout

The saved `Mission01_FirstSortie.unity` has the active root `Mission01 / CL06 rock layout v3`. Its `01 Main massif / outer wall` contains 98 prefab instances and its `02 Main massif / plateau` 142. Both reference the same five `Assets/_Project/Prefabs/Environment/Cliffs/CL06_*.prefab` assets (A Bastion, B Pillar, C Fracture, D Buttress, E Crown). The first wall placements have ~71.8-unit pitch, ~1.03–1.15 horizontal scale and ~0.94–1.06 vertical scale; plateau instances are wider. WALL01 checks the exact five prefab GUIDs from the mission YAML. It uses saved outer-wall instance 001–009 scales/yaws, and plateau 099–105 scales/yaws. No new Blender/Unity mesh generator, material, or model asset.

One editable scene root contains 9 front (south), 7 interior, and 9 rear (north) instances. Long axis X, native Y heights, 72-unit edge pitch, 90-unit internal pitch, edge rows separated by 152 units. Slightly tucked end placements provide a rough rounded-rectangle footprint without modifying vertices. The rear reorders and reverses the existing edge pieces. Width/depth and height are measured on installation; actual joins and plateau coverage remain to be judged. This is intentionally a raw overlapping chunk assembly, not a welded or seam-free asset. All source meshes/materials/prefabs remain read-only. Scene-local prefab instance transforms can be edited independently. Root pivot at the centre, ground Y0; rotate around Y in Edit Mode, not during Play (radar caches).

## Install and review

Open one clean saved scene in Edit Mode after compilation. `AirCombat.Wall01Authoring.Install()` or menu Air Combat > Authoring > Rocks > WALL01 - CL06 chunk massif. Copies the retained `RockCanyonLoopSandbox.unity` into `Assets/_Project/Scenes/Sandboxes/Wall01ChunkMassifSandbox.unity`, removes only its two old walls, guide and scenario component, retains meadow, light, production URP, player, fixed camera and HUD. Saves only the new scene and selects the massif root. Repeated install opens the saved scene without rebuilding or discarding edits. No Build Settings change. The new scene uses original CL06 prefabs and their individual RadarTerrainObstacle components; the copied scenario uses existing sweep/warning APIs, no new collision system or merged section bake. No campaign changes.

Play starts Y78 on the south side, facing +X (left to right in the stock camera). WASD, R retry; no weapons or enemies. Select the WALL01 root in Edit Mode and press F in Scene View for overview; rotate it via Inspector. After rotation check the spawn is still outside the wall before Play; the spawn is not automatically relocated on subsequent manual edits. Check front, ends, top and rear, including seams and differences in crown height. Confirm radar/warning and deliberate collision/retry separately; overlapping bodies can create an uneven visual boundary and no continuity guarantee is made. Compile, installer, saved scene, actual flight/render and performance are local checks, not verified by patch author.

## Next passes (only after the user reviews WALL01)

1. Selective single/intermediate planar chamfers on harsh vertical breaks, then top-to-plateau transitions.
2. Plateau composition, joins and shared visual mass. Use independent mutable mesh assets if altering geometry; never edit CL06 shared sources in place.
3. Only then consider a second bank or a passage. No decorative props or corridor work in WALL01.
