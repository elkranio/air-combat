# M01 / SW STONES01 — authored placement

2026-12-09. User accepted the STONEKIT02 review; move from an exhibition grid to a few natural pockets on the working F landscape. Keep terrain, NATURE02 woodland, cliff geometry, camera and gameplay unchanged. The other three sectors are not touched.

The editable `Drafts/F/SW_Stones.json` defines three compositions, in world X/Z with local prefab offsets (Unity units). These are preferred authoring coordinates, not measured final placements.

| Zone | Preferred X/Z | Groups | Source triangles |
| --- | --- | ---: | ---: |
| West foot — fractured pocket | -830 / -935 | 6 | 528 |
| Open meadow — sparse traces | -750 / -795 | 3 | 194 |
| Southern woodland — mossy edge | -775 / -1050 | 3 | 250 |

The first pocket combines a boulder family, fractured block, graded fragments and three lower satellites. The open meadow has separated small and flat accents; the woodland pocket uses mossy shapes and chips. Large parts of SW remain deliberately empty. At most 12 prefab instances, 972 source triangles, using the existing kit and its three shared materials. No new models or materials. Each instance has one renderer (up to three material slots); there is no additional batching in this first composition pass. No runtime scatter, scripts or colliders are added.

`BakeSWStones()` opens the saved working F and reads the saved SW mesh and nature. It validates prefab assets, applies deterministic bounded offsets around each authored zone, rejects protected areas, steep slopes, excessive height variation, vegetation proximity, overlapping stone-group footprint radii, buried crowns and exposed base vertices. Zone centers can move at most their configured search radius (40–45 units); each group can move up to eight units relative to its local offset. Zones remain separated by at least 65 units between centers. If a full solution is not available, a reduced group count is allowed (minimum 4/2/2); actual counts and centers are logged. If any minimum fails, no previous stone root is replaced. Coordinates and counts must be confirmed in Unity. The tests sample projected vertices and radial interior points, not a continuous terrain intersection solver.

The result is a separate editable prefab hierarchy `Geography Study 02 / Decoration anchors/SW/SW Authored stone compositions`. Rerunning replaces only this hierarchy; edits inside it are overwritten, so persist approved adjustments in the JSON plan. Re-run after future SW terrain or vegetation changes. The existing kit review scene and all prefab assets stay unchanged. No global or sector terrain/nature bake needed now.

From one saved scene in Edit Mode after compilation:

```csharp
M01GeographyStudy02.SectorNatureAuthoring.BakeSWStones();
```

Review actual flight scale, density contrast, proximity to the cliff/woodland, and seating. This is a first placement pass, not an accepted final sector composition. Unity compile/bake and player performance remain local checks.

## STONES02 — readable small pockets

2026-12-09. Flight review accepted the larger groups, but the sparse meadow specimens read as isolated stones or tiny specks at normal flight altitude. Replace only zone 02's three low/undersized specimens with three compact, clearly multi-stone compositions: StoneCluster (3 stones, scale 1.02), MeadowRubble (5 stones, scale 1.08), and CliffScree (6 stones, scale 0.96). Bring the preferred offsets closer without filling the open meadow. Zone 02 remains within its original bounded search, with a minimum of two accepted groups. The other two zone definitions are identical to STONES01; the deterministic seating solver runs again, so final positions remain subject to its guards. Small chips elsewhere remain satellites of larger compositions, not isolated accents. No new zones, meshes, materials or renderers: at most 12 prefab instances and 1,162 source triangles (384 in zone 02). No C# changes; rerun the existing BakeSWStones command in saved Edit Mode. Terrain, vegetation, other sectors and gameplay are untouched. Visual seating and readability remain to be checked in Unity.
