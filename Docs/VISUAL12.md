# VISUAL12 — brighter ACES / cinematic refinement

Result: Balanced is brighter but flatter; user prefers the depth of original ACES and wants a less dark version. Continue with [VISUAL13](VISUAL13.md); hold T + 0–3 to revisit these exact presets.

2026-12-09 | Based on master `62694701cf9f5c9eec24430aac026a2e582b547c`. VISUAL11/3 ACES was the most interesting to both, but too dark; seek an appearance between Clean Contrast and ACES. Keep exact approved nature baseline VISUAL10/2, Golden Daylight, camera, materials, geometry, URP profile and AA unchanged.

Play Mode in Phase01_Airfield_Working: 0–3 / numpad, H hides legend. P + 0–3 retains exact VISUAL11 (including ungraded and Neutral). All other shortcuts retained. CLI: `SelectCinematic(int)` on Phase01LightingReview. No installer.

| Key | Direction | Tonemap | Exposure EV | Contrast | Lift offset | Gamma offset |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| 0 | Clean Contrast control (VISUAL11/1) | None | +0.03 | +7 | 0 | 0 |
| 1 | Soft Cinematic | ACES | +0.48 | -4 | +0.018 | +0.10 |
| 2 | Balanced Cinematic | ACES | +0.38 | -2 | +0.009 | +0.055 |
| 3 | ACES control (VISUAL11/3) | ACES | +0.25 | 0 | 0 | 0 |

New grades use URP LiftGammaGain with neutral RGB trackballs, positive lift and gamma offsets, unchanged gain. These are artistic starting values, not calibrated luminance matches or literal mixtures of tonemappers. The historical grades keep the new override inactive. Reuse the temporary isolated camera Volume and its disposal path; no new render pass or asset changes. No bloom, lens effects, motion blur, vignette, color filter, hue or saturation adjustment. Return to historical selection or leave Play Mode to restore prior camera state.

Acceptance: preserve ACES depth while recovering readability of shaded hangars, forest and aircraft; keep open grass natural, concrete and markings readable, avoid gray lifted blacks or washed highlights. Compare exact endpoints and both intermediates at same framing, repeatedly switch 1/2/0/3 and P+0–3, check Console and restart. Unity compile/render/performance still require local verification; no production rollout.
