# M01 RIDGE_LAYOUT_PLAN01 — coordinate plan for review

Status: proposed, not installed or approved. Base `025acb9a3a3c7cc80a3088d6084806c2d1177c36`. This is a layout-only artifact, subordinate to `M01_RIDGE_LAYOUT_CORRECT01.md`. No scene, native asset, generator, material, map, or production settings changed.

[Three-way layout overlay](M01_RIDGE_LAYOUT_PLAN01.svg) · [machine-readable plan](M01_RIDGE_LAYOUT_PLAN01.json).

## Evidence

- Original saved `Mission01_FirstSortie.unity` references `Mission01_FirstSortie_74e73c68.asset`, 273 baked obstacles, 3996 Y78 fill triangles. The full southern massif is filled. The six separate CL06 groups are present and active.
- Saved `M01MountainAuthoringSandbox.unity` references its own `M01MountainAuthoringSandbox_f5b06ad1.asset`, 15 baked obstacles and 3666 Y78 fill triangles. CHUNK02G3 and 04–17 are active. The old CL06 parent and Southern massif extension are inactive; this also hides R1–R6, although their own activeSelf values remain true.
- Overlay uses scanline intervals from the two saved `terrainFill` arrays, sampled every 40 world units; this is a visualization of the saved map snapshots, not a new bake or exact vector extraction. Gray background in the proposed panel shows the old footprint for comparison; it is not proposed fill. More prominent isolated gray samples are an approximate visual reference, not a per-object attribution.
- SAM markers/radii from the saved scene prefab overrides and tactical map; Watcher markers are patrol centers (not instantaneous positions); runway marker and heading from original baked map. No actor moved.

## Proposed arrangement

Use all 26 original stations from `Mission01MountainLayoutAuthoring.Stations`, with core endpoints interpolated by cumulative XZ arc length. Total core length ~6066 units: seven ~407u west cores, one ~419u dedicated northern turn, seven ~400u east cores. The turn runs through (640,1240) rather than straight across its start/end chord. IDs W01–W07, N01, E01–E07 are new layout IDs, not native asset identities. Both southern tips terminate at Z=-1620; operation boundary Z=-1400. No continuation north of the apex.

Each shared core endpoint is a proposed join station. Nominal 65u shared collar, 32.5u on either side along the path; each chunk must actually cover its core and overlap at Y78, with terminal taper beyond the boundary. Envelope on overlay is derived from historic proxy ring cross sections at Y78; it is not approved final footprint, width or collision geometry. Preserve historical route and fit width to clearances. Use curved arc-local frames, validate turn and avoid folded cross sections; do not generate with the former global +Z progression or simply connect apex chunk endpoints with a straight chord.

Existing G3/04 and remaining exports are read-only art donors. Donor suggestions in JSON are optional, not precomputed transforms. South chunks already drift from historical centerline; exact reuse in place is not guaranteed. Derive new assets rather than overwrite accepted mesh/UV/Blender sources. Preserve fixed-camera faceting and E atlas 12% noise. Re-sample real F rim at new placement. Never relax the established topology or collision checks.

## Before installing final art

1. Review the full proposed map and approve the two-leg layout. Preserve base commit as recovery checkpoint.
2. Compare candidate Y78 footprint against actual retained original obstacles, SAM coverage and runway/patrol geometry. Decide whether to selectively restore R1–R6 in the sandbox; do not reactivate the whole CL06 root with its massif/plateau. The original filled central massif is not proposed.
3. Implement a separate path-driven Blender pass, preserve sources, and validate both south crossings, continuous barrier, turn, clear interior and north passage. Use actual union and real F height. Check route connectedness including terrain/bounds and the actual flight envelope; SAM coverage is a planning layer, not a collision surface. Test return and optional route. Check the WALL08J lock before/after terrain changes.
4. Install only in clean saved mountain sandbox and rebake only its own map. Review Tab and actual no-clip-OFF flight. Do not promote PROD05 or begin seam/props until accepted.

No local Unity, Blender run, full route proof, exact final width, or art acceptance is claimed by this plan.
