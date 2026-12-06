# Next gameplay passes — design queue

2026-12-05 | M01–M04 base gameplay accepted for content prototyping; M04 finishing work deferred. M05 Airshow is active. Future ideas are not implemented commitments.

## JDAM — sandbox baseline

JDAM09 is retained as a comparison and sandbox weapon, not the default M04 secondary. The user rejected its feel even after the visual arc pass. See [JDAM](JDAM01.md). Do not retune existing AAM/NURS during M04 assembly.

## Parked weapon / mission ideas (2026-12-05)

- JDAM multi-designation: retain one to four distinct game targets in a common provisional ~30 s window starting at the first completed lock. Further locks do not refresh it. A single release spends the queued shots, each on its designated game actor. Intended to reward planning and a good approach; expiry, range, individual lost targets and reload balance are undecided. Not implemented.
- Canyon skill course: a short timed flight with targets in side openings. Try tossing BOMB01 to either side during powered turns; slower alignment remains possible but costs time. Only pursue after the ordinary bomb feels good. No course implemented.
- Optional protect-the-agent task: one hostile-looking enemy fighter/interceptor is secretly allied and attacks the player convincingly. Player must evade without destroying it until mission completion/return; it breaks pursuit before the friendly defense area. Killing it fails only the optional objective, not the main mission. Preserve normal enemy threat and avoid compulsory AI wingmen. Story, UI and exact outcome rules deferred.

## M04 — fictional railway bridge operation (finishing backlog)

See [M04](MISSION_04.md). BOMB03, Barracuda 3.5 s and Jackal behavior accepted; station, timed primary review and assisted recovery playable. Preserve gameplay; final outcomes/results, rail/station art, bridge/train set piece and edge cases deferred. Consider shorter Flamingo countdown and optional evacuation window only during polish.

## M05 — Airshow (active)

See [M05](MISSION_05.md). Flight lab, Staircase, corrected corridor scoring, exhibition and visual variants implemented; AS01 grandstand accepted. Next AS02 minimal venue blockout and AIRSHOW06C combined balance, then isolated map expansion/service transport/carrier studies. GAMEPAD01 remains required but does not gate this prototype. No permanent AI wingmen. [Future missions](FUTURE_MISSIONS.md): Long Way Home and transport escort are parked, not next atoms.

## Optional base training — future

From the base, launch a weapon-specific virtual practice sortie, a simple sandbox with passive targets and optionally staged threats. A virtual grid rises from below and resolves into ordinary-looking low-poly terrain/targets. Let players learn timing, ranges and good approaches by shooting freely, without campaign stakes or compulsory tutorial interruptions. Reuse normal flight, weapon modules and existing target assets; no separate weapon physics. Training selection, grid transition, presets and rewards remain future decisions. Not part of M04 implementation.

## GAMEPAD01 — required, deferred during AIRSHOW01–05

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

**Midgame difficulty progression:** preserve M04 as a comfortable early-game mission. Later, consider an upgraded Barracuda with a 2.5 s player-facing arcade attack cooldown versus the proposed M04 baseline of 3.5 s. The earlier M04 playtest at 2.5 s created enjoyable near-failure/retry tension but was judged too demanding for mission four. Current Jackals remain avoidable threats that punish neglect. No new variant or tuning implemented here.

M03: objectives/normal RTB, airfield operations, terrain, sound and destruction feedback, possible distinct optional scout model. See [M03](MISSION_03.md). Retain baseline speed/counts until a real polish test. ArtLab remains available for reusable art studies; no new visual migration now. One Lynx, handcrafted mission variety, no permanent allied wingmen; multiplayer/editor and later mission ideas remain outside the immediate scope.
