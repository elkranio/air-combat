# Bulwark — exterior visual review

Standalone Trident stylized CIWS art prototype for the M05 cinematic. Working name, not a finalized unit ID. Five native mesh groups: Base, TurretYaw, SensorHead, GunPitch, BarrelCluster. Geometry is decorative exterior only. Palette reuses Sentinel materials without modifying them. Nominal base footprint 17 × 15 game units; scale and art pending user review.

- Open **Air Combat > Sandbox > Art > Bulwark > Bulwark visual review**. Creates `BulwarkSandbox.unity` only if absent; otherwise opens the saved scene. Shared combat lighting, fixed 50° art camera.
- Play: F6 close/game (ortho 80), F7 rotate 45°, R reset. No weapons, physics, AI or mission code.
- `Air Combat > Authoring > Bulwark > Rebuild Bulwark model` refreshes generated native meshes and `Prefabs/Environment/Bulwark.prefab` without regenerating the scene.
- Source: `python Tools/Art/build_bulwark.py` regenerates `Editor/BulwarkGeometry.json` without Blender dependencies. Commit generated Unity assets and scene after local visual acceptance.

BULWARK01 was imported and reviewed in Unity by the user.

## BULWARK02 — clean exterior refinement / ACCEPTED (Good Enough)

The original footprint and five mesh names, parenting and pivots are unchanged. The foundation has a deeper-looking armored skirt, dark separation band, service panels and clearer markings. The upper shell has an integrated rear volume, taller pale sensor housing and contrasting face. Decorative roof accents strengthen the silhouette. 3,684 triangles, same Sentinel palette. Rebuild the existing prefab using **Rebuild Bulwark model**; open the saved review scene without regenerating it.

BULWARK02 accepted by the user after local Unity visual review. Further art polish deferred. No M05 edits.

## BULWARK03 — suppressed exterior / ACCEPTED (Good Enough)

Independent `Prefabs/Environment/BulwarkDamaged.prefab` generated from the accepted clean prefab meshes. Localized scorch materials, deformed exterior, slumped and twisted decorative groups, settled scrap and two looping cosmetic fire/smoke foci. No hitboxes, targeting, projectiles, damage or mission behavior. Clean meshes and Sentinel materials are not modified.

- **Air Combat > Sandbox > Art > Bulwark > Bulwark damaged review** creates a separate `BulwarkDamageSandbox.unity` only if absent; otherwise opens it. The original clean review scene is untouched.
- F6 game/close scale, F7 rotate both, F8 isolate wreck, V toggle fire/smoke, R reset.
- **Rebuild Bulwark damaged model** refreshes only damaged assets in `Art/Environment/Trident/BulwarkDamaged` and the damaged prefab. The accepted clean prefab must already exist.
- User reviewed the damaged installation in Unity and accepted it (Good Enough). Fire is recessed inside the model; raise it during future art polish. Clean and damaged variants remain separate. No M05 edits.
