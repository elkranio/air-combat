# M05 STRIKEART02 — compact flying wing

2026-12-08 | Master `dec59e86bb727393479d8060c311d954d49ebaee`. User requests a small B-2-inspired flying wing after reviewing the Gannet and rejects the exposed dorsal weapon. New independent candidate, not a literal B-2 reproduction or a balance change.

## Model

SB02_StrikeWing: continuous faceted airframe, 19.6u span, 13.2u length. Cranked trailing edge, thick center-body tapering into narrow outer wings, low blue canopy, blended twin engine shoulders, dark intakes and flattened rear exhausts. Blue-gray skin, restrained light leading-edge accents and orange tips. No tail fins or external payload. Existing JetChassis sockets include twin nozzles and a belly StrikeMount. Closed belly panels are visual only; actual launch, payload animation and damage are not implemented. Existing separate strike-round art remains available for a later release sequence.

## Review

Apply patch, compile, leave Play Mode and save dirty scenes. Invoke `AirCombat.M05StrikeWingAuthoring.OpenOrCreate()`; generates native mesh/materials under `Art/Aircraft/SB02_StrikeWing`, prefab `Prefabs/Chassis/SB02_StrikeWing.prefab`, and `Scenes/Sandboxes/M05StrikeWingReview.unity`. F6 close/game scale, F7 rotate, F8 camera pitch, R reset. Compare against original Lynx visual at native scale. Existing Gannet assets, its art review, range lab and M05 are untouched. Commit generated assets and metas after review. Local Unity compilation and visual review pending. Next: after art approval install chassis in range lab and verify intercepts with existing STRIKE02 profile before implementing sortie.

## STRIKEART03 — integrated engines / final good-enough pass

2026-12-08 | Master `cbae02d3b6b2ed7d143f9d29dc025e26ac926a80`. User accepts the general flying-wing direction and requests one more pass: bury the visible dorsal engine pods, leave only the rear outlets, tidy the airframe. Remove full dorsal nacelle and inlet meshes, retain twin low-profile exhausts at the existing sockets. Soften the trailing-edge notch and thickness transitions, remove the broad dark upper trailing band, narrow the light leading-edge strips and lower/widen the canopy. Keep 19.6u span, 13.2u length, paint assets, hidden payload and all hardpoints. No combat tuning changes.

Apply/check patch and compile; in clean Edit Mode invoke `AirCombat.M05StrikeWingAuthoring.RebuildAirframe()`. It opens the existing review and updates only the native `StrikeWing_Airframe.asset` geometry in place, preserving GUID, prefab, materials and scene. Commit the updated mesh asset with the patch. F6/F7/F8/R unchanged. Review top and oblique views, exhaust alignment and canopy; if good enough, proceed to range-lab substitution and actual sortie. Unity compile and visual validation pending locally.

## STRIKEART04 — swept W-wing redesign

2026-12-08 | Master `e225963a75f56c7893bd27b36f2fd9bf22737742`. STRIKEART03 visual review rejected: the broad rounded rear silhouette read as a cape. Redesign the planform, not just the finish: 23.6u span, 12.73u overall length, sharper outer tips, recessed center trailing edge and pronounced paired W notches, smaller low canopy, two rectangular dark aft exhaust mouths with surface-integrated ramps. Keep faction materials, closed belly payload and the existing nozzle/release sockets. No changes to the hitbox, flight or DC11 AA tuning; the new visual has not yet been fitted to STRIKE02. Apply/check and compile, then call `AirCombat.M05StrikeWingAuthoring.RebuildAirframe()` in clean Edit Mode. Existing native mesh GUID, prefab, and review scene are retained. Save/commit the rebuilt mesh asset. F6/F7/F8/R unchanged. User accepted this visual pass as Good Enough on 2026-12-08; substantial polish deferred. Next [STRIKEBOMB01](M05_STRIKEBOMB01.md).
