# M05 CARRIERAA01 — isolated carrier AA range lab

2026-12-08 | Master baseline `efaea4cb71882d2804ea4fadd2e747b6f98d4cb9` (BOMB04 green). User wants to review the bomb cross and carrier AA together, with a short approach to the coverage boundary. No M05 gameplay, saved mission scene, carrier prefab, Moray tuning, existing launcher/missile or M01–M04 changes.

## Install / review

Apply/check patch, compile, save dirty scenes and exit Play Mode; call `AirCombat.M05CarrierAaSandboxAuthoring.OpenOrCreate()` in Edit Mode. It creates `Assets/_Project/Scenes/Sandboxes/M05CarrierAASandbox.unity` and its `M05CarrierAASandbox_Map.asset` once, or opens the existing saved scene on later calls. Commit both generated assets and metas after local review. Play: WASD, LMB Gauss, RMB BOMB04, Tab map, R retry. Normal damage, no invulnerability. The carrier is at the origin facing +Z; Lynx starts (0,78,-700), heading +Z, about 195.96u outside the nearest 430u circle (about 2.8s at 70u/s on the straight approach). The 2000u square map is a local review chart, not a flight boundary. No extra enemy aircraft or Moray.

## Game rules

- Four real A2 `DefenseModule_01..04` visuals at their existing placements. Sandbox adds ground damage receivers and mesh-bounds hitboxes at runtime, 3 HP each (one 3-damage BOMB03/04 hit). Destroyed module disappears and its contact/range ring is removed. R restores all four. Damaged/wreck art deferred. The static prefab has no independently articulated launcher barrels; current acquisition cue is a flashing orange ring above the selected `DefenseVisual` socket plus shared SAM warning beeps.
- One controller chooses the next live in-range slot in cyclic order 01–02–03–04. Skips unavailable/destroyed slots; canceled acquisition does not fire. First lock takes 2s, then next lock can run during the common 3s shot interval. Actual launches are at least 3s apart (frame quantization or a lost lock can delay them); survivors keep that cadence down to one slot. Existing Picket missile prefab, same projectile tuning and finite correction, launched from actual slot socket with its own initial game aim pose (not Picket's rail mesh or movement). Shots remain independent after their source is destroyed. No extra carrier attack behavior.
- Real BOMB04 triangle surface prediction and impact reused from current master; hitboxes are approximate bounds, so a target hit can precede the visual mesh surface slightly. The sea plane, actual A2 hull chart, live four coverage circles and player marker use the standard Tab map and radar. Tab pauses the encounter clock, projectiles and flight via shared pause. R resets all actors, projectiles, cue, clock, weapons and HP. Console gives launch times and slot IDs.

## Local acceptance

1. Start straight and turn before entering coverage. Open Tab and verify four separate 430u rings/numbered contacts, actual carrier footprint and player heading. Close Tab and approach from another angle. Check first warning/lock and subsequent slots, with no simultaneous shots. Observe actual intervals in Console.
2. Dodge and make bomb passes; check BOMB04 cross over water, deck, lift and modules, straight-flight impact, one-bomb destruction and disappearing map/radar contact. Destroy one, then three, then all four; the last surviving slot must still fire approximately every 3s when continuously in range. Already launched rounds are not removed by destroying a module.
3. Tab during acquisition and in-flight rounds; retry during lock, after damage, after defeat and after all modules down. Check no duplicate actors, orphan missiles or stale cue. Review the initial angle/launch presentation, pacing and hitbox/marker discrepancies before integrating into M05. No Unity compile or Play Mode performed by patch author; scope and API call sites checked against baseline, not a runtime guarantee.

Next CARRIERAA02: tune after this manual pass (including BOMB04 if needed). Then STRIKE01/02 model and review two friendly aircraft and their scripted sortie, MORAY08 targeting, FINALE01 integration and balance. No extra Moray. Existing M05 and earlier missions remain untouched.
