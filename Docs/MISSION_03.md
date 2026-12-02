# Mission03 — Sparrow Interception

Reviewed 2026-12-02 against master `015f4a11`. Existing editor-playable scene: `Assets/_Project/Scenes/Mission03_SparrowInterception.unity`. Do not regenerate it. Separate current implementation from the agreed redesign below.

## Current implementation

- `Mission03Flight` owns takeoff, flight, safety, retry, early-landing test, shared Lynx AC01 + regenerating AAM, no NURS. `Mission03PowerComplex` binds the destructible power-site props. Additional friendly sites are decorative in this preview.
- `Mission03WavePreview` is one scripted wave: nine actors (historical Moth names in runtime), 1.15 s spawn interval, authored path and terminal dive to power-site targets. Existing AAM cannot acquire a new lock once the actor dives; previously launched missiles can still hit. HUD reports down, dive saves, impacts and live/queued actors. Not yet the final primary objective manager. SPARROW-FALL01: downed drones leave the live/radar/seeker lists immediately and fall as cosmetic wrecks; the old burst is played at sampled ground contact, with no additional damage. FALL01-fix01 reuses the scene-bound GroundSurface (including M03's mesh), with substeps and 2.5-unit visual clearance; accepted hits emit the existing short flash/sparks immediately, before the separate crash burst. Same in MothAttack sandbox; ordinary cruise missile interception is unchanged. R and combat shutdown clear pending wrecks. Visual polish deferred; Play Mode verification pending.
- Current interceptor logic starts `InterceptorPairTrial` after `wave.AllDown`; wingman delay 2 s, offset 120, authored entry (950, 750). The pair uses shared interceptor AAM settings. This is the old trigger, not the intended optional engagement. No integrated airfield departure/return/rearm loop in this controller.
- Boundary warnings are shared through `CombatHud` (BOUNDARY01); 250/100-unit caution/critical thresholds. R resets encounter, Tab pauses, W starts takeoff with normal debug flags. Landing uses the existing early-landing cheat for testing; STAT02 displays the shared LANDING TEST COMPLETE card with AC01 burst/AAM individual missile effectiveness, elapsed time, damage and current preview-wave/interceptor progress. Final success and optional objective policy remain unimplemented.

## Agreed redesign — not implemented yet

Primary: defend the power station from two Sparrow waves. Wave one unescorted; wave two likely escorted by Wardens, reusing M02's defensive drone archetype. Counts, spawn timing, route length, protection criteria and Warden count require playtesting. Keep the introduction to air combat approachable.

Optional: a separate airborne Dominion target, e.g. a reconnaissance aircraft. The player chooses whether to attack it to provoke a response from the enemy airfield. Only that optional interaction should trigger the interceptor scramble; interceptors must no longer attack the player merely for completing the primary wave. Destroying the resulting interceptors is optional. Primary urgency comes from the Sparrow threat to the power station, not an arbitrary restriction on when the player may try the optional objective. First hit vs destruction trigger, exact target identity and whether to allow an attempt after both waves are resolved remain open; the latter is preferred for early-mission fairness.

Use the existing airfield operations sandbox as the basis for visible departure, paired launch, return and damaged recovery. Interceptors should not be freely farmable by dragging them to friendly AA; choose game-specific rules during integration. No infinite replacement of killed interceptors. Do not introduce invulnerability or guaranteed extra sorties without a gameplay reason.

## Interceptor archetype

Heavy fast long-dart silhouette, less maneuverable than Lynx; not a weaker Tiger dogfighter. Two staggered AAM, readable breakaway counterattack window, fast RTB. Player must be able to evade and then attack. Use shared loadout/projectile assets; verify current prefab and Inspector values instead of copying historical IN02 tuning. Finite enemy sortie ammunition vs regenerating player ammunition is intentional arcade asymmetry.

## Next passes

1. Implement/tune two Sparrow waves and Warden escort, preserving existing power-site damage feedback and shared safety.
2. Replace the old completion-driven pair trigger with a distinct optional target and integrate airfield operations. Verify primary-only flight never triggers the pair.
3. Test primary-only vs full optional attempts, missed targets, damage, evasion/counterattack, R and landing. Finish mission objectives and radio/results later through shared campaign systems.

Related: [IN02 trial](IN_02_INTERCEPTOR_PASS.md), [Operations Sandbox](OPS01_OPERATIONS_SANDBOX.md), [Power complex](M03_POWER_COMPLEX.md).
