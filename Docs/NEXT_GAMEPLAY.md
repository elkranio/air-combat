# Next gameplay passes — design queue

2026-12-08 | Phase 01 M01–M05 is prototype Good Enough; new mission/mechanic production is parked while preparing the external playtest. Only playtest blockers and agreed polish are in scope. [Phase 01 polish](PHASE01_POLISH.md).

## JDAM — sandbox baseline

JDAM09 remains a comparison/sandbox weapon; M04 uses accepted BOMB03. See [JDAM](JDAM01.md). Do not retune existing AAM/NURS/BOMB03.

## Parked weapon / mission ideas

- Phase 02 (M06–M10) Black Ops, likely desert, after Phase 01 external playtest and go/no-go. Expanded [Dominion extraction / canyon precision challenge](FUTURE_MISSIONS.md) is the canonical design: machine impacts triggered by crossing selected route zones, variable rockfall type/side and active-site subset per attempt, short objective window beyond the canyon, any one of four controls mandatory / all four optional, possible final impact opens an escape shortcut. Canyon and gameplay prototypes are parked, not Phase 01 tasks.
- Multi-designation JDAM arcade interaction: first completed lock opens one common countdown; add up to three further distinct game targets without refreshing it. RMB commits one to four queued game projectiles. Prior ~30 s window is provisional; exact game UI, eligibility, expiry and reload remain open. Fresh visuals required (old trajectory rejected); no real-world targeting model or changes to BOMB03/AAM/NURS. Prototype only after external playtest. Full design and unresolved rules are in [future missions](FUTURE_MISSIONS.md).
- Older side-opening BOMB01 skill-course idea remains a separate optional practice concept, not a requirement for this mission.
- Optional protect-the-agent task: one hostile-looking enemy fighter/interceptor is secretly allied and attacks the player convincingly. Player must avoid destroying it until mission completion/return; it breaks pursuit before friendly defense area. Killing it fails only the optional objective in the original proposal; a dedicated Act II operation is an alternative, not approved. Story/UI/outcomes deferred.

## M04 — frozen gameplay / finishing backlog

See [M04](MISSION_04.md). Keep BOMB03, Barracuda 3.5 s, Jackal baseline and station/RTB prototypes. Final outcomes, rail/station/bridge/train art, crew-loss recovery and timer polish deferred.

## M05 — Airshow (finishing backlog)

See [M05](MISSION_05.md). Existing show/Atlas, Harrier/Moray, friendly strike and carrier AA are the baseline. Final combined test, checkpoint and player-build story, results and presentation remain finishing work. No new enemy archetypes or waves. [Act II concepts](FUTURE_MISSIONS.md) parked.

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
