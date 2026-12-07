# Viper — arcade flyby sandbox

Viper V2 appearance accepted by the user. No new changes to its visual model in this atom.

Open CombatSandbox mode Viper (9), or Air Combat > Sandbox > Combat > Viper. Existing prefab/projectile and Kestrel AC01 + AAM; R retries. Viper stores and settings are independent of other weapons. Visual source: Tools/Blender/build_viper.py, Resources/Blender/Viper.blend and Assets/_Project/Editor/ViperGeometry.json. V2 shape accepted; preserve existing prefab/material GUIDs. No campaign integration.

- Head-on start: player (0, Y78, -300), Viper (0, Y78, +300), then repeat passes until destroyed or player defeated. R resets health, stores, effects, and live rockets. Keep Y78 during the initial test; the existing altitude comparison hotkeys remain available.
- Rocket 175 units/s, 2.7 s lifetime, 2 damage each; straight after release. Dedicated visuals and swept player-hitbox tests; already launched rockets survive Viper destruction. No shared weapon parameter changes. Wreck and radar reuse existing infrastructure.
- Inspect HUD phase, speed, HP, stores, passes, salvos and live count. Test straight approach, early evasive turn, boost, attack during slowdown, kill before/after release, repeated passes, edge recovery, R and defeat cleanup. Check ordinary dogfight/IN02 afterward.

User playtest accepted VIPER05 behavior and VIPER06 readability provisionally; individual threat deliberately modest. Final VFX polish parked.

## Current attack loop

Two sequential shots per attack, at least 0.50 s apart; alternate inner/outer stores. Wide approach, breakaway and reposition; pursuit may trigger the telegraphed counterturn. Limited arcade steering and abort conditions. Existing settings/Inspector values remain authoritative. Already-launched rounds remain independent of the aircraft. No other weapon tuning changes.

## VIPER05 — warning and shared attack recovery (gameplay accepted for now)

User playtest of VIPER04: much better combat, but too frequent repeat attacks and no visible maneuver jets on a normal head-on approach. Keep the existing split shots, turn behavior and projectile tuning. The same cyan maneuver jets now signal both normal and counter attacks continuously from preparation until release/abort. The first shot requires at least 0.50 s of active telegraph time (default 0.55 s), counted across the counterturn and counterattack without restarting the warning at the transition. The existing per-shot conditions still apply.

Replace the 3 s counterturn-only cooldown with a shared 6 s `attackCooldown`, starting after the committed attack ends or aborts. Both normal and counter approaches respect it; rearm timing and the 0.50 s shot gap are unchanged. HUD shows remaining cooldown. No sound changes yet. Check normal head-on warning, counterturn warning, repeated approaches with at least six seconds of recovery, and R reset. No scene regeneration or common weapon changes. User playtest: gameplay good enough; rocket visibility remains weak.

## VIPER06 — rocket readability (visual trial)

Keep VIPER05 gameplay unchanged. Increase only the launched rocket mesh transverse scale by 30%; shorten the orange nozzle exhaust to at most 4.5 units and increase its width. Use a separate Viper-only world-space particle emitter with explicit 0.55-unit spatial sampling along the swept segment, 2.4-unit initial size, 0.65 s lifetime and a soft alpha mask. Samples carry their spacing across frames; old smoke remains after a projectile ends, then fades. Reset/defeat/encounter teardown disposes the emitter. No new prefab, scene authoring step, shared FX budget or weapon tuning. Play the existing Viper mode; inspect visibility during head-on and boost, smoke continuity and R cleanup. User review: good enough for now; final VFX polish deferred.
