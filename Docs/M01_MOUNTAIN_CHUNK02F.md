# M01 CHUNK02F — local rock refinement

2026-12-11. User prefers E modes 1/4 (whole-face regions) over independent polygon masks, accepts B's broader crown, and reviewed E clean face regions with 12% noise. Use that as the controlled working baseline. Reject A/C/D and E polygon/guarded contours as final material boundaries; no new mountain generator. F is an unapproved local geometry trial, not production placement.

## Run once

Exit Play Mode, save unrelated work, open the saved `M01MountainAuthoringSandbox` with CHUNK02B + E installed and CHUNK02 active. From the repository root in Git Bash:

```bash
bash Tools/Blender/M01_MOUNTAIN_CHUNK02F/run.sh --render && unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk02FAuthoring.Install();'
```

If Unity is still importing, retry only Install after imports finish. The builder reads the actual saved B `.blend` and B export, the accepted E continuous face UVs, the historical A masks (only as offline label guidance), and the existing E face atlas textures. It checks provenance, original vertex positions, face order and slots. Source assets are not overwritten. New editable source and preview: `Resources/Blender/M01_MOUNTAIN_CHUNK02F/`. No new textures.

## Controlled changes

- Conforming, shared-edge subdivision only around material borders and steep rock, on the upper surface strictly above Y78.01. Target long border edges >12u and steep rock edges >13u. Both adjacent triangles must be above the guard. Use 1/2/3-edge subdivision templates with consistent winding and shared midpoint IDs; no T-junctions. Choose the better diagonal for the 2-edge case. Original parent sequence and submesh slots are retained, and old vertex IDs are unchanged.
- Small coherent ribs and gullies with local Y displacement capped at 4.5u. Only rock-interior original vertices and eligible rock midpoints move. Grass/snow surfaces are not deformed; coplanar splitting may occur at adjacent edges. Original XZ coordinates, ground/rim, lower geometry, maximum altitude and overall bounds stay fixed. No global sculpt, smoothing, silhouette rebuild, random vertex jitter or snow-area expansion pass.
- Assign each new child an entire grass/rock/snow atlas tile; only split boundary faces may be reassigned from the adjacent parent labels using A coverage as an offline guide. Remove isolated refined labels when all neighbors agree. Unsplit face labels and UVs are copied exactly. No texture mask boundary is rendered. Existing E palette and continuous intra-material noise are reused without new PNGs or shader changes.
- Guarded triangles can retain some material teeth; address those separately if needed rather than silently changing the flight-altitude section. The 4.5u relief amplitude and split thresholds are authored test defaults, not user-approved final tuning.

## Review

Install creates only one derived mesh bank at `Assets/_Project/Art/Environment/M01MountainChunk02F/Chunk02F.asset`, binds the original scene object and keeps one radar obstacle. The existing E review component and assets remain serialized but the component is disabled during F review. A small dedicated F review chooses existing face atlas materials only. Default 12%; F5/F6/F7 select 0/6/12%. F4 is intentionally not used for geometry switching: projectile contact uses a cached 3D exterior. Compare shapes in clean saved Edit Mode:

```bash
unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk02FAuthoring.SelectBase();'
unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainChunk02FAuthoring.SelectRefined();'
```

Each selection saves only the workbench, checks exact Y78 edge/fill arrays and uses the same E face atlas at 12%. The existing map is not modified by the installer/selector; normal MissionAutoMap may update its fingerprint on entering Play because scene/dependency hashes changed. Check collision, radar, projectiles and retry locally. Original M01, WALL08J, accepted RIDGE and F banks untouched; full barrier still absent.

## Verification boundary

Offline four synthetic ground surfaces: constant -12, 10, 36 and a varying sinusoid. 2290–2872 top / 4242–4824 total faces, 284–532 original parents split, 42–118 original rock vertices changed, 49–81 refined child labels changed. 90th percentile length of upper material-boundary edges reduced from 21.1–31.0u to 11.5–12.0u. Closed oriented edge incidence, nondegenerate upward top, exact original XZ, protected float32 crossing triangles in original submesh order, unchanged bounds, UV range, source identity checked. These are synthetic data, not the actual scene counts. Python and shell syntax and patch applicability checked. Installer independently checks source corner order, manifest, atlas hashes, protected positions, bounds, closure, exact real Y78 arrays and map/source asset bytes before saving. Blender/Unity compilation, installation, real render, actual runtime contacts and profiling remain local checks. Run CLIFF_LOCK01 verification before/after terrain authoring.
