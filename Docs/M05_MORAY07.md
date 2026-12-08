# M05 MORAY07 — forward pursuit, exposed window and finale queue

2026-12-08 | Master baseline `8c9b53a3e1693108f14bb5b29d072b01d06dd76d`. User observes a Moray ahead of Lynx continuing submerged in a straight chase without surfacing. User requests two additional seconds above water. LAUNCH02 remains in place; no friendly strike actors or carrier PVO added in this atom.

## MORAY07

The existing hunt point is centered on the target's projected position at the authored 2.6s rise-to-launch beat. At 70u/s that position is 182u ahead. The old gate instead required current distance <=80u AND projected distance <=165u. The offset hunt point itself could lie far outside the current 80u radius, even with ample submerged speed. Align the gate with the hunt: projected distance <=80u, current distance >=45u, ready cooldown, room and target over water. The 80u commit is still clamped to the outer 165u setting; the projected gate does not require the target already inside the current outer circle. This allows surfacing ahead of a moving aircraft, not just alongside it. Keep the four fixed offsets, 1.75 speed ratio, 440 yaw, water and separation checks. No change to round steering or future target selection. This is a fictional arcade timing rule, not guaranteed attack success; sharp turns can still evade it. A blocked coastline or separation may still defer a commit.

`MorayCombatProfile.extraSurfaceSeconds = 2` is also serialized on `Moray.prefab`, copied into the per-attempt tuning, preserved by art rebakes and logged at Begin. Lids and launch timings remain unchanged; hold exposed with closed lids for the extra two seconds before diving. Vulnerable interval goes from 4.85s to 6.85s (rise ends 1.25s, dive starts 8.10s instead of 6.10s). Cooldown starts on dive as before. SUB10 uses zero extra surface time and its original current-distance gate. No scene or installer changes.

### Verification

Compile and launch existing Mission05_Airshow, Start After Atlas. Confirm MORAY06 log: hunt 122.5u/s, yaw 440deg/s, commit 80u, outer 165u, MORAY07 extra surface 2.0s. Test a long straight cruise with a Moray ahead; test pursuit while boosting and maneuvering, multiple neighbors, coast/land wait and R/Tab. Observe actual launches, not just surfacing. Bomb an exposed Moray during the added closed-cover hold. SUB10 should retain old timing. Recheck LAUNCH02 contact pacing; do not infer acceptance from the earlier compilation. No Unity compile or Play Mode performed by patch author.

## Friendly sortie — updated user direction

1. STRIKE01/02 range lab accepted farthest-only timing; STRIKEART04 SB02 flying-wing model accepted Good Enough. One internal bomb each, no exterior weapon. [STRIKE02](M05_STRIKE01.md) / [STRIKEART04](M05_STRIKEART02.md).
2. STRIKEBOMB01 accepted locally. [STRIKEBOMB01](M05_STRIKEBOMB01.md). User requests direct M05 integration rather than another standalone sortie lab.
3. STRIKE03: two friendly SB02 spawn over the airfield at checkpoint 110s, drop once, and return home. Bridge destruction is sufficient even with both aircraft lost; an intact bridge with both lost and no unresolved drops is failure. Success resolves when both aircraft return or are lost and the bridge is destroyed. Existing player/airfield failure remains. [STRIKE03](M05_STRIKE03.md).
4. MORAY08: every surviving Moray prioritizes a living friendly SB02 over the actual sea, including the return leg; position, velocity and health all belong to the same target. Released rounds retain their target. No extra Moray. [STRIKE03](M05_STRIKE03.md).
5. Local compile/Play, combined pacing, carrier AA integration and edge cases: early carrier approach, exposed deck damage, missing slots, return/retry and final lifecycle. Final narrative, checkpoint persistence, staged map and polish still separate.
