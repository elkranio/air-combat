# VISUAL04 — Natural Green color refinement

2026-12-09 | Based on master `5a03d3a09e8cd7ec611cedad741a0217c6231465`. User preferred VISUAL03 Natural Green: its polygon color spots give the ground life. Organic/Soft were less convincing; the grass is still too olive/washed out. Refine only the six ground colors, not the distribution, geometry, vegetation, architecture, vehicles, lighting or post-processing. Golden Daylight and Arcade Contrast objects stay fixed.

Review outcome: Lush has the preferred natural green, while Rich has more expressive polygon contrast and less perceived overall tint. User requests a small contrast-only pass around Lush, not another palette search. VISUAL05 is now active; Ctrl+Shift+0–3 accesses the historical VISUAL04 comparison. See [VISUAL05](VISUAL05.md).

## Review

Open the existing Phase01_Airfield_Working scene, enter Play Mode and focus Game View. Initial view 0 is exact VISUAL03 variant 1. Plain number row or numpad selects the new comparison.

| Key | Direction | Meadow | MeadowLight | MeadowDeep | Verge | Moss | Hill |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 0 | Natural Green (control) | #768F5C | #819965 | #698257 | #849568 | #607950 | #6E825F |
| 1 | Fresh | #72965F | #7EA069 | #67895A | #819C6B | #5D8052 | #6B8961 |
| 2 | Lush | #709B58 | #7FA665 | #63904F | #83A36A | #57864B | #688E58 |
| 3 | Rich | #668E55 | #80A468 | #567B49 | #789A64 | #4F7447 | #64845A |

Fresh moves toward green with modest saturation; Lush increases green separation further; Rich uses deeper green and stronger light/dark spots. Values are authored material RGB, not calibrated screenshot colors or exact saturation percentages. All four use the original mesh and original triangle-to-material assignments; no new redistribution. H hides/shows the label. Ctrl+0–3 accesses VISUAL03, Alt+0–3 old palettes, Shift+0–3 old lighting. Plain numbers always restore Golden Daylight and Arcade Contrast objects. CLI: `SelectGreen(int)` on Phase01LightingReview, indices 0–3. Existing `SelectTerrain(0..3)` retains its previous meaning.

## Acceptance

Compare 0/1/2/3 with the same camera and resolution. Verify that polygon shapes/assignments and all non-ground colors remain fixed, repeated order is deterministic (including after historical Organic/Soft), and H only affects legend. Stop/restart returns to 0; no asset edits or new scene/component bindings. Choose a working green before proceeding to vegetation distribution. If none works, refine the closest without changing the polygon structure. No production rollout yet. Static patch checks only; Unity compile and visual review pending.
