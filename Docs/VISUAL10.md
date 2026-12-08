# VISUAL10 — broadleaf palette refinement

2026-12-09 | Based on master `0f702c9a5e7970bf2a8c7376d10887825fb535d3`. User and assistant prefer VISUAL09/3 Forest Bed; user asks for slightly reduced strength. Set all four foliage comparisons to 90% of that effect (32% -> 28.8% maximum RGB reduction, cool bias also scaled). Preserve exact VISUAL08/1 Soft Edges placement, original tree geometry, accepted Lush Contrast L ground, Golden Daylight, Arcade Contrast objects, pine colors and camera.

Review result: user and assistant selected Deep Leaf (2); keep Forest Bed at 90%. VISUAL11 uses this exact visual base, with L + 0–3 retaining the historical foliage comparison. See [VISUAL11](VISUAL11.md).

Play Mode in Phase01_Airfield_Working: 0–3 / numpad, H toggles legend, F + 0–3 restores the exact historical VISUAL09 strengths. Existing C, D and modifier shortcuts unchanged. CLI: `SelectFoliage(int)` on Phase01LightingReview. No installer.

| Key | Direction | Broadleaf | BroadleafTip |
| --- | --- | --- | --- |
| 0 | Arcade foliage control | #43894A | #72A94C |
| 1 | Fresh Leaf | #438649 | #689D50 |
| 2 | Deep Leaf | #397D45 | #5D964F |
| 3 | Cool Leaf | #47864F | #63985D |

These are material RGB values, not screenshot pixel colors. 0 retains the exact Arcade foliage colors on the newly softened floor. 1 mainly reduces the bright yellow-green tip; 2 deepens both tones; 3 shifts slightly cooler while retaining natural green. Modify only existing temporary Broadleaf and BroadleafTip material copies (including any existing shrubs that share those materials). Preserve all other material families. Restore Arcade foliage on historical switches and disable; previous ground strengths remain exact. No asset mutation, no new geometry, no new material slots for foliage.

Acceptance: choose foliage that still reads distinctly from conifers and does not become plastic lime or muddy olive; compare same framing, confirm floor and all non-leaf materials stay identical on 0–3. Check F + 0–3 and other historical switches, repeated switching and stop/restart. Compile and rendered verification require Unity; production optimization and rollout remain pending.
