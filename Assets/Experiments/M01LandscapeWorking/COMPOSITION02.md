# M01 F COMPOSITION02 — atlas-guided woodland composition

2026-12-09. Baseline: COVERAGE01, 736 gameplay frames and 79 review sheets from ATLAS01. User reports sector boundaries are not especially visible in flight. Make selected composition corrections, not a universal seam fill. Retain the approved B5/SW, all cliff/ground geometry, lighting, materials, stones, missions and gameplay.

## Changes

- C2/D2: join northern woodland across X560 near Z1815; a broad variable-width shoulder instead of two tapered ends. Inspect frames 0195–0197.
- D3/D4: connect the east massif foot across Z440 near X1225, with a clearing and narrower southern fringe. Inspect 0382, 0383, 0406, 0429.
- E3/E4: broaden saddle woodland into connected lobes with openings; connect across Z440 near X1655, leave large east/south meadows. Inspect 0292, 0293, 0385, 0407.
- B4/NW: append a hooked extension toward the eastern meadow; retain all earlier authored shapes and keep airfield protection. Inspect 0420–0422, 0444.
- D2/E2: reshape the long valley rim and add a short lowland fringe across X1360 near Z1510 to interrupt the residual dark meadow visually. Do not recolor the terrain. Inspect 0222, 0246, 0267, 0269.

Only eight nature plans change. Explicit paired seam windows relax the existing 12-unit per-cell setback to 3.5 units per side; the rest of the boundary remains protected. Existing slope/height, terrain, airfield, objective, stone and spacing guards remain in force. A continuous canopy is an artistic goal, not guaranteed until actual baking. No new models or runtime code.

## Planned trees

- C2: 537 -> 577
- D2: 570 -> 585
- D3: 399 -> 394
- D4: 236 -> 261
- E2: 573 -> 575
- E3: 593 -> 603
- E4: 542 -> 532
- NW: 835 -> 919

Total: 4285 -> 4446; actual counts depend on guards. Existing mesh banks and local IDs are preserved by the normal nature bake.

## Apply and review

Compile in saved Edit Mode, then explicitly rebake nature for C2, D2, D3, D4, E2, E3, E4 and B4 (eight cells). Do not use CoverageAuthoring.BakeCell; it skips populated cells. Do not rebake stones or terrain. FrameAll, then CaptureAll for the identical atlas.

Frame references (ground centers; inspect original gameplay screenshots when available):

- 0195: C2 X376.475 Z1884.238
- 0196: D2 X600 Z1884.238
- 0197: D2 X823.525 Z1884.238
- 0382: D3 X1047.05 Z565.763
- 0383: D3 X1270.576 Z565.763
- 0406: D4 X1270.576 Z400.953
- 0429: D4 X1270.576 Z236.144
- 0292: E3 X1494.101 Z1225.001
- 0293: E3 X1717.626 Z1225.001
- 0385: E3 X1717.626 Z565.763
- 0407: E4 X1494.101 Z400.953
- 0420: B4 X-741.152 Z236.144
- 0421: B4 X-517.626 Z236.144
- 0422: B4 X-294.101 Z236.144
- 0444: B4 X-517.626 Z71.335
- 0222: D2 X1270.576 Z1719.429
- 0246: E2 X1494.101 Z1554.619
- 0267: D2 X1047.05 Z1389.81
- 0269: E2 X1494.101 Z1389.81

Static validation: JSON, bounds, matched windows, patch application. Local Unity compilation and visual verification required. Profile final populated landscape separately.
