# WRECK01 — localized interceptor wreck and stylized fire

2026-12-09 | Based on master `bd73c14fbeed5cc2e6def6a408aa337aa01586f3`. RADAR01 is visually accepted; preserve the locked grade and original review scene. This is a decorative destruction-art study, not a damage/gameplay system.

## Install and review

Stop Play Mode, resolve unsaved changes, apply patch and compile. Invoke `AirCombat.Phase01WreckAuthoring.Install()` using the existing Unity CLI (`unity command --project-path "E:/Unity/air-combat" script eval --code 'AirCombat.Phase01WreckAuthoring.Install();'`) or Air Combat > Authoring > Phase 01 > Install interceptor wreck (WRECK01).

The installer opens `Phase01_Airfield_Locked.unity`, verifies the active `Interceptor 02` under the flightline root and its persistent source mesh/materials, creates the wreck and VFX assets, places the wreck at the exact original transform and deactivates only that original instance. It refuses to overwrite existing outputs. It does not modify the source interceptor prefab, radar, Working scene, URP, postprocess or campaign missions. A failed install attempts cleanup without saving the unsuccessful edit; inspect the console before retrying. For A/B, disable the wreck and enable Interceptor 02 (explicitly restore before saving if only reviewing).

## Model and effect

- Retain the actual approved parked-interceptor mesh and all original material slots; clip the outer port wing, lower and rotate the detached geometry onto the apron. Locally subdivide the original triangles to carve an irregular upper-skin cavity and color the heat/char region without painting the whole airplane black. Add recessed dark interior, torn rim and nine angular debris shards.
- Three irregular concentric polygon bands form the local scorch stain above the known review apron surface. The hardcoded local ground height is valid for this parked aircraft/root scale; adjust when reusing the complete wreck elsewhere.
- Five opaque tapered mesh flames use orange/amber/core emissive bands, independent flicker and lean. Eleven pre-authored lumpy faceted smoke puffs rise, expand, rotate, drift and shrink near the end of their 5.2-second lifetime. Three shared opaque smoke materials progress from charcoal through slate to ash; no billboards, alpha sprites, runtime spawning or material instantiation. VFX cast no shadows in this initial study. Existing bloom remains off. The effect prefab has a local origin at the fire source and is independently reusable; no automatic damage hooks.
- `Assets/_Project/Art/AirfieldWreck/`: five persistent meshes and twelve new effect/damage materials derived from the approved URP Lit jet material.
- `Assets/_Project/Prefabs/AirfieldInterceptorWreck.prefab` and `Assets/_Project/Prefabs/StylizedWreckFire.prefab`: full wreck and separate nested VFX prefab.

## Acceptance pending

Compile and install in the existing Unity editor; inspect Console, then review the scene at existing camera/grade and at several moments in Play Mode. Aircraft silhouette and localized damage should remain recognizable, the detached wing should rest on the ground, scorch must not z-fight or cover the neighboring bay, fire and smoke should read as authored low-poly shapes rather than a bonfire or a pile of spheres. Adjust geometry, opacity-free smoke cadence/shape, scale, drift or palette after review if needed. No Unity execution or actual render is asserted by the patch. Commit generated assets and metas only after green review. Performance and actual combat reuse remain future checks.
