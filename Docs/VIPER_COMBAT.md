# VIPER03 — arcade flyby sandbox

Viper V2 appearance accepted by the user. No new changes to its visual model in this atom.

Install **Air Combat > Sandbox > Viper - Install VIPER03 Combat Trial**. Existing CombatSandbox is opened, one dedicated projectile prefab and its own material/mesh assets are authored, mode Viper (9) selected and saved. Existing mode IDs are retained. The player keeps the existing PlayerKestrel_Combat (AC01 + AAM) sandbox loadout; Viper's four unguided arcade rockets share no projectile, loadout or settings with AAM/SAM/NURS. The Viper settings are serialized on the sandbox encounter. No campaign changes.

- Head-on start: player (0, Y78, -300), Viper (0, Y78, +300), then repeat passes until destroyed or player defeated. R resets health, stores, effects, and live rockets. Keep Y78 during the initial test; the existing altitude comparison hotkeys remain available.
- Approach 112, attack 65, exit 120 units/s; bounded turns, modest lead, .55 s telegraph, 4-shot simultaneous fan. Aborts if too close or no valid heading. Stores reappear at the next approach; unlimited prototype rearm. No individual maneuver-thruster VFX yet.
- Rocket 175 units/s, 2.7 s lifetime, 2 damage each, ±5 degree fan; straight after release. Dedicated visuals and swept player-hitbox tests; already launched rockets survive Viper destruction. No shared weapon parameter changes. Wreck and radar reuse existing infrastructure.
- Inspect HUD phase, speed, HP, stores, passes, salvos and live count. Test straight approach, early evasive turn, boost, attack during slowdown, kill before/after release, repeated passes, edge recovery, R and defeat cleanup. Check ordinary dogfight/IN02 afterward.

All combat values provisional. Patch-level checks are not a Unity compile or playtest; confirm in Unity before accepting or integrating into M04.
