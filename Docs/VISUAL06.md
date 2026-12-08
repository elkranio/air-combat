# VISUAL06 — woodland and understory comparison

Review outcome: original 0 won decisively. New trees are too small at game distance and the extra shrubs create noise. Keep original authored silhouettes and dimensions; the grouping idea is worth testing independently. Superseded by [VISUAL07](VISUAL07.md); historical variants now use Ctrl+Alt+Shift+0–3.

2026-12-09 | Base master `076749c3dcbf3dbe5281867c71b55c59b49da240`. User and assistant chose VISUAL05/3 Lush Contrast L: a compromise on polygon contrast and minimal perceived green tint. Keep Golden Daylight, Arcade Contrast objects, and the original terrain face assignments. This is a working visual reference, not a final mission rollout.

Open the existing Phase01_Airfield_Working scene, enter Play Mode and focus Game View. Use number row or numpad, with identical camera and resolution for screenshots.

| Key | Direction | Change |
| --- | --- | --- |
| 0 | Original woodland | Exact saved woodland meshes under the accepted color/light combination |
| 1 | Woodland | Denser irregular groves and clearings; mainly pines, moderate size variation |
| 2 | Mixed Forest | Same tree sites; wider height variation and more broadleaf crowns |
| 3 | Natural Richness | Same trees as 2, plus grouped low shrubs around selected trees |

H hides/shows the legend. Ctrl+Alt+0–3 opens VISUAL05 contrast, Ctrl+Shift+0–3 VISUAL04, Ctrl+0–3 VISUAL03, Alt+0–3 palettes, Shift+0–3 light. CLI: `SelectWoodland(int)` on Phase01LightingReview. Historical choices restore original woodland. No scene installer required.

## Implementation

`Phase01WoodlandPreview` is a runtime-only helper using the four existing woodland MeshFilters and their six Arcade Contrast material slots. Generate deterministic jittered tree sites within their original local mesh bounds, sample the actual terrain triangles for surface height, reject verge and hardscape envelopes plus margin and steep slopes. Prevent overlap between region envelopes. Two-scale noise sets grove density. All variants share the same tree sites; mixed changes species and scale, richness adds small shrubs. Use procedural faceted conifer and broadleaf shapes, with flat face normals. Retain the existing shrubs/stone mesh. Each variant uses four combined meshes instead of individual tree GameObjects. Cache per region/variant, restore original meshes on historical switches and disable, destroy temporary meshes on dispose. No modification of source assets, terrain, material colors, camera, lighting, URP or gameplay. Exclusion boxes are conservative and provisional; verify composition and road/fence clearances in the rendered view. Density, tree shapes and sizes are experimental rather than approved production assets.

## Acceptance

Compare all four screenshots. Check clustered composition, distinct silhouettes and a readable mix of groves/open spaces; ensure no clipping of runway, taxiways, fences or visible buildings, and no floating trees. Confirm 2/3 identical trees with additional shrubs only in 3. Confirm switching 0 and historical presets restores original geometry; revisit all variants in arbitrary order. Stop/restart returns to 0; no saved scene or material changes. Compare Console tree/vertex counts and frame timing; runtime performance not yet measured. Static patch verification only, Unity compilation and actual visual review pending.
