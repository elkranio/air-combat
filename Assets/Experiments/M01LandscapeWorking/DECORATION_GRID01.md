# M01 F — DECORATION_GRID01 / B3 NATURE01

User accepted SW and NW as initial coverage and requested a full-map sector grid, followed by woodland/stone population and a gameplay-camera screenshot atlas. Do not iterate on isolated bedrock or RockHill experiments.

## Grid

Full terrain bounds X/Z -2000..3200. Six columns A–F west to east, six rows 1–6 north to south. X edges: -2000, -1040, -240, 560, 1360, 2160, 3200. Z edges: 3200, 2040, 1240, 440, -360, -1160, -2000. Interior cells are 800 units; edge cells absorb leftover space instead of creating thin slivers. Total 36 cells.

Legacy aliases: B4=NW, B5=SW, C4=NE, C5=SE. Preserve their existing scene roots, draft names, mesh banks, GUIDs and baked content. The new grid is decoration/review only: old GeographyLayout relief edits, seam IDs, and Country mesh partition are unchanged. Country ground is sampled directly, filtered to each new cell, with forest bed faces assigned by centroid. Decoration anchors are created on demand by nature bake. No runtime system or gameplay changes.

Scene View: `SectorOverlay.FrameAll()` or `SectorOverlay.Frame("B3")`. Labels: N+S means both active roots contain children, N/S means only one, -- means neither; this is bake presence, not art approval. Rock-dominated and off-playable cells should be assessed, not blindly filled.

## First new cell B3 (X -1040..-240, Z 440..1240)

Three variable-width woodland belts, four small copses, four openings, 763 target trees; two sparse stone pockets, four groups requested (one minimum per pocket). Existing relief and cliffs remain. Actual placement depends on protection and slope masks. No new assets beyond plans, no terrain rebake. First run `SectorNatureAuthoring.BakeNature("B3")`, then `SectorNatureAuthoring.BakeStones("B3")`. If stone seating fails, keep the forest and adjust the local plan, never bypass safety constraints. Do not rebake SW or NW.

## Review

After coverage, ask Codex for an indexed full-map gameplay-camera atlas: fixed camera pose/scale/light, overlapping shots, world-space coordinates, sector IDs, overview and contact sheets. Assess empty meadows, abrupt bed color, recurring forest shapes and seams before targeted polish. Actual Unity compilation, B3 placement and profiling pending.
