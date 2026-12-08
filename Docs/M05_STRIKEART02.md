# M05 STRIKEART02 — compact flying wing

2026-12-08 | Master `dec59e86bb727393479d8060c311d954d49ebaee`. User requests a small B-2-inspired flying wing after reviewing the Gannet and rejects the exposed dorsal weapon. New independent candidate, not a literal B-2 reproduction or a balance change.

## Model

SB02_StrikeWing: continuous faceted airframe, 19.6u span, 13.2u length. Cranked trailing edge, thick center-body tapering into narrow outer wings, low blue canopy, blended twin engine shoulders, dark intakes and flattened rear exhausts. Blue-gray skin, restrained light leading-edge accents and orange tips. No tail fins or external payload. Existing JetChassis sockets include twin nozzles and a belly StrikeMount. Closed belly panels are visual only; actual launch, payload animation and damage are not implemented. Existing separate strike-round art remains available for a later release sequence.

## Review

Apply patch, compile, leave Play Mode and save dirty scenes. Invoke `AirCombat.M05StrikeWingAuthoring.OpenOrCreate()`; generates native mesh/materials under `Art/Aircraft/SB02_StrikeWing`, prefab `Prefabs/Chassis/SB02_StrikeWing.prefab`, and `Scenes/Sandboxes/M05StrikeWingReview.unity`. F6 close/game scale, F7 rotate, F8 camera pitch, R reset. Compare against original Lynx visual at native scale. Existing Gannet assets, its art review, range lab and M05 are untouched. Commit generated assets and metas after review. Local Unity compilation and visual review pending. Next: after art approval install chassis in range lab and verify intercepts with existing STRIKE02 profile before implementing sortie.
