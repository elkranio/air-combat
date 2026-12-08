# VISUAL03 — ground color and distribution

2026-12-09 | Based on master `4c1c911ee86d7ad6efce57be3ad1763ae62275d3`. User and assistant chose Golden Daylight with Arcade Contrast objects as the provisional visual direction; the latter's grass is too bright/saturated. Keep all other material colors, lights, trees, aircraft, runway markings, camera and URP fixed for this comparison.

User selected Natural Green (1): preserve the existing faceted spots, but reduce the dirty olive cast and increase freshness slightly. VISUAL04 is the active follow-up; Ctrl+0–3 now accesses the historical VISUAL03 comparison. See [VISUAL04](VISUAL04.md).

## Review

Open the existing Phase01_Airfield_Working scene, enter Play Mode and focus Game View. Use number row or numpad; 0 is the Arcade control with A lighting and unchanged terrain. All three alternatives use muted green material colors, with substantially reduced saturation relative to Arcade. Compare the same camera framing and resolution.

| Key | Terrain | Change |
| --- | --- | --- |
| 0 | Arcade control | Exact VISUAL02 variant 3 with A light |
| 1 | Natural Green | Muted colors; original triangle-to-material assignments |
| 2 | Organic Landscape | Muted colors; low-frequency spatial zones on existing faces |
| 3 | Soft Terrain | Muted colors; near-uniform flat meadows, color contrast on steeper/higher faces |

H toggles the legend. Alt+0–3 accesses the old palettes under A; Shift+0–3 accesses the old lighting on the original palette. Plain number restores the A/Arcade baseline before applying the ground variant. No variants are baked into the saved scene. `SelectTerrain(int)` is callable from the CLI in Play Mode.

## Implementation and limits

`Phase01TerrainPreview` in `Phase01LightingReview.cs` targets the sole named Meadow and faceted terrain MeshFilter. It validates the six source slots (Meadow, MeadowLight, MeadowDeep, Verge, Moss, Hill), triangle topology and read access. Variants B/C clone the mesh and repartition triangle indices by centroid noise or slope/elevation respectively. No vertex, normal, triangulation, collider, bounds, tree-placement or asset edits; preserve the original Verge triangle assignments. Material copies belong exclusively to the ground renderer, so shared moss/other vegetation outside that renderer remains Arcade. Keep the low-poly shape shading; this is not smooth shading or a terrain rebuild. Source colors, spatial thresholds and noise parameters are provisional art choices, not calibrated output colors.

Temporary material and mesh instances are reused, restored before historical palette switches and disposed on disable before palette copies are destroyed. A failed terrain binding restores the Arcade control and logs an error. Initial view is control 0. No new scene, installer or asset GUID changes.

## Acceptance

Compare all four screenshots. Ground should become a calm backdrop while aircraft/buildings and forest stay expressive. B should show coherent larger natural regions; C should eliminate arbitrary color changes on flat ground while retaining relief. Check 1/2/3/0 and repeated order, historical controls, no missing refs/Console errors, no dirty asset after exit. Geometry, shadows and object colors should not change (apart from ground material response). Choose a direction before terrain/vegetation production. Static patch checks only; Unity compile and actual rendering pending.
