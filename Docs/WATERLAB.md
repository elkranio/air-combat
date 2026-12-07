# Water laboratory — WATERLAB11 (2026-12-08)

Open the saved `Assets/_Project/Scenes/Sandboxes/RiverStudySandbox.unity` via `Air Combat/Sandbox/Art/Water/River Study` or `AirCombat.RiverStudyAuthoring.OpenOrCreate()`. The sandbox reuses the M04 riverbed and footprint, combat lighting, and the 2048×1536 linear BankField (R encodes depth/32, G encodes approximate distance to shore/64). The 16-unit irregular clipped lattice is built lazily in Play, shared by both renderers and released on exit.

## Retained comparisons

- **1**: WATER09 production reference, unchanged original mesh/material.
- **2**: WATERLAB04 calm facets, the best single-surface candidate, unchanged. Amplitude .55, frequency .60, speed .48, contrast 1.1, crest .32 and fragmented contact foam. Not accepted for production yet.
- **3** (legacy key **8**): WATERLAB08 strong dual surface, retained exaggerated comparison. Previous dual test confirmed both renderers active but the lower layer barely read. Increase vertical gap 3.2 → 6, lower amplitude .82 → 1.6, frequency .48 → .32 (1.5× wavelength), contrast 1.45 → 2.8, upper base opacity .58 → .45 plus grazing Fresnel. Upper waves and foam unchanged. More conservative shallow-water opacity fade (depth 7.5–13, bank distance 6–18) avoids revealing the bed where the lower mesh intersects it. Separate materials `RiverStudy07Upper/Lower` retained with their GUIDs; no new material or scene asset. Not physically simulated or refractive. Deliberately exaggerated, not final balance.

- **4**: restored WATERLAB05 river flow, exact historical material/shader/metas. Softer branch-aligned waves and muted crests; keep as independent reference.
- **5**: WATERLAB09 soft depth, retained comparison; user reports excessive smoothing and lack of readable relief. Independent upper/lower materials. Branch waves from 05, amplitude .48, contrast 1.12, crest .21, 65% smooth wave normals blended with geometric facet normals. Deep opacity .58 plus Fresnel, shallow fade to opaque, same foam. Actual lower surface 3.2 units below, amplitude .9, frequency .38, speed .20, contrast 1.5, broad low-frequency submerged tonal variation .24. This is artistic layering, not physical water/refraction. No changes to retained modes.

- **6**: WATERLAB10 Surface Detail, former default. Independent opaque `RiverStudy10` material/shader, unchanged mode 4 displacement, lattice and branch wave phases. Facet contrast .95 → 1.24 (+31%), crest strength .14 → .18, slightly darker deep tone and brighter teal shallows. Sparse world-space glints track the dominant wave phase, broken by anisotropic envelopes; derivative-based filtering fades unresolved details. Inspector glint strength .42 (0 disables), density .62, separate tint; original foam unchanged. One surface only; no refraction, simulated depth or additional renderer. Retain all other modes unchanged.

- **7** — WATERLAB11 Water Art. Default on Play and after **R**. Select **3** and **7** to compare in place.

Use the number row or NumPad to select modes 1–7. **F6** cycles orthographic sizes 80, 35 and 220. **F7** cycles bank bookmarks. **WASD** pans, and **Shift** speeds up the pan. In modes 3 and 5, **F8** and **F9** toggle the upper and lower renderers. Switching modes restores layer visibility.

## WATERLAB11 Water Art

Mode 7 uses the same clipped lattice as Dual Strong. Wave phases curve across the channel and blend across the junction. The vertex shader displaces the mesh and calculates the wave slope. Facet normals influence the lighting where they agree with the slope, which softens the sharp triangles while preserving the low-poly surface. The crests pick up broad highlights from the existing main light. A slower tonal field shares the wave phases and comes through more strongly in the troughs, giving the channel a sense of depth in one opaque forward pass.

The BankField pins the waterline and drives the shallows and foam. Foam gathers in patches of varying width at the contact edge, with a softer outer fringe. The first Play Mode pass gave the channel depth but produced sharp facets and a near-continuous foam line. The final pass reduced the weight of the steepest facets, broke up the foam and broadened highlights along the lit face of each crest.

### Play Mode review

C# and the final shader compiled in Unity 6000.6.10f1 / URP. A Play Mode probe verified all seven material selections, the original and subdivided meshes, dual-layer visibility and reset to mode 7 at 50° / orthographic size 80. Mode 7 used one opaque pass on the existing 26,381-triangle lattice with the lower renderer disabled. Unity reported zero console errors. GPU frame time in a mission remains unmeasured.

The 1440 × 810 A/B captures use the same camera and animation phase within each pair. The three bank views use the gameplay scale. The wider view includes all three arms. A five-second recording at gameplay scale was also checked for motion in the crests, current and foam.

| View | Ortho size | Dual Strong (3) | Water Art (7) |
| --- | ---: | --- | --- |
| Bank near the junction | 80 | [Mode 3](WATERLAB11/Mode3-JunctionBank.png) | [Mode 7](WATERLAB11/Mode7-JunctionBank.png) |
| West bank | 80 | [Mode 3](WATERLAB11/Mode3-WestBank.png) | [Mode 7](WATERLAB11/Mode7-WestBank.png) |
| East bank | 80 | [Mode 3](WATERLAB11/Mode3-EastBank.png) | [Mode 7](WATERLAB11/Mode7-EastBank.png) |
| Junction overview | 220 | [Mode 3](WATERLAB11/Mode3-Confluence.png) | [Mode 7](WATERLAB11/Mode7-Confluence.png) |

The baked bank field and terrain govern the visible contact edge. Foam is faint where a steep foreground bank hides it. Depth comes from color and lighting on the displaced mesh. The sandbox candidate is ready for user review before any mission integration.

## Cleanup and next action

WATERLAB08 retired 01 ribbons, 02 lit waves, 03 fine facets, 05 river flow and 06 virtual underbody. WATERLAB09 restores 05 from Git history; 01–03 and 06 remain retired. Keep BankField, the geometry generator, accepted single-layer candidate and dual materials. The authoring menu opens the saved scene; missing-scene creation requires the retained assets and never replaces an existing authored scene or bank field.

User reported that the earlier softer version was removed prematurely. Mode 5 was too smooth, and mode 4 remains the flow reference. Mode 6 glints can read as detached shapes. Keep modes 1–7 available for comparison. WATERLAB11 is confined to the saved sandbox and leaves promotion to M04 or M05 for a separate, accepted pass.
