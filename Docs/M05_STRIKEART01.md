# M05 STRIKEART01 — friendly strike aircraft art review

2026-12-08 | Master baseline `74c16bc55f9650e789d8ae3e83052a3ce9b1c806`. User reports STRIKE02 farthest-only test passed. Supplied lead log: lab t=10.26s, -95.4u before release, 98.65s from runway. Keep the approved speed profile and carrier AA untouched.

## Art direction

Provisional SB01 Gannet: a heavy-looking but compact low-poly strike aircraft, wide cranked swept wings (20.8u span), long narrow two-seat nose (about 17u airframe length), split shoulder nacelles, outward-canted twin tails and a prominent centerline round in a dorsal bay. Blue-gray armor, ivory wing panels and orange recognition accents echo the friendly palette. Dark engine/intake faces and a low blue canopy provide high-contrast shapes at game scale. Large round is about 8.4u long, intentionally visible in the top-down camera. These are first-pass visual decisions, not final approved names or sizes.

The native airframe mesh, separate round mesh and material assets are created in `Assets/_Project/Art/Aircraft/SB01_Gannet/`. Prefabs: `Assets/_Project/Prefabs/Chassis/SB01_Gannet.prefab` and `Assets/_Project/Prefabs/Weapons/SB01_StrikeRound_Art.prefab`. Both are visual-only; no colliders, flight, weapons, damage, guidance, or mission behavior. The airframe has the existing `JetChassis` socket contract, including independent engine nozzles and `Hardpoints/StrikeMount`. The round is a separate prefab placed at the mount in the review scene; do not bake it into the airframe. Existing Kestrel remains in the range lab; the new model is not yet a production aircraft.

## Install / acceptance

Apply/check patch and compile. Save dirty scenes, exit Play Mode; call `AirCombat.M05StrikeArtAuthoring.OpenOrCreate()` in clean Edit Mode. The installer saves `M05StrikeArtReview.unity` with both the loaded Gannet and original Lynx visual reference at native scale. Existing scene and generated assets are not overwritten on repeat invocation. Commit generated assets and metas after local review.

Play: F6 close/game scale (80u orthographic), F7 rotate both models 45 degrees, F8 switch 50/90/20 degree view, M toggle the round, R reset. Check both silhouettes from actual flight angle, top and low angle, rocket clearance, wing/engine intersections and whether the orange/ivory accents read well. Meshes and scene are generated in Unity; no local Unity compile, render, or Play Mode check by patch author. Next after acceptance: install new art in strike range lab, verify maneuver plumes and unchanged intercept results, then actual sortie/release/bridge damage/return and Moray priority.
