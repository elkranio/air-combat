# VISUAL08 — woodland composition refinement

Review decision: user and assistant chose 1 (Soft Edges), the most organic layout. Preserve exact composition and tree scale for [VISUAL09 forest-floor integration](VISUAL09.md).

2026-12-09 | Based on master `0395330a20248f51a49da21fd7ee3ee639d701cd`. VISUAL07 restored the original tree silhouette/scale and improved composition. User preferred 2 to 3 near the airfield, but asks for another pass rather than a compromise. Keep Golden Daylight, Arcade Contrast, Lush Contrast L, original ground polygon assignments, camera and all non-woodland meshes/materials fixed.

Open Phase01_Airfield_Working, enter Play Mode and focus Game View. Initial 0 is the exact VISUAL07/2 mesh-generation path. Plain 0–3 or numpad switches comparison; H hides legend. Hold D + 0–3 for VISUAL07 (including original and dense forest). Earlier shortcuts remain unchanged. CLI: `SelectComposition(int)` 0–3 on Phase01LightingReview.

| Key | Direction | Composition |
| --- | --- | --- |
| 0 | Woodland control | Exact VISUAL07/2, existing ranked sites and 2.85 spacing |
| 1 | Soft Edges | Existing grove field, ~72% core trees, graded fringe and rare solitary trees |
| 2 | Airfield Frame | Broader masses behind hangars; more open foreground; regional budget shifts from south to north |
| 3 | Wild Mosaic | Warped broad patches, less uniform clumps, more isolated accents and irregular fringe |

Approximate target budget ~590 trees across four original regions. Exact VISUAL07/2 target is 589 (banker's rounding); Frame targets 589 (275/166/74/74). Actual counts may be limited by safety/spacing; logs report each region. New variants select from the same deterministic, terrain-sampled and hardscape/verge-excluded candidate sites. Separate core, fringe and isolated-tree passes with explicit center spacing; fill at 2.85 if quotas are constrained. The four combined meshes still copy original vertices/normals/UVs/material slots by translation only, no rescaling or new tree models. Existing shrub/stone mesh stays untouched. Historical VISUAL07 placement and geometry emission remain unchanged; cached runtime meshes restored/disposed as before. No asset mutation or production scene edits.

Review: compare 0–3 with identical framing. Look for an intentional open runway foreground, coherent woodland masses, natural edges, distinct silhouettes and a good balance of clearings and visual richness. Verify road/fence clearances, grounded trunks, no excessive crown collisions, stable switching and Console counts/frame timing. Do not accept solely because the variant is better than the previous one; agree that the actual composition works. Visual and performance tests require local Unity. No mission rollout yet.
