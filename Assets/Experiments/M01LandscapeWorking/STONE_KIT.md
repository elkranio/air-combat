# SW meadow restore and stone kit 01

The mountain/outcrop studies are parked. F's hills, woodland, color and existing gameplay cliffs remain the baseline. SW draft has no bedrock cut or outcrop overlays. The old rock markers still reserve spacing and consume the same model lookup; their mesh is not rendered. Restoring the terrain changes the set of valid positions, so rebaked trees need not occupy exactly the same coordinates as the EROSION03 scene. No other sector is baked. Obsolete generated subassets are intentionally retained by the existing bank system; active renderers are rebuilt. No retired experiments are deleted by this pass.

## Kit

Four authored small compositions (15 closed, flat-shaded individual stone meshes combined into four prefab meshes): StoneCluster (96 triangles), CliffScree (174), MossyPair (96), FlatSlabs (84). Each composition is roughly 6–9 units wide with maximum visible height approximately 0.3–3.02; all feet extend 0.72 units below pivot. Three local materials, cloned from Locked Stone, muted warm stone and moss caps; no random per-face palette noise. All triangle/vertex data is editable in `Editor/StoneKitAuthoring.cs`. No colliders, scripts on prefabs, terrain overlays, or runtime generation.

`BuildStoneKitReview()` writes prefabs, mesh assets and materials to `Assets/Experiments/M01StoneKit/`. It copies the saved restored F to `StoneKit_Review.unity` on first run; the copy references the read-only F banks, so do not edit or rebake those banks from the review. The separate review root places one sample of each kit near the southwest meadow, using editor-only terrain and vegetation checks. Terrain must be within 0.45 units of the placement plane across all vertex projections, with slope normals >=0.975 and protected areas excluded. Sites can move from preferred positions to satisfy guards; Console logs actual coordinates. If no site exists, stop instead of placing on a slope. Prefabs remain available. On subsequent runs, the review root is replaced. Do not copy review placement directly into production. Model geometry was checked offline for closed edges, winding and nondegenerate faces; Unity compilation, visual scale, palette, shadows and performance need local review.

## STONEKIT02 — variety pack

2026-12-09: user accepted the direction of the first four review samples and requested a reusable size/shape range. The existing four meshes and material colors are unchanged. Eight new compositions use individually authored angular block, wedge, slab, chip and low-crown profiles with baked, closed convex topology. All groups use the same three materials; moss stays on selected upper faces. Each group is one mesh/prefab, no runtime scripts or collision.

| Prefab | Stones | Triangles | Use |
| --- | ---: | ---: | --- |
| SmallChips | 3 | 58 | Small meadow accents |
| BuriedCrown | 2 | 52 | Low, partly buried stones |
| TwinShards | 2 | 40 | Elongated angular fragments |
| SplitBlock | 3 | 66 | Fractured medium block |
| MeadowRubble | 5 | 114 | Loose medium scatter |
| MossyBank | 4 | 96 | Woodland margins |
| BoulderFamily | 6 | 136 | Rare larger accent |
| CliffFan | 8 | 176 | Graded fragments near cliff feet |

Total: 12 prefabs, 48 stones, 1,188 source triangles. New groups are approximately 3.9–13.2 units wide, maximum exposed height 0.52–3.8, buried feet Y=-0.72. No working scene, terrain bank, woodland, palette or gameplay changes in this pass. Run only `SectorNatureAuthoring.BuildStoneKitReview()` after compilation; it updates the existing review root, keeps the first four preferred sites, and seeks eight additional flat sites nearby. Exact locations are logged; the search may spread samples out. Extra low specimens are checked for visible crowns and vegetation at projected vertices. If placement fails, no new review root is committed; inspect Console, not the working F. Review geometry and scale from actual flight altitude before selecting props for production. Offline geometry checks passed; Unity bake and visual review pending.

## Commands

In saved Edit Mode, compile, then `GeographyAuthoring.BakeSector("F","SW")` and `SectorNatureAuthoring.BakeSW()` (namespace `M01GeographyStudy02`). Open and inspect the restored F before optionally running `SectorNatureAuthoring.BuildStoneKitReview()`. No global bake required.
