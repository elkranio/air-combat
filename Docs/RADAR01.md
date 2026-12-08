# RADAR01 — animated airfield surveillance radar

2026-12-09 | Based on master `7ca84080dd49fcc1185220920196238980dfc595`. VISUAL_LOCK01 screenshot comparison accepted. First decorative dynamic object for the locked Phase 01 airfield; visual quality must match the existing reference, not a prototype placeholder.

## Model

- Chamfered concrete hardstand, tapered faceted pedestal, structural supports, service hatch, ladder, motor housing, equipment cabinet, vents and small safety accents.
- Wide shallow-curved open antenna with segmented framing, five horizontal slats, rear structural bracing, feed housing and supports. Modelled as actual solid geometry, not a textured plane. Width about 16 units, total height about 17 units, lower than the existing ~23-unit control tower.
- Two persistent flat-shaded meshes, using the existing Phase01VisualLock material assets directly. No new palette, shader, light, post effect, collider or runtime mesh generation. Only the antenna assembly rotates about local Y, seven seconds per revolution; decorative movement only.
- Installer places the prefab at airfield-local x=65, z=59, behind the tower-side apron between operations and tower, sampling the actual locked ground height. Initial site, proportions and sweep speed are art-review proposals, not final approvals.

## Install and review

Stop Play Mode, explicitly resolve any dirty scene, apply the patch and compile. Run `AirCombat.Phase01RadarAuthoring.Install()` (Air Combat > Authoring > Phase 01 > Install airfield radar (RADAR01)). It opens the saved Locked scene if needed, authors the assets and prefab, places one instance, and saves the existing scene. It refuses to overwrite an existing radar or generated output. Working scene, URP, mission scenes, build list and locked palette assets remain untouched.

Outputs: `Assets/_Project/Art/AirfieldRadar/Radar_Pedestal.asset`, `Radar_Antenna.asset`, and `Assets/_Project/Prefabs/AirfieldRadar.prefab` plus their metas. Scene instance `R01  Airfield surveillance radar` under `03  Hangars and flight operations`. Commit generated assets and metas with the saved scene after visual approval. Check Console and Play Mode, particularly the antenna in multiple rotation angles and shadowing. Check for any footprint overlaps or terrain clipping, and evaluate scale and readability at fixed game-camera distance. No Unity compile or visual validation is asserted before local review.

Next: destroyed parked aircraft with localized damage, scorch, low-poly flames and volumetric stylized smoke. Do not start it as part of this patch.
