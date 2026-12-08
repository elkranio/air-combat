# VISUAL01 — Phase 01 lighting comparison

2026-12-09 | Based on master `8681e00a0086292924aead8bfd5a628e35ec66bd`. The user confirmed the RENDER01 airfield visual result and requested three switchable lighting directions. Current goal: visually compare light before changing palette or terrain. A — Golden Daylight was selected as the provisional visual baseline after comparing Original, A and B. Improvements were marginal; C was not captured in the supplied screenshots. VISUAL02 now starts on A and compares material palettes. See [VISUAL02](VISUAL02.md) for current controls.

## Review (historical VISUAL01 controls)

Open the existing `Assets/_Project/Scenes/Polish/Phase01_Airfield_Working.unity`, enter Play Mode and focus Game View. Use number row or numpad. Keep resolution, Game View scale and camera identical across screenshots. Use H to hide/show the small review legend if desired. No authoring installer or scene rebuild is required.

| Key | Direction | Sun pitch | Sun RGB (approx.) | Intensity | Shadow strength |
| --- | --- | ---: | --- | ---: | ---: |
| 0 | Original | Saved rotation | (1, .935, .82) | 1.39 | .86 |
| 1 | A — Golden Daylight | 45° | #FFE2BE | 1.42 | .78 |
| 2 | B — Premium Military | 50° | #F4F1E7 | 1.24 | .88 |
| 3 | C — Arcade Cinematic | 38° | #FFD3A0 | 1.55 | .82 |

All variants keep the original sun azimuth, roll, shadow type, shadow biases and ambient intensity. They use the existing Trilight ambient mode (not a flat color). RGB values are direct Unity Color components, not post-processed screen colors.

| Variant | Sky | Equator | Ground |
| --- | --- | --- | --- |
| Original | .56, .64, .72 | .33, .40, .38 | .22, .25, .19 |
| A | .58, .65, .73 | .35, .40, .45 | .25, .27, .29 |
| B | .45, .51, .60 | .25, .29, .34 | .16, .19, .23 |
| C | .50, .64, .78 | .26, .37, .48 | .17, .23, .30 |

A is a moderate warmer day with cooler fill; B is the subdued military direction, with more pronounced shadows; C has longer shadows and the strongest warm/cool contrast. These are starting experiments, not calibrated output colors.

`Phase01LightingReview` is attached only to the Daylight object in the working scene. It snapshots original light/ambient settings on entering Play Mode, applies variants from absolute values (not cumulative), restores the snapshot on 0 and restores the local sun on disable; ambient restoration is restricted to the active owning scene. No URP override, asset mutation, material edits, camera edits, scene duplication, global volume or build settings change. The scene starts with its authored baseline; no winning variant is saved automatically.

## Acceptance (historical test plan)

- Play starts at 0. Check 1, 2, 3, 0, then arbitrary repeat order and confirm the same image for each preset. H only toggles the label.
- Stop and restart: original light/ambient and camera framing are unchanged. No missing scripts or Console errors. Verify sun pitch, color, shadow strength and actual ambient effect if images are too similar.
- Compare aircraft silhouette, hangar volumes, runway readability, nature and the desired warm/cool balance. Do not select solely on brightness or saturation. The goal is a restrained world with expressive arcade action.
- Pick a direction or blend after reviewing screenshots. Record accepted values before rolling out across Phase 01. Color/palette, post-processing, terrain, vegetation, props and action VFX are separate future passes.

User confirmed the working comparison and provided Original/A/B screenshots; the supplied fourth image duplicates B. A is the working light, not final campaign lighting. Full regression was not run here.
