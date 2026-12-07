# Mission03 — Sparrow Interception

M03-SPEED01 | 2026-12-02 | Based on master `e285aff`. Existing editor-playable scene: `Assets/_Project/Scenes/Missions/Mission03_SparrowInterception.unity`. Open it directly; do not regenerate it. Base gameplay accepted after user flight; final objectives, scenery, airfield and polish are unfinished.

## Current implementation

M03-SPEED01: both Sparrow waves cruise at 90% of the shared prefab route speed (55 -> 49.5 units/s); the nominal Warden formation center uses the same speed. Spawn timing (35 s for wave two and Overlord), formation spacing, Warden relative patrol speed, terminal dives and sandbox behavior are unchanged. Cruise travel time increases by approximately 11.1%. User flight confirmed comfortable timing and appropriately mild two-Warden pressure. Keep this baseline for now.

- `Mission03Flight` owns takeoff, flight, safety, retry, early-landing test, shared Lynx AC01 + regenerating AAM, no NURS. `Mission03PowerComplex` binds the three destructible power-site props. Additional friendly sites remain decorative in this preview.
- Wave 1: nine Sparrow (historical Moth runtime names), existing 1.15 s spawn interval, original NW scenic path and terminal dives. No interceptor trigger on wave completion.
- Wave 2: 12 Sparrow spawn together at 35 s on the sortie clock (starts at takeoff; airborne debug start begins at zero), independent of the first wave. WAVE02-fix01: four regular rows of three from NE, one shared cruise axis, 65-unit row pitch and existing 55-unit column pitch (waveSpacing). Columns follow the projected visual order of the three props; individual paths converge only in the final section, followed by existing terminal dives. WAVE03: two Wardens spawn with wave two and use the shared M02 moving ellipse around its nominal formation (85 lateral radius, 45 end clearance, 80 relative patrol speed). The orbit does not shrink or jump after drone losses; surviving escorts remain around the site after arrival. AC01/AAM targets, normal radar, kill statistics and retry cleanup. Current pressure/timing accepted provisionally. HUD displays W1/W2 kills, dive saves, impacts and live/queued actors, continuous sortie clock and both-waves resolution time. Combined target count is 21.
- Existing AAM cannot acquire a new lock once a Sparrow dives; previously launched missiles can still hit. SPARROW-FALL01/FALL01-fix01: killed drones leave live/radar/seeker lists immediately, flash at accepted damage and fall as cosmetic wrecks to the shared GroundSurface, with no additional damage. Same in MothAttack sandbox; ordinary cruise missile interception unchanged. R and combat shutdown clear pending wrecks.
- At 35 s the reused AE01 Overlord combat prefab spawns on an optional transit route from (1020, 900) to (720, -1090), XZ at Y78. Existing 18 HP and patrol speed ratio .35. Detection on camera or accepted damage starts escape toward the nearest operation edge: test charge 6 s, existing accelerating boost up to 2.5 s, 100-unit edge reserve. It may leave normally if ignored. It is an AC01/AAM target. Only accepted damage (including a lethal first hit), not mere visibility/lock or completion of either wave, starts the interceptor pair once. Inspector exposes Overlord entry/exit/charge. Reuse M01 behavior and FX; its existing racetrack and escape tuning are retained.
- Interceptor pair: existing IN02 preview logic, wingman delay 2 s, offset 120, NE entry (1320, 1000), initial diagonal heading 225 degrees. Shared AAM settings unchanged. No integrated enemy-airfield departure/return/rearm loop yet. No anti-lure rules yet; friendly sites are not operational SAMs in M03.
- Shared boundary HUD, 250/100-unit thresholds. R resets all actors, timing and statistics; Tab pauses. Landing remains early-landing test only; STAT02 card includes both waves, Overlord and pair outcomes, AC01/AAM effectiveness, time and damage. No production victory or failure policy yet.

## Accepted playtest and remaining work

- SPEED01 sortie felt comfortable. Both interceptors were destroyed; Overlord escaped with 1 HP because the player switched priorities too soon. This is the intended optional trade-off. Different interceptor breakaway directions are acceptable for an optional challenge. Do not force identical easy attack windows or inflate Sparrow HP/difficulty to manufacture variety.
- Keep two waves and two Wardens. Sparrow interception risks feeling repetitive because the targets are passive and the current green ground is a placeholder. Improve terrain, scenery, sound (including Sparrow flight buzz), hit feedback, smoke and crash explosions before judging whether a redesign is necessary. Preserve the accepted mechanics until the next polish test.
- Overlord remains a functional placeholder for the optional target. Consider a distinct reconnaissance aircraft and silhouette later so M01's Overlord retains its identity. No replacement selected.
- Integrate the accepted airfield operations sandbox for visible departure, paired launch, return and damaged recovery; build the enemy airfield and its visual AA sites. Decide friendly-AA interaction only once those sites are operational. No special anti-lure rule or infinite replacements yet.
- Finish primary defense/optional criteria, normal RTB/landing and results through the shared campaign systems. Keep retry and cleanup correct; regress M01 Overlord and M02 Warden after shared changes. Fast airborne retry is a separate proposed campaign QoL pass.

M03 gameplay is parked. Next active experiment: [JDAM01 and M04](NEXT_GAMEPLAY.md).

## Interceptor archetype

Heavy fast long-dart silhouette, less maneuverable than Lynx; not a weaker Tiger dogfighter. Two staggered AAM, readable breakaway counterattack window, fast RTB. Player must be able to evade and then attack. Shared loadout/projectile assets. Finite enemy sortie ammunition vs regenerating player ammunition is intentional arcade asymmetry.

Related: [IN02 trial](IN_02_INTERCEPTOR_PASS.md), [Operations Sandbox](OPS01_OPERATIONS_SANDBOX.md), [Power complex](M03_POWER_COMPLEX.md).
