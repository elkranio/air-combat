# F / COLOR02 + SW FOREST01

2026-12-09 | Base `cadf160b`. User accepted the grassy hill direction and existing stone compositions; dark broad lowland patches and repetitive rounded groves are the next issues. Do not resume exposed-summit studies. The lowland material is the likely cause of the two dark patches; their world coordinates have not been independently confirmed.

## COLOR02 (global F, material-only)

The original low-meadow material (Locked 008) is replaced only in the working F ground root with a single local `Baked/F/LowMeadowSoft.mat`. Its base color is 40% of the way from Locked 006 Meadow to 008 MeadowDeep: a 60% reduction in the original material-color difference, not a guarantee of screen luminance. The original classification, mesh vertices, normals, triangles, other materials, steep-slope shading, lighting, map and Locked art remain unchanged. `GeographyAuthoring.Store` retains the new slot on later F terrain bakes. The color pass applies to existing terrain renderers globally without regenerating ground.

## FOREST01 (SW only)

`Drafts/F/SW_Nature.json` now supports optional `belts`. Each has a name, target count, species mix, phase, elevation bounds and an ordered array of X/Z knots, with half-width in world units and density 0..1. Catmull-Rom interpolation supplies the centerline; variable width, density, irregular fringes and optional circular openings with feathered density create authored forest outlines. Placement is seeded, samples the actual ground, respects existing slope, height, clearance and airfield masks, and adds a 4.5-unit X/Z margin around each existing authored stone renderer. Existing stone transforms and the StoneKit are read-only. Three authored belts replace eight overlapping groves in the southern hollow, western ridge and north drainage; seven other groves remain. Nature retains the 160-unit mesh groups, existing tree/shrub geometry and materials, density-derived Forest Bed and no runtime generation or individual tree components. The belt implementation is currently wired into the SW bake; other sectors can be generalized in a later pass. Counts are targets, not observed placements; compare actual log counts and silhouette. Legacy loose rocks remain hidden, no new stones are added.

## Apply and review

In a saved scene outside Play Mode, compile and run `M01GeographyStudy02.LandscapeColor02.Apply()` followed by `M01GeographyStudy02.SectorNatureAuthoring.BakeSW()`. No global/sector ground rebake or stone rebake. Verify dark patches near base and east of the central massif, forest belt silhouettes in flight, clearings, terrain and tree/stone contact, stone groups, Forest Bed seams and renderer/triangle totals. Global sector expansion and standalone CPU/GPU profiling are deferred. Unity compile/bake and gameplay review pending.
