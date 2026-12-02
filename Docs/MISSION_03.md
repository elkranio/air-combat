# Mission03 — Sparrow Interception

M03-WAVE03 | 2026-12-02 | Based on master `0409dfa`. Existing editor-playable scene: `Assets/_Project/Scenes/Mission03_SparrowInterception.unity`. Open it directly; do not regenerate it. First timing pass, not final balance or mission rules.

## Current implementation

- `Mission03Flight` owns takeoff, flight, safety, retry, early-landing test, shared Lynx AC01 + regenerating AAM, no NURS. `Mission03PowerComplex` binds the three destructible power-site props. Additional friendly sites remain decorative in this preview.
- Wave 1: nine Sparrow (historical Moth runtime names), existing 1.15 s spawn interval, original NW scenic path and terminal dives. No interceptor trigger on wave completion.
- Wave 2: 12 Sparrow spawn together at 35 s on the sortie clock (starts at takeoff; airborne debug start begins at zero), independent of the first wave. WAVE02-fix01: four regular rows of three from NE, one shared cruise axis, 65-unit row pitch and existing 55-unit column pitch (waveSpacing). Columns follow the projected visual order of the three props; individual paths converge only in the final section, followed by existing terminal dives. WAVE03: two Wardens spawn with wave two and use the shared M02 moving ellipse around its nominal formation (85 lateral radius, 45 end clearance, 80 relative patrol speed). The orbit does not shrink or jump after drone losses; surviving escorts remain around the site after arrival. AC01/AAM targets, normal radar, kill statistics and retry cleanup. Exact timing and balance need Play Mode verification. HUD displays W1/W2 kills, dive saves, impacts and live/queued actors, continuous sortie clock and both-waves resolution time. Combined target count is 21.
- Existing AAM cannot acquire a new lock once a Sparrow dives; previously launched missiles can still hit. SPARROW-FALL01/FALL01-fix01: killed drones leave live/radar/seeker lists immediately, flash at accepted damage and fall as cosmetic wrecks to the shared GroundSurface, with no additional damage. Same in MothAttack sandbox; ordinary cruise missile interception unchanged. R and combat shutdown clear pending wrecks.
- At 35 s the reused AE01 Overlord combat prefab spawns on an optional transit route from (1020, 900) to (720, -1090), XZ at Y78. Existing 18 HP and patrol speed ratio .35. Detection on camera or accepted damage starts escape toward the nearest operation edge: test charge 6 s, existing accelerating boost up to 2.5 s, 100-unit edge reserve. It may leave normally if ignored. It is an AC01/AAM target. Only accepted damage (including a lethal first hit), not mere visibility/lock or completion of either wave, starts the interceptor pair once. Inspector exposes Overlord entry/exit/charge. Reuse M01 behavior and FX; its existing racetrack and escape tuning are retained.
- Interceptor pair: existing IN02 preview logic, wingman delay 2 s, offset 120, NE entry (1320, 1000), initial diagonal heading 225 degrees. Shared AAM settings unchanged. No integrated enemy-airfield departure/return/rearm loop yet. No anti-lure rules yet; friendly sites are not operational SAMs in M03.
- Shared boundary HUD, 250/100-unit thresholds. R resets all actors, timing and statistics; Tab pauses. Landing remains early-landing test only; STAT02 card includes both waves, Overlord and pair outcomes, AC01/AAM effectiveness, time and damage. No production victory or failure policy yet.

## Next passes

1. Playtest M03-WAVE02: first-wave timing, 35 s second wave/Overlord arrival, time available to intercept, actual overlap of priorities. Test ignore/see-only/attack Overlord (first hit or lethal hit), escape, diagonal pair and counters. Check R before/after 35 s, during escape/response and early landing. Regression-test M01 Overlord patrol/escape and restart after shared binding change.
2. Tune counts, timing, spacing, charge and flight paths from observed play. Verify the Warden orbit, fire pressure and M02 escort regression. Primary defense success criteria and optional task completion policy still open.
3. Integrate the accepted airfield operations sandbox for visible departure, paired launch, return and damaged recovery. Decide whether dragging interceptors toward friendly AA is acceptable once those sites are operational; do not add special AI constraints in this pass. No infinite replacements. Finish objectives and normal RTB/landing, radio and result policy through shared campaign systems.

## Interceptor archetype

Heavy fast long-dart silhouette, less maneuverable than Lynx; not a weaker Tiger dogfighter. Two staggered AAM, readable breakaway counterattack window, fast RTB. Player must be able to evade and then attack. Shared loadout/projectile assets. Finite enemy sortie ammunition vs regenerating player ammunition is intentional arcade asymmetry.

Related: [IN02 trial](IN_02_INTERCEPTOR_PASS.md), [Operations Sandbox](OPS01_OPERATIONS_SANDBOX.md), [Power complex](M03_POWER_COMPLEX.md).
