# Next gameplay passes — design queue

2026-12-02 | M01–M03 base gameplay accepted. The items below are plans/experiments, not implemented features. Start with JDAM01; do not implement the whole queue at once.

## JDAM01 — fictional arcade guided ground weapon

Question: can a guided ground weapon create a different piloting rhythm rather than simply replace NURS?

- Isolated CombatSandbox test with existing game targets, AC01 + JDAM, placeholder projectile and existing feedback. Reuse shared weapon slots, designation/lock concepts and ground damage receivers where appropriate. No actual weapon simulation is required.
- Hold existing S maneuver mode to acquire and release against a visible ground target. Release S before firing = lose the lock; after release of the projectile, no continued player input required. Existing secondary-fire input. Test a forgiving forward release sector and a larger on-screen acquisition reach than NURS. No altitude controls or extra aiming minigame.
- Tentative lock 0.7–1 s, reload about 7 s, high single-target damage (one successful attack against a standard Picket). Exact numbers and steering feel are provisional. NURS remain useful for area attacks and rapid follow-up; possible 4 s instead of 6 s reload is a later balance experiment, not part of this first pass. Do not change current NURS tuning yet.
- Test whether spending maneuver fuel and slowing down makes the attack timing interesting. Do not stack additional restrictions if the existing trade-off works. If it becomes a trivial repetitive attack, adjust or discard the prototype.
- M04 would use AC01 + JDAM as a fixed authored loadout if the test succeeds. No player weapon selection or requirement to balance each mission around every weapon. AC01 handles air targets. Record one effective attack per release dealing accepted damage if integrated into the sortie recorder.

## M04 — fictional railway bridge operation

Provisional next mission, intended as a visually memorable change of pace after M01–M03. Fictional Dominion railway crossing over water, stylized arch, moving military train, game-specific air/ground opposition. A major scripted bridge/train destruction set piece; use readable animation and controlled presentation effects instead of a generic structural simulation. Train platforms can show silhouettes/models of future midgame enemy units without implementing their combat behavior yet. This is an original game environment, not a reconstruction of a real target.

Core focus: combine ground attacks, evasive flight and limited aerial opposition, with the bridge set piece as the payoff. Prior discussion included allied scripted action and naval/air threats; exact objective flow, map, timings, target count, optional task, fighter mix and final weapon remain open. Establish gameplay in a small test before a full environment/art pass.

## New fighter archetypes (not implemented)

- Jackal: gun fighter, short readable bursts, tries to get an attack angle/tail, recovery windows for player counterattack. No endless chase or Tiger-level punishment for introductory encounters.
- Viper: faster flyby fighter, readable four-projectile unguided arcade salvo, wide turn/reposition before another attack. Player dodges the pattern. Exact HP, speed and cadence are open.
- Test distinct behavior, not just numerical variants. Avoid synchronized attacks from a group. M04 may introduce one or both; M05 could be a dedicated air-combat mission. M06 airshow is a possible subsequent mission. Numbering is provisional except current M01–M03.

## GAMEPAD01 — after M04

Controller support is required. If controller is more enjoyable, it becomes the primary design and balance reference; keyboard/mouse remains a complete supported option. Test all four missions, not just a single flight sandbox.

| Input | First prototype |
| --- | --- |
| Left stick X | Analog yaw; independent dead zone around 15%, remap remaining range |
| Left stick Y | Up: boost; down: maneuver; independent engage threshold ~55%, release ~35% |
| Right stick | Directional target selection; retain eligible target on neutral |
| RT / LT | Primary AC01 / secondary weapon |
| Y / Menu | Tactical map / pause (provisional mapping) |

Diagonals allow steering while boosting or maneuvering. Avoid accidental Y activation while steering. Compare directional target selection against a virtual cursor with light attraction if necessary. Selection must respect weapon eligibility, actual acquisition time and release conditions. Do not start with automatic nose steering/aiming for AC01: first test analog piloting, then modest aim slowdown only if necessary. Vibration, prompts, accessibility, device switching and remapping can follow the basic feel test. No input implementation in this documentation pass.

## Campaign QoL — separate retry pass

First mission attempt retains takeoff for immersion. On R, proposed normal retry skips the takeoff animation and restores a clean airborne start (not a checkpoint or extra life). Reset every actor, weapon, effect, objective, clock and statistic. Keep a consistent sortie time origin so timed waves and optional opportunities do not gain or lose an unintended advantage; define and test the exact clock policy before rollout. Apply consistently to campaign missions, preserve debug modes, and add equivalent controller retry input later. Not implemented.

## Parked work

M03: objectives/normal RTB, airfield operations, terrain, sound and destruction feedback, possible distinct optional scout model. See [M03](MISSION_03.md). Retain baseline speed/counts until a real polish test. ArtLab remains available for reusable art studies; no new visual migration now. One Lynx, handcrafted mission variety, no permanent allied wingmen; multiplayer/editor and later mission ideas remain outside the immediate scope.
