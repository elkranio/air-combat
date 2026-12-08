# M05 STRIKEBOMB01 — SB02 belly release and bridge wreck

2026-12-08 | Master f3e23dde31b8acc599771e46f7607a3ee024c4a0. STRIKEART04 accepted by user as Good Enough; substantial art polish deferred. Use SB02_StrikeWing, no external payload. Replace temporary Kestrel visuals in the existing range lab only. STRIKE02 speed, release line, separation, hitbox, HP and shared live AA remain unchanged.

## Install / review

`AirCombat.M05StrikeRangeAuthoring.InstallBombReview()` opens and migrates the existing `M05StrikeRangeSandbox` in Edit Mode. Save/commit the migrated scene; no M05 or shared prefab change. Play defaults to 3 (AA off); 1 farthest only, 2 all four, 3 off, R replay current mode. One bomb per living aircraft crossing the existing release marker; no prop carried visibly before release. Fixed 1.8s authored presentation from internal StrikeMount to the existing bridge marker, not player bomb physics or simulated guidance. Released props remain independent if the aircraft is subsequently downed. First impact changes only the island visual to a runtime upper-mesh wreck with existing crash/fire/smoke effects. Second impact is logged but does not replay destruction. Camera switches to the released prop/bridge, then holds bridge. R restores original mesh, materials, effects, aircraft, props and AA.

## Acceptance / next

- Mode 3: two releases, two impacts, one BRIDGE DESTROYED, one REDUNDANT IMPACT; bridge remains burning and deck/hull unchanged. R during flight and after impact restores intact bridge and both aircraft.
- Modes 1/2: verify actual STRIKE02 outcomes with SB02; both down before release => 0 drops, intact bridge. A release before death is retained. No interception result assumed.
- Next atom: full sandbox takeoff / timed outbound / turn / return; then mission-clock and bridge-state integration, one-shot/redundant hit and loss/return edge cases, existing Moray priority, pacing and checkpoint/map/polish. No new Moray. Mission success/failure after post-release loss remains provisional (see MORAY07).

User confirms the sandbox works (2026-12-08); further art polish deferred. The visual beat, bomb size, compressed upper wreck and framing remain provisional art choices. Before the full sortie, [CARRIERAA03](M05_CARRIERAA01.md#carrieraa03--fresh-lock-on-target-loss) explicitly reacquires a new eligible target on loss of the current lock, with zero progress carried over.
