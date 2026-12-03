# Next gameplay passes — design queue

2026-12-03 | M01–M03 base gameplay accepted. JDAM, Viper and Jackal sandbox baseline good enough; next active work is M04. Future ideas are not implemented commitments.

## JDAM — sandbox baseline

Free cursor acquisition, release-angle consequences, dedicated fictional arcade round. JDAM05 balance retained; rejected JDAM06 warning removed in CLEAN-JDAM07. AC01 + JDAM is the current M04 trial loadout. See [JDAM](JDAM01.md). Do not retune existing AAM/NURS during M04 assembly.

## M04 — fictional railway bridge operation

See [M04 — current mission and agreed design](MISSION_04.md). Accepted combat blockout: seven patrol boats, six Jackals in two scrambles, four Bastions, both airfields, bridge, map and AC01 + JDAM. User cleared both mixed encounters in ~160 s; do not retune now. The primary timed operation is to clear the boats so a scheduled allied scripted missile can reach the bridge; successful impact drives the synchronized train/bridge destruction set piece. Only the ships' separate defensive interaction threatens this objective actor. Train and bridge are not player JDAM targets. Aircraft and Bastion kills are not mandatory. Timing and optional objective still TBD.

Next: TRAIN01 (track and moving consist), CM02 (allied objective actor), SHIP08 (separate defensive gameplay), M04-OBJECTIVES01 (clock/outcomes), BRIDGE02 (destruction blockout), full sortie balance, optional task/RTB. Then controller prototype and later visual polish. No permanent AI wingmen.

## Optional base training — future

From the base, launch a weapon-specific virtual practice sortie, a simple sandbox with passive targets and optionally staged threats. A virtual grid rises from below and resolves into ordinary-looking low-poly terrain/targets. Let players learn timing, ranges and good approaches by shooting freely, without campaign stakes or compulsory tutorial interruptions. Reuse normal flight, weapon modules and existing target assets; no separate weapon physics. Training selection, grid transition, presets and rewards remain future decisions. Not part of M04 implementation.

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
