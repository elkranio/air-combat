# VISUAL02 — Phase 01 palette comparison

2026-12-09 | Based on master `085db604844edbd2e990183361bc18345f56958c`. VISUAL01 A (Golden Daylight) accepted as provisional working light by user and assistant; gain judged marginal. Original and B reviewed; fourth supplied screenshot duplicated B, not C. No final art style or biome name approved.

## Review outcome — 2026-12-09

User and assistant favor variant 3 for architecture, asphalt, vegetation and other objects, but its grass is too saturated for a dominant background. Variant 2 reads as a distinct dry biome; retain for future reference. Golden Daylight remains provisional. Next: [VISUAL03](VISUAL03.md), ground only. Historical VISUAL02 controls below now require Alt+0–3 in the working scene.

## Review

Open the existing Phase01_Airfield_Working scene and enter Play Mode. The initial view is the original material palette under A lighting. Focus Game View and keep framing, resolution, scale and light fixed. The number row or numpad switches material palettes:

| Key | Direction | Intent |
| --- | --- | --- |
| 0 | Original palette | Exact existing materials, A lighting; control |
| 1 | Verdant Calm | Closer meadow/hill values, earthy muted greens, cool restrained roofs |
| 2 | Dry Summer | Warm dry-grass/olive ground, warm concrete, darker cool forest/roof separation |
| 3 | Arcade Contrast | Brighter green ground and richer forest/teal architecture, without changing warning/weapon colors |

H toggles the review overlay. Shift+0–3 restores the original material palette and selects the historical lighting variants; a plain number returns to A light and the requested palette. `SelectPalette(int)` is also callable in Play Mode. All comparisons use the existing saved camera and production URP. No post-processing changes. Do not mix light and palette when comparing.

The review changes the base colors of named terrain, vegetation, stone, pavement and architecture materials. Exact source RGB choices are in `Phase01LightingReview.cs` (`Phase01PalettePreview.Colors`); they are provisional material RGB, not calibrated screenshot colors. Aircraft, orange/white/yellow signal and marking materials and other unmatched materials are unchanged. Terrain triangulation, mesh normals, spatial distribution, tree density and placement remain unchanged: this pass narrows terrain color variation only, not a macro-region or geometry rewrite.

Only MeshRenderers in the owning review scene are examined. One temporary clone per matching material source is reused across renderer slots. 0 restores the original shared material arrays. Repeated switches use absolute preset values. On disable the original arrays are restored and copies destroyed. Nothing is saved to material assets or other scenes. The original scene light settings remain saved; A is applied on Play. No authoring installer, new scene, asset GUID migration or Build Settings change.

## Acceptance

- Play starts with A light and original materials. Press 1/2/3/0 and compare; arbitrary switch order should reproduce the same picture. Check log for captured material/renderer counts and verify visible terrain and roofs actually change.
- H hides/shows label; Shift+0–3 can still review the original lights; a plain number restores A. Stop/restart returns to the same control and no asset is dirty from the review.
- Compare broad ground noise, separation of trees/architecture/aircraft, runway readability, overall warmth and whether the world remains sufficiently calm for combat effects. Pick, blend, or discard variants. Next pass may address actual macro-region terrain distribution rather than additional tinting.
- Full Unity compilation, runtime behavior, rendered comparison and regression require local verification; static patch/application checks are not a substitute.
