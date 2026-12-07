# Bulwark — exterior visual review

Standalone Trident stylized CIWS art prototype for the M05 cinematic. Working name, not a finalized unit ID. Five native mesh groups: Base, TurretYaw, SensorHead, GunPitch, BarrelCluster. Geometry is decorative exterior only. Palette reuses Sentinel materials without modifying them. Nominal base footprint 17 × 15 game units; scale and art pending user review.

- Open **Air Combat > Sandbox > Bulwark visual review**. Creates `BulwarkSandbox.unity` only if absent; otherwise opens the saved scene. Shared combat lighting, fixed 50° art camera.
- Play: F6 close/game (ortho 80), F7 rotate 45°, R reset. No weapons, physics, AI or mission code.
- `Air Combat > Sandbox > Rebuild Bulwark model` refreshes generated native meshes and `Prefabs/Environment/Bulwark.prefab` without regenerating the scene.
- Source: `python Tools/Art/build_bulwark.py` regenerates `Editor/BulwarkGeometry.json` without Blender dependencies. Commit generated Unity assets and scene after local visual acceptance.

Unity compilation, import and visual review pending. No M05 edits.
