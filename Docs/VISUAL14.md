# VISUAL14 — final Daylight micro-polish

2026-12-09 | Based on master `d468cee52da84df244663e1fa21e939f364b7071`. Both chose VISUAL13/2 ACES Daylight as the base. User requests one final micro-polish and then stop static global-grade iteration. Retain the ACES tone curve, accepted light, nature, materials, geometry, camera and AA.

Play Mode in Phase01_Airfield_Working: 0–3 / numpad, H hides legend. E + 0–3 retains exact VISUAL13 exposure comparison; T/P and earlier shortcuts unchanged. CLI: `SelectFinalGrade(int)` on Phase01LightingReview. No installer.

| Key | Direction | Exposure EV | Lift offset | Gamma offset | Saturation adjustment |
| --- | --- | ---: | ---: | ---: | ---: |
| 0 | Exact ACES Daylight | +0.55 | 0 | 0 | 0 |
| 1 | Daylight Clear | +0.61 | 0 | 0 | 0 |
| 2 | Daylight Open | +0.55 | +0.003 | +0.025 | 0 |
| 3 | Daylight Vivid | +0.58 | +0.002 | +0.015 | +1.5 |

Contrast 0, ACES, neutral hue and white balance, white filter, unchanged gain. LiftGammaGain inactive on 0/1; neutral trackballs on 2/3. Vivid tests a deliberately tiny **global** saturation adjustment, not selective green grading. Values are experimental, not measured display luminance. Every selection reestablishes exact VISUAL13/2 before applying offsets; historical Apply resets saturation and disables LiftGammaGain, avoiding cumulative grading or leaks. No bloom, lens effects, motion blur, vignette, new render pass or saved scene/asset modifications. Reuse the isolated temporary camera Volume.

Compare 0–3 with identical framing and check 3 → E+2 → 0 → T/P historical presets, then restart Play Mode. Pick the best static grade, including 0 if the changes do not improve it. Do not iterate the static global look again merely for tiny preference differences. Next verify actual game camera, readable aircraft and combat VFX, motion clarity/AA and performance before production rollout. Unity compile/render remain local tasks.
