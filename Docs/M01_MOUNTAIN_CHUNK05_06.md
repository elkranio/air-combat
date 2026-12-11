# M01 CHUNK05/06 — southern ridge completion

User accepted G3 and CHUNK04 as working art; do not modify their native meshes, Blender files or original production M01. Extend the same western ridge toward negative Z, no further intermediate polish. CHUNK04 lower end is intentionally covered by the next chunk. The southern flight limit is Z=-1400 (verify actual Mission01LaunchSequence.OperationBounds); F ground extends to Z=-2000. New authored footprints end at Z=-1440 and Z=-1810; the terminal high spine must remain blocked at and beyond the flight boundary, including sampled cross-sections at -1480, -1560, -1620. The final taper is outside the operation rectangle. The 410u margin is a composition choice, not a proof of camera coverage at arbitrary aspect ratio or modified camera settings.

## Run once

Exit Play Mode; open the clean saved mountain sandbox with the accepted pair active. From the repo root:

```bash
unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainSouthAuthoring.Prepare();' && bash Tools/Blender/M01_MOUNTAIN_CHUNK05_06/run.sh --render && unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainSouthAuthoring.Install();'
```

Prepare exports the actual F triangles around the continuation and checks the actual operation limit. Blender appends two distinct solids to the existing CHUNK04 scene, using the previous solid's sampled southern flank as a join. It reuses the E face atlas (no new textures), broad faceted crowns, whole-face rock/snow regions and original lighting. Two separate mesh JSON files and one editable four-chunk `.blend` plus join/boundary/overview renders under `Resources/Blender/M01_MOUNTAIN_CHUNK05_06/`. No overwrites of accepted sources. If Blender finishes, retry only Install.

Install validates actual CHUNK04 native positions/UV/index order, predecessor mesh hashes, texture hashes, actual F rim burial, closed solids, each separate Y78 section and shared blocked probes, then the exact four-solid union and sandbox map count. Failures before save restore the saved scene and map and delete only newly created mesh assets. F5/F6/F7 now control all four renderers together, default 12%. Previous pair/single authoring commands are not valid on the expanded workbench. No changes to flight limits, camera, original mission, or shared terrain. No production promotion or second independent separator in this atom.

## Review

Four synthetic ground checks (flat -12, 10, 36 and rolling ground) passed: 1716–1980 upper faces for 05 and 2024–2156 for 06; nine common blocked probes at each join, terminal transects through Z=-1620; input geometry unchanged. Real F sampling and Unity exact union, material/shadow continuity, visible seam and ending under actual camera, route closure and performance are local verification tasks. Probe checks sample the ridge; do not claim exhaustive proof of continuous blockade without the flight/map review. Review both accessible sides approaching the southern operation line, including maximum lead and turning, check that no map void or artificial endpoint is visible. Final integration polish after the rest of the ridge composition is accepted.
