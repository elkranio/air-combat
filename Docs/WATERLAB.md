# Water laboratory — WATERLAB09 (2026-12-08)

Isolated visual research, not a production water replacement. M04/M05 and WATER09 remain unchanged. Open the saved `Assets/_Project/Scenes/Sandboxes/RiverStudySandbox.unity` via `Air Combat/Sandbox/Art/Water/River Study` or `AirCombat.RiverStudyAuthoring.OpenOrCreate()`. Do not regenerate the saved scene. The shared M04 riverbed/footprint, combat lighting and the committed 2048×1536 linear BankField (R depth/32, G approximate distance to shore/64) are reused. The 16-unit irregular clipped lattice is built lazily in Play, shared by both renderers and released on exit.

## Retained comparisons

- **1**: WATER09 production reference, unchanged original mesh/material.
- **2**: WATERLAB04 calm facets, the best single-surface candidate, unchanged. Amplitude .55, frequency .60, speed .48, contrast 1.1, crest .32 and fragmented contact foam. Not accepted for production yet.
- **3** (legacy key **8**): WATERLAB08 strong dual surface, retained exaggerated comparison. Previous dual test confirmed both renderers active but the lower layer barely read. Increase vertical gap 3.2 → 6, lower amplitude .82 → 1.6, frequency .48 → .32 (1.5× wavelength), contrast 1.45 → 2.8, upper base opacity .58 → .45 plus grazing Fresnel. Upper waves and foam unchanged. More conservative shallow-water opacity fade (depth 7.5–13, bank distance 6–18) avoids revealing the bed where the lower mesh intersects it. Separate materials `RiverStudy07Upper/Lower` retained with their GUIDs; no new material or scene asset. Not physically simulated or refractive. Deliberately exaggerated, not final balance.

- **4** (legacy key **6**): restored WATERLAB05 river flow, exact historical material/shader/metas. Softer branch-aligned waves and muted crests; keep as independent reference.
- **5**: WATERLAB09 soft depth, default/reset target. Independent upper/lower materials. Branch waves from 05, amplitude .48, contrast 1.12, crest .21, 65% smooth wave normals blended with geometric facet normals. Deep opacity .58 plus Fresnel, shallow fade to opaque, same foam. Actual lower surface 3.2 units below, amplitude .9, frequency .38, speed .20, contrast 1.5, broad low-frequency submerged tonal variation .24. This is artistic layering, not physical water/refraction. No changes to retained modes.

F6 zoom (80/35/220); F7 bank bookmarks; WASD pan, Shift fast; R reset. F8 toggles upper renderer, F9 lower renderer (dual only); HUD shows both actual visibility states. Switching modes restores visibility; 1–5 also support NumPad. No extra runtime surface outside dual. Verify at gameplay scale, pan, both banks, R and all modes; compare isolated lower and combined; inspect opacity near shore, shader errors, transparent ordering and frame time. Unity compilation and visual review pending.

## Cleanup and next action

WATERLAB08 retired 01 ribbons, 02 lit waves, 03 fine facets, 05 river flow and 06 virtual underbody. WATERLAB09 restores 05 from Git history; 01–03 and 06 remain retired. Keep BankField, the geometry generator, accepted single-layer candidate and dual materials. The authoring menu opens the saved scene; missing-scene creation requires the retained assets and never replaces an existing authored scene or bank field.

User reported that the earlier softer version was removed prematurely. Restore 05 and compare 4/5 before accepting or retiring any further version. Check layered motion with F8/F9, shallow opacity, shader compilation, and frame time; no Unity visual validation yet. No automatic promotion to M04/M05. Next gameplay task remains the M05 bomber role and first combined 3+3 encounter (see HANDOFF.md / MISSION_05.md).
