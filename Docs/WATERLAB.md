# Water laboratory — WATERLAB08 (2026-12-08)

Isolated visual research, not a production water replacement. M04/M05 and WATER09 remain unchanged. Open the saved `Assets/_Project/Scenes/Sandboxes/RiverStudySandbox.unity` via `Air Combat/Sandbox/Art/Water/River Study` or `AirCombat.RiverStudyAuthoring.OpenOrCreate()`. Do not regenerate the saved scene. The shared M04 riverbed/footprint, combat lighting and the committed 2048×1536 linear BankField (R depth/32, G approximate distance to shore/64) are reused. The 16-unit irregular clipped lattice is built lazily in Play, shared by both renderers and released on exit.

## Retained comparisons

- **1**: WATER09 production reference, unchanged original mesh/material.
- **2** (legacy key **5**): WATERLAB04 calm facets, the best single-surface candidate, unchanged. Amplitude .55, frequency .60, speed .48, contrast 1.1, crest .32 and fragmented contact foam. Not accepted for production yet.
- **3** (legacy key **8**): WATERLAB08 strong dual surface, default and reset target. Previous dual test confirmed both renderers active but the lower layer barely read. Increase vertical gap 3.2 → 6, lower amplitude .82 → 1.6, frequency .48 → .32 (1.5× wavelength), contrast 1.45 → 2.8, upper base opacity .58 → .45 plus grazing Fresnel. Upper waves and foam unchanged. More conservative shallow-water opacity fade (depth 7.5–13, bank distance 6–18) avoids revealing the bed where the lower mesh intersects it. Separate materials `RiverStudy07Upper/Lower` retained with their GUIDs; no new material or scene asset. Not physically simulated or refractive. Deliberately exaggerated, not final balance.

F6 zoom (80/35/220); F7 bank bookmarks; WASD pan, Shift fast; R reset. F8 toggles upper renderer, F9 lower renderer (dual only); HUD shows both actual visibility states. Switching modes restores visibility; 1–3 also support NumPad. No extra runtime surface outside dual. Verify at gameplay scale, pan, both banks, R and all modes; compare isolated lower and combined; inspect opacity near shore, shader errors, transparent ordering and frame time. Unity compilation and visual review pending.

## Cleanup and next action

Retired WATERLAB01 ribbons, 02 lit waves, 03 fine facets, 05 river flow and 06 virtual underbody: delete their materials, shaders and metas, obsolete controls and old scene references; prior passes remain in Git history. Keep BankField, the geometry generator, accepted single-layer candidate and dual materials. The authoring menu opens the saved scene; missing-scene creation requires the retained assets and never replaces an existing authored scene or bank field.

If strong dual shows real separation, tune down to taste; otherwise keep calm facets as the single-surface candidate and defer water polish. No automatic promotion to M04/M05. Next gameplay task remains the M05 bomber role and first combined 3+3 encounter (see HANDOFF.md / MISSION_05.md).
