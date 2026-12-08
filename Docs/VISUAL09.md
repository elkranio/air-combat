# VISUAL09 — tree-to-ground integration

2026-12-09 | Based on master `f5c7d22bac5364d6d3cdba962f093da5b8690051`. VISUAL08/1 Soft Edges accepted. The remaining deficiency is that the woodland sits on an almost identical meadow surface rather than visually belonging to it. Keep Golden Daylight, Arcade Contrast, Lush Contrast L, original polygons and exact Soft Edges placement/geometry/colors. Do not add bushes, grass, decals, alter broadleaf colors or change lighting/postprocessing in this pass.

Review result: both favor Forest Bed (3), with the user requesting a slight reduction in intensity. VISUAL10 uses 90% of the Forest Bed effect across all foliage comparisons; historical VISUAL09 remains exact (hold F + 0–3). See [VISUAL10](VISUAL10.md).

Open Phase01_Airfield_Working, Play Mode, focus Game View. Initial 0 exact accepted Soft Edges. Press 0–3 or numpad; H toggles legend. Hold C + 0–3 for VISUAL08 composition, D + 0–3 for VISUAL07 density. Earlier modifier shortcuts unchanged. CLI: `SelectGroundIntegration(int)` on Phase01LightingReview. No installer.

| Key | Direction | Maximum RGB reduction in dense cores |
| --- | --- | --- |
| 0 | Soft Edges control | None |
| 1 | Understory | 12%, neutral shade |
| 2 | Woodland Floor | 22%, slight cool bias |
| 3 | Forest Bed | 32%, slightly stronger cool bias |

Use actual emitted tree anchors from the selected woodland meshes; no independently generated forest footprint. Accumulate a distance-weighted neighborhood density within 10 local units. A solitary tree contributes too little to darken an entire face appreciably. Sample centroid plus three interior points of every original terrain triangle, quantize to three graded nonzero shade levels and retain its original material family. Verge remains untouched. Keep original vertices, normals, UVs and bounds, never add or subdivide faces. Clone terrain mesh and add submesh/material buckets only for nonempty shade levels; at most 21 total slots. This is a review implementation (extra draw calls), not yet an optimized mission shader or production terrain generator. Apply only different strengths to the same mask on 1–3. Preserve unshaded faces exactly. No source assets edited. Restore exact prior mesh/materials on 0, historical switches and disable; destroy temporary resources when leaving review. Console reports actual tree, face and material counts.

Acceptance: distinguish coherent forest floor from random dark spots, no exaggerated painted discs at solitary trees, no dirty olive cast, no changes to open meadow or runway verge, no lost original faceted character. Compare 0–3 at same camera framing; revisit 0 and historical passes and repeat selections. If the strongest version reads as a second shadow or dark polygon camouflage, reject it. Check Console and frame timing; Unity compile, rendered review and performance remain local validation tasks. No mission rollout yet.
