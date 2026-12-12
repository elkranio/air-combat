# M01 / ROCK_COLOR01 — mineral palette trial on POLISH02

12 December 2026. User saw POLISH02 in Play Mode: upper continuation is a little rough, but proceed to color before more sculpting. POLISH01 outer rough geometry remains the working reference. No new geometry, materials in shared assets, lighting, URP, camera or campaign changes.

## Review

Open the existing saved POLISH02 with `AirCombat.M01MassifEast02DAuthoring.OpenPolish02();` in clean Edit Mode. Enter Play. Editor-only runtime review starts in B; F9 cycles Original / A (half-strength) / B (mineral contrast) / C (same B with three small irregular vegetation masks). F5–7 return to the existing atlas noise modes; F9 then resumes the color study. Q/R and Dotted 0/2 are unchanged. Compare the same stretch while paused and in ordinary flight in both directions. The original atlas remains the control. If C suggests a safe flight path, reject vegetation or reduce it.

The palette is based on the warm/cool mineral groups in the user's ImageGen reference, using relative RGB shifts calibrated against the actual F7 atlas. Manual contiguous face groups; no random per-face noise. Vegetation uses existing high upward-facing facets, with muted irregular color patches and darker borders, not new geometry or grass props. The patch deliberately does not cover the whole massif. Review the color balance and the transition out of the local painted segment before expanding the treatment.

## Implementation / verification

`M01RockColor01Review` attaches only in Editor Play Mode to the exact POLISH02 scene and checks native mesh name, 11,080 flat triangles and sequential indices, authored face bounds and grass slopes. A transient copy of the single authoritative mesh keeps identical vertices, triangle order, normals and bounds. Only UV0 is changed for palette sampling; the original UVs and shared material are restored in control mode. A transient copy of the existing URP/Lit material uses an atlas with the copied F7 texture in its left half and color/grass tiles in its right half. The source scene, native asset, baked map and shared atlas are not written; no terrain bake. Recolored modes can resample untouched F7 texels (source atlas capped at 2048 per side, bilinear filtering); the original mode uses the original atlas exactly. This is a throwaway visual comparison, not a production material architecture.

Unity compilation, runtime material/UV behavior, map/cache identity handling, Dotted legibility, collision checks and visual acceptance are pending. Verify CLIFF_LOCK01 before and after applying the patch. No saved color asset/promotion until user chooses a direction.
