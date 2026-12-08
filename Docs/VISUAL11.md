# VISUAL11 — tone mapping and clean contrast

Result: user and assistant favor ACES for character, but its shadows/midtones are too dark. Continue with [VISUAL12](VISUAL12.md); hold P + 0–3 to revisit these exact presets.

2026-12-09 | Based on master `c59c71cc410d4ee7df2a7aa8d3503f0ce6736af3`. User and assistant chose VISUAL10/2 Deep Leaf; Forest Bed remains at 90%. Lock the approved Golden Daylight, Arcade Contrast objects, Lush Contrast L, Soft Edges trees and foliage colors. The saved workbench camera has HDR and MSAA enabled but post-processing disabled. URP 17.6.0; shared production pipeline unchanged.

Play Mode in Phase01_Airfield_Working: 0–3 or numpad; H hides legend. L + 0–3 retains exact VISUAL10 foliage comparison. F, C, D and modifier shortcuts unchanged. CLI: `SelectPostProcessing(int)` on Phase01LightingReview. No installer.

| Key | Direction | Tonemap | Post exposure (EV) | Contrast |
| --- | --- | --- | ---: | ---: |
| 0 | Exact ungraded Deep Leaf | Off (camera baseline) | — | — |
| 1 | Clean Contrast | None | +0.03 | +7 |
| 2 | Neutral | Neutral | +0.15 | +5 |
| 3 | ACES | ACES | +0.25 | 0 |

1 tests a modest overall tonal separation without a filmic transform. 2 tests highlight roll-off while retaining relatively neutral hues. 3 tests the filmic ACES response; it can change apparent saturation and hue even without a color filter. Exposure offsets are artistic starting points, not matched luminance measurements. Saturation/hue shift/white balance neutral, color filter white, bloom, vignette, depth of field, motion blur, chromatic aberration, film grain and lens distortion off. Bloom deliberately excluded from this test; evaluate separately with representative emissive gameplay effects.

Temporary Global Volume and VolumeProfile owned by the active workbench review. Use layer 30 only if no loaded scene Volume occupies it, scope via the main camera's volumeLayerMask, restore its original mask and post-processing flag on 0, historical switch, disable or error. Do not edit any scene or asset, modify project layers, change AA, HDR, lighting, mesh/material data or pipeline. Release temporary profile, components and GameObject on exit. Compare all four with the same camera and resolution. Verify repeated switches, historical controls and restart, actual MSAA/image clarity, performance, Console and camera state. If no post preset clearly improves the image, retain the exact ungraded control. Unity compile/render/performance remain local validation tasks; no production rollout.
