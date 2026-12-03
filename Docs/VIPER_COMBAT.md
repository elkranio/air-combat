# Viper — arcade flyby sandbox

Viper V2 appearance accepted by the user. No new changes to its visual model in this atom.

Install **Air Combat > Sandbox > Viper - Install VIPER04 Combat Trial** (only needed if the Viper mode is not already set up). Existing CombatSandbox is opened, one dedicated projectile prefab and its own material/mesh assets are authored, mode Viper (9) selected and saved. Existing mode IDs are retained. The player keeps the existing PlayerKestrel_Combat (AC01 + AAM) sandbox loadout; Viper's four unguided arcade rockets share no projectile, loadout or settings with AAM/SAM/NURS. The Viper settings are serialized on the sandbox encounter. No campaign changes.

- Head-on start: player (0, Y78, -300), Viper (0, Y78, +300), then repeat passes until destroyed or player defeated. R resets health, stores, effects, and live rockets. Keep Y78 during the initial test; the existing altitude comparison hotkeys remain available.
- VIPER03 originally used a four-rocket simultaneous fan. User playtest: difficult to read/dodge and tail pursuit prevented repeat attacks. Superseded by VIPER04 below.
- Rocket 175 units/s, 2.7 s lifetime, 2 damage each; straight after release. Dedicated visuals and swept player-hitbox tests; already launched rockets survive Viper destruction. No shared weapon parameter changes. Wreck and radar reuse existing infrastructure.
- Inspect HUD phase, speed, HP, stores, passes, salvos and live count. Test straight approach, early evasive turn, boost, attack during slowdown, kill before/after release, repeated passes, edge recovery, R and defeat cleanup. Check ordinary dogfight/IN02 afterward.

All combat values provisional. Patch-level checks are not a Unity compile or playtest; confirm in Unity before accepting or integrating into M04.

## VIPER04 — split fire and counterturn (superseded by VIPER05)

- Two single shots per attack, at least 0.50 s apart; first attack uses two inner stores, next uses outer stores. Each release requires a valid heading and minimum range; an abort can leave a partly spent magazine. Rearm only after empty, while escaping, after 1.5 s. No projectile homing or changes to its prefab/physics/damage.
- Normal approach/attack/exit speeds remain 112/65/120. Pair attack starts within 235 units, warning 0.55 s; follow-up minimum range 28 instead of 48 so the second shot has a chance on a head-on pass. Existing limited arcade lead remains unchanged. Each shot can be aborted, not forced.
- When the player remains behind within 230 units during escape/reposition (rear cone 65 degrees, escape age at least 0.65 s, counter cooldown 3 s, stores available), the Viper can brake toward 38 units/s and turn rapidly (210 deg/s) toward the player. Initial turn direction is committed to avoid oscillation near a half-turn. At least 0.35 s of turning, then 0.30 s of stabilization before the first shot; alignment timeout 1.8 s. A pair of temporary cyan side jets telegraphs this maneuver until the first shot. No invulnerability, teleport or automatic damage. Normal wide turns remain for non-pursuit cases. Close crossings, poor alignment, or map edge can abort the maneuver.
- All new knobs are Viper-only serialized settings; no common weapon, camera, campaign, or scene geometry changes. Reuse existing installed mode (9) and R reset. Check both single rockets fire on a normal pass, counterturn when tailing, clear visual warning, second shot timing, abort when crossing closely, repeat cycles, reload, kill during turn/after shot one, live rockets after kill, pause/R/defeat and other modes.
- Unity compile and real playtest not performed in the patch environment. The temporary jets are an art placeholder; gameplay tuning after local review.

## VIPER05 — warning and shared attack recovery (gameplay accepted for now)

User playtest of VIPER04: much better combat, but too frequent repeat attacks and no visible maneuver jets on a normal head-on approach. Keep the existing split shots, turn behavior and projectile tuning. The same cyan maneuver jets now signal both normal and counter attacks continuously from preparation until release/abort. The first shot requires at least 0.50 s of active telegraph time (default 0.55 s), counted across the counterturn and counterattack without restarting the warning at the transition. The existing per-shot conditions still apply.

Replace the 3 s counterturn-only cooldown with a shared 6 s `attackCooldown`, starting after the committed attack ends or aborts. Both normal and counter approaches respect it; rearm timing and the 0.50 s shot gap are unchanged. HUD shows remaining cooldown. No sound changes yet. Check normal head-on warning, counterturn warning, repeated approaches with at least six seconds of recovery, and R reset. No scene regeneration or common weapon changes. User playtest: gameplay good enough; rocket visibility remains weak.

## VIPER06 — rocket readability (visual trial)

Keep VIPER05 gameplay unchanged. Increase only the launched rocket mesh transverse scale by 30%; shorten the orange nozzle exhaust to at most 4.5 units and increase its width. Use a separate Viper-only world-space particle emitter with explicit 0.55-unit spatial sampling along the swept segment, 2.4-unit initial size, 0.65 s lifetime and a soft alpha mask. Samples carry their spacing across frames; old smoke remains after a projectile ends, then fades. Reset/defeat/encounter teardown disposes the emitter. No new prefab, scene authoring step, shared FX budget or weapon tuning. Play the existing Viper mode; inspect visibility during head-on and boost, smoke continuity and R cleanup. All visual values provisional; Unity compile and visual verification pending.
