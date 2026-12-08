# M05 HANGAR01 — real A2 hangar preparation

2026-12-08 | Master baseline `58e04d661701d6646c5f294e62c98af61dc6b401`. User accepted LAUNCH01 and split second-wave integration into two atoms. The saved M05 carrier is **DC11_A2_NavalCarrierRefined** (prefab GUID `4e242b95cf232c04fa3784b4e2b99811`), not the older DC01 used by the timing sandbox. Prepare A2 only. No live wave, aircraft damage, carrier PVO, mission clock or encounter changes.

## Install / review

Apply/check patch and compile. Save current scenes, exit Play Mode, then invoke `AirCombat.M05CarrierHangarAuthoring.Install()` and `AirCombat.M05CarrierLaunchAuthoring.UseCurrentCarrier()`. The first loads the existing A2 prefab, bakes only its updated `Lift_Well` mesh and the new `HangarInterior` and `HangarCeiling` meshes, validates taxi envelopes, saves the same prefab, and leaves the other meshes, existing sockets, cinematic cell objects and mission scene intact. The second replaces only the old carrier in the saved LAUNCH01 sandbox, rebinds its references and preserves its other objects, timing and camera. It opens an existing A2 review without rewriting it; a fresh review uses A2. Commit the prefab, three affected native mesh assets/metas and updated sandbox scene after visual review. Normal future A2 bakes use the same modified source, not a second geometry implementation. DC01 and A/B comparison assets remain untouched.

## Layout

- Retain `GroupLift` at (0,22,0), `LiftLower` at (0,14,0) and six original A2 sockets X=-15.7/0/15.7, Z=-18/+18. Open the rear wall of the A2 shaft across X=-25.5..25.5, Y13.92..20.65; leave the lip, jambs, lower well, forward/side cladding and exterior unchanged. Remove only the aft decorative panels spanning that opening.
- `HangarInterior` mesh has a fixed floor at Y13.94, side/back liners and subtle lane marks. Floor ends at Z=-37.65, .05u behind the platform's outer rear edge. `HangarCeiling` underside at Y20.65 conceals the inside along with the solid aft deck; it stops behind the shaft. `HangarInterior/HangarSpawn_01..06` use X=-15.7/0/15.7, Y14, Z=-100/-70 in the same slot order as LAUNCH01. `HangarEntrance` marks the passage. Existing mesh-bottom seating convention retained; floor .06u below the seat is deliberate clearance. No colliders or aircraft in the carrier prefab.
- The existing LAUNCH01 cutaway automatically shows the real hangar interior and hides the ceiling/exterior only for review. Exterior camera shows normal shell occlusion. All sequence durations are unchanged; A2 socket coordinates slightly change derived transit times (group release 18.24s, first/last bomber airborne 20.14/21.34s, both clear marker at 25.48s with default settings). No mission integration.

## Verification

Offline: confirmed the saved M05 prefab GUID and A2 lift/socket source. Accepted Harrier art bounds 11.5u span, 5.5296u height and 13.4u length fit the new 51u-wide, 6.73u-high opening; outer lanes leave >4u lateral clearance, roof clearance >1u and fixed floor ends outside platform sweep. The installer checks all six actual role-mesh taxi bounds against the actual fixed A2 mesh triangles before saving. Local Unity compile, installation, full geometric check and visual review pending.

Play existing M05CarrierLaunchSandbox. Auto/Cutaway should show the real A2 interior; V to Deck/Wide to inspect normal occlusion. Verify hidden parking, empty lift lowering, clean six-plane taxi through the open rear wall, seating, lift clearance and sequential departure. R replay. Inspect the saved M05 carrier/first cinematic to confirm the deck, cells and opening still look correct. No runtime verification claimed by the patch author.

## Next atom (not implemented)

Integrate the accepted 4-fighter/2-bomber sequence into M05 starting at **35.0 seconds of existing checkpoint/combat age**. First wave and MORAY06 retained. Start actual live actors from hidden sockets, load/raise/launch, hand off the fighter group after formation and the two bombers individually. Preserve normal/debug start, Tab pause and R reset. Observe travel time and pressure before adjusting the 35s trigger. Then address player reaching the carrier early, bombing exposed parked/launching aircraft, destroyed slots not respawning or blocking formation/release/objectives, and the later carrier defense. Do not add a PVO workaround in HANGAR01.
