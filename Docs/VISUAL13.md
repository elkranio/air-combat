# VISUAL13 — ACES exposure-only refinement

Result: both selected /2 ACES Daylight (+0.55 EV) as the base. One final micro-polish in [VISUAL14](VISUAL14.md), then stop static global grade iteration. Hold E + 0–3 to revisit VISUAL13.

2026-12-09 | Based on master `010efff9a78ce1709f15ac1d783f31086e83e3de`. VISUAL12/2 is flatter than the preferred original ACES (/3), which is slightly dark. Isolate exposure before attempting any additional tonal shaping. Keep all accepted nature, light, geometry, materials, AA and URP settings unchanged.

Play Mode in Phase01_Airfield_Working: 0–3 / numpad, H hides legend. T + 0–3 returns to VISUAL12; P + 0–3 returns to VISUAL11. Earlier shortcuts unchanged. CLI: `SelectExposure(int)` on Phase01LightingReview. No installer.

| Key | Direction | Exposure EV | Relative linear exposure vs control |
| --- | --- | ---: | ---: |
| 0 | ACES Original (exact VISUAL12/3) | +0.25 | 1.000 |
| 1 | ACES Bright | +0.40 | 1.110 |
| 2 | ACES Daylight | +0.55 | 1.231 |
| 3 | ACES Sunny | +0.70 | 1.366 |

All four use the exact VISUAL11/3 ACES configuration before setting postExposure. Contrast 0, LiftGammaGain override inactive, saturation/hue/white balance neutral, no tint, bloom or lens effects. Relative exposure multipliers are 2 raised to the EV difference, not measured display brightness. Reuse existing camera-local volume and historical reset/disposal paths. No saved asset or new render pass.

Acceptance: preserve original depth and contrast, improve readability of shaded aircraft, hangar fronts and forest while retaining natural grass and clear markings, avoid washed-out sunlit concrete or excessively saturated foliage. Compare 0–3 in identical framing, then T/P historical presets and repeat to confirm reset. Unity compile/render and in-flight/performance validation remain local tasks; no production rollout.
