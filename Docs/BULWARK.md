# Bulwark — exterior visual review

Standalone Trident stylized CIWS art prototype for the M05 cinematic. Working name, not a finalized unit ID. Five native mesh groups: Base, TurretYaw, SensorHead, GunPitch, BarrelCluster. Geometry is decorative exterior only. Palette reuses Sentinel materials without modifying them. Nominal base footprint 17 × 15 game units; scale and art pending user review.

- Open **Air Combat > Sandbox > Bulwark visual review**. Creates `BulwarkSandbox.unity` only if absent; otherwise opens the saved scene. Shared combat lighting, fixed 50° art camera.
- Play: F6 close/game (ortho 80), F7 rotate 45°, R reset. No weapons, physics, AI or mission code.
- `Air Combat > Sandbox > Rebuild Bulwark model` refreshes generated native meshes and `Prefabs/Environment/Bulwark.prefab` without regenerating the scene.
- Source: `python Tools/Art/build_bulwark.py` regenerates `Editor/BulwarkGeometry.json` without Blender dependencies. Commit generated Unity assets and scene after local visual acceptance.

BULWARK01 was imported and reviewed in Unity by the user.

## BULWARK02 — clean exterior refinement / REVIEW

The original footprint and five mesh names, parenting and pivots are unchanged. The foundation has a deeper-looking armored skirt, dark separation band, service panels and clearer markings. The upper shell has an integrated rear volume, taller pale sensor housing and contrasting face. Decorative roof accents strengthen the silhouette. 3,684 triangles, same Sentinel palette. Rebuild the existing prefab using **Rebuild Bulwark model**; open the saved review scene without regenerating it.

Next visual task after approval: damaged/suppressed exterior variant with smoke and fire presentation. BULWARK02 requires local Unity import and visual acceptance. No M05 edits.
