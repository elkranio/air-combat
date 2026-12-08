# VISUAL05 — Lush local contrast

2026-12-09 | Based on master `d9f09f64bc75ea291504248aeec10cd9885870be`. User likes VISUAL04 Rich's stronger polygon spots and lack of perceived uniform tint, but also Lush's natural green. Compare Lush against three small contrast-only steps before choosing a working terrain palette. No additional art or environment changes.

**Review outcome:** user and assistant select 3 (Lush Contrast L) as Good Enough working ground. Keep the polygon contrast and natural green; stop tuning grass for now. Proceed to [VISUAL06](VISUAL06.md) vegetation without changing the accepted ground or light.

## Review

Open the existing Phase01_Airfield_Working scene and enter Play Mode. Focus Game View. Initial view 0 is exact VISUAL04/2 Lush. Number row or numpad 0–3 switches the following variants under Golden Daylight and Arcade Contrast objects.

| Key | Direction | Meadow | MeadowLight | MeadowDeep | Verge | Moss | Hill |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 0 | Lush Base | #709B58 | #7FA665 | #63904F | #83A36A | #57864B | #688E58 |
| 1 | Subtle (S) | #709B58 | #80A866 | #628E4E | #84A46B | #558249 | #678C57 |
| 2 | Medium (M) | #709B58 | #82AA67 | #608C4D | #84A56B | #527F47 | #658A56 |
| 3 | Punchy (L) | #709B58 | #83AC69 | #5F8A4C | #85A66C | #507B45 | #648955 |

Main Meadow remains byte-identical. Approximate authored RGB luma distance from Meadow expands by 15/30/45% of the existing difference, not 15/30/45% of absolute brightness; Verge uses half the adjustment. RGB channels scale together per slot to preserve hue and relative saturation, subject to byte rounding. These are authored colors, not measured output luminance or a screen-wide contrast filter. All four use the original face assignments and mesh. No modifications to camera, light presets, trees, buildings, aircraft, asphalt, other material slots, source assets, URP or post-processing.

H toggles legend. Ctrl+Shift+0–3 accesses VISUAL04, Ctrl+0–3 VISUAL03, Alt+0–3 VISUAL02, Shift+0–3 VISUAL01. CLI: `SelectContrast(int)` indices 0–3; `SelectGreen` and historical `SelectTerrain` retain their meaning. The exact Lush control shares its color array with VISUAL04/2. All new choices use the existing temporary ground materials, restored and disposed as before.

## Acceptance

Compare 0–3 with identical camera and resolution. Check same polygon assignments, no changes outside the ground, deterministic results when revisiting a variant including after Organic/Soft or palette changes. Ctrl+Shift+2 and 0 must match; stop/restart returns to 0. Choose one working ground reference before moving to vegetation. Static patch checks only; Unity compile and visual review pending.
