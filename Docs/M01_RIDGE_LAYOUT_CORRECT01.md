# M01 RIDGE_LAYOUT_CORRECT01 — restore mission macro layout

**2026-12-11 / NEXT ATOM.** User spotted a macro-layout regression in the installed mountain sandbox's Tab map after CHUNK09–17. The new chain crosses the full operation rectangle south-to-north. The model shapes, whole-face E atlas, 12% noise, fixed-camera faceting and overlapping closed-solid workflow remain useful. The placement is wrong. Do not equate a continuous Y78 section with a correct mission route. This is a layout correction before any seam polish or props.

## Reference and scope

- Open [M01_RIDGE_LAYOUT_CORRECT01.svg](M01_RIDGE_LAYOUT_CORRECT01.svg). Dark line is a hand-traced approximation of the observed 2026-12-11 Tab-map ridge; mint line is the actual historical station centerline mapped from `Assets/_Project/Editor/Mission01MountainLayoutAuthoring.cs` (`Stations`). This is not a measured export of either mesh footprint. Exact stations below are the coordinate reference. [M01RIDGE_LAYOUT01](M01RIDGE_LAYOUT01.md) is the historical blockout (not final approved art); [MISSION_01_ROCK_LAYOUT_V3.svg](MISSION_01_ROCK_LAYOUT_V3.svg) is the older 3200-square route sketch, not the current bounds.
- Actual operation rectangle: X=-1100..2200, Z=-1400..2550; flight Y78. F ground extent -2000..3200. Preserve original production mission, actors and flight rules. Current workbench `Assets/_Project/Scenes/Sandboxes/M01MountainAuthoringSandbox.unity`. The Tab screenshot confirms a continuous-looking full-height chain and a visible map, not all 15 native mesh hashes or actual contact/performance.
- Original intent: two sloping branches meeting at a northern apex near (640,1240), interior valley retained, both southern crossings (near X=-265 and X=1429) blocked past Z=-1400. North of the apex is open for the main Watcher route. No in-bounds southern closure across the valley, no northern extension to Z2550, no filled plateau. Route guides are not rails; preserve usable western corridor between A/B/C, northern passage to three Watchers, east/optional access and airfield return. Do not change SAM positions/ranges or move objectives to compensate for a bad mountain layout.

## First implementation in next chat

1. Inspect actual saved workbench, active mesh paths/transforms, source exports and Y78 map. Compare the real current footprint and the station target against the saved original M01 geography, SAM coverage and objective positions; inspect the original contour, not just the schematic. Preserve a recoverable checkpoint of the 15-chunk state. No destructive changes to accepted native assets or Blender sources.
2. Determine where current ridge diverges. Keep G3/04 and south segments where compatible with intended route and actual joins. Do not assume all southern chunks must stay or that 07 is the exact first offending chunk. Derive new assets for replacement sections; retire rejected placements in the sandbox, not wholesale delete historical files. Reuse shape grammar and materials; follow global inverted-V route first, local asymmetric snake second. Plan both branches together, include turn at the apex, keep interior valley; bend and vary width without narrowing required flight corridors. Produce a complete coordinate-based placement before batch geometry generation, rather than a new chain along +Z.
3. Install only in saved clean mountain sandbox. Verify real F rim burial, closed exterior, individual/union Y78 sections, both off-map southern ends, all intended joins and probe both blocked and clear regions. Rebuild only sandbox map once. Test clear connected route from runway to north of apex and three Watchers, optional east approach and RTB, interior valley clear, no unintended gaps or north wall. Check actual flight with no-clip OFF, relevant SAM coverage/terrain interaction and visibility of map edges; preserve runtime cache/authoritative collision semantics. If route conflicts, stop and correct layout rather than relaxing validators. No claim of route proof from sparse probes alone.
4. Review full Tab map with targets/SAMs and flight in both directions. Only after user accepts macro layout: integration pass for visible seams, narrow snow slivers, artificial foot triangles and sparse slope dressing (rock clusters, sparse trees at suitable feet, secondary ribs). No global art reset, lighting/camera retune, F bank or WALL08J modifications. PROD05 only after acceptance, separate promotion and regression.

## Historical state

G3 and CHUNK04 accepted visually; CHUNK05/06 accepted for continuation, seam/foot issues deferred. CHUNK07/08 generated and installed (CHUNK08 confirmed in Unity Console after CLI returned no text); CHUNK09–17 map review exposed wrong macro route. `EDITOR_CONNECTION_LOST` was a separate CLI symptom; no reason to reinstall earlier passes. [RIDGE_NORTH_COMPLETE](M01_RIDGE_NORTH_COMPLETE.md) is now historical and must not be used as the current next task. Offline geometry tests are not a substitute for level-design verification. Previous source/installers retained for reproducibility. Actual replacement not implemented in this docs-only handoff.

## Source station reference (X, Z, half-footprint width, crest Y)

Exact values from `Mission01MountainLayoutAuthoring.Stations`; width is historical proxy half-width, not guaranteed final Y78 cross-section. Preserve route intent; adjust final mesh dimensions after measuring flight corridors.

| X | Z | Half-width | Crest Y |
|---:|---:|---:|---:|
| -275 | -1620 | 120 | 158 |
| -263 | -1360 | 130 | 148 |
| -260 | -1110 | 134 | 168 |
| -223 | -890 | 114 | 152 |
| -150 | -720 | 124 | 170 |
| -57 | -540 | 115 | 148 |
| 26 | -350 | 120 | 164 |
| 157 | -130 | 125 | 155 |
| 280 | 70 | 111 | 170 |
| 344 | 315 | 127 | 150 |
| 475 | 640 | 133 | 173 |
| 480 | 845 | 115 | 151 |
| 560 | 1050 | 103 | 166 |
| 640 | 1240 | 82 | 150 |
| 735 | 1050 | 102 | 168 |
| 810 | 840 | 115 | 149 |
| 915 | 610 | 127 | 172 |
| 1000 | 335 | 116 | 150 |
| 1080 | 115 | 131 | 166 |
| 1165 | -180 | 128 | 154 |
| 1240 | -430 | 115 | 171 |
| 1240 | -610 | 130 | 149 |
| 1360 | -790 | 124 | 165 |
| 1420 | -1040 | 135 | 152 |
| 1430 | -1345 | 122 | 169 |
| 1425 | -1620 | 130 | 152 |
