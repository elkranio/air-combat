# M01 mountain route contract (CORRECT01 → CORRECT02)

2026-12-11. The old 15-chunk south-to-north chain was rejected because it blocked the north passage. CORRECT02 restored the macro route and was reviewed locally. [APEX01](M01_RIDGE_APEX01.md) is the current local crown refinement, not a new layout.

- Workbench: Assets/_Project/Scenes/Sandboxes/M01MountainAuthoringSandbox.unity. Operation X=-1100..2200, Z=-1400..2550; flight Y78; F ground -2000..3200.
- Inverted V: west leg bends NE, apex near X640/Z1240, east leg returns SE. Both tips extend to Z=-1620; south crossings near X=-265 and X1429 remain blocked beyond Z=-1400. Interior valley clear; no southern closure, north wall or filled plateau.
- Preserve western corridor between A/B/C, north passage to three Watchers, east/optional access and RTB. Do not move objectives or SAMs to compensate. Actual Y78 geometry, actual actors and SAM ranges matter more than sketches.
- Preserve accepted G3/04 sources and F/CL06, WALL08J, original mission, camera and flight. Use independent derived assets; no reinstall/regeneration of rejected chain.
- Verify closed exterior, F burial, individual/union Y78 sections, intended joins and southern crossings, clear valley/north and actual buffered routes. Bake isolated sandbox map once; confirm with Tab and normal flight/no-clip OFF. Offline samples are not continuous aircraft collision or turn-radius proof.
- Macro layout reviewed locally; APEX visual acceptance pending. After acceptance, seam/foot/slope dressing only as needed; PROD05 separate promotion.
- Historical route diagrams and discarded installation plan: [pre-cleanup snapshot](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/M01_RIDGE_LAYOUT_CORRECT01.md). Do not load raw SVG for routine work.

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
