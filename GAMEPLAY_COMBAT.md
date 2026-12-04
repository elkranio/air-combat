# Combat — current rules

Inspector/preset/scene values are authoritative; numbers are playtest defaults, not final balance.

## Flight

A/D steer, W boosts with reduced turn authority, S slows with increased turn authority (takes priority); W/S share fuel. FlightSession supplies speed/steering/response; AircraftMotor smooths speed and bank. Camera fixed world yaw and heading/boost lead. No player Q/E break turn, cabrage, old throttle or Space boost; editor-only Space fast travel where mission debug flight supports it. R retry, H diagnostics, 7/8/9 Sandbox altitude. Campaign normal cruise Y78.

## Weapons

| Composition | LMB | RMB |
| --- | --- | --- |
| M01 | AC01 | None |
| M02 | AC01 | NURS |
| Sandbox Dogfight / Interception / Interceptor / Bastion / MothAttack / Viper / Jackal | AC01 | AAM |
| Sandbox Ground Attack / Convoy / BuildingDestruction | AC01 | NURS |
| Sandbox Jdam | AC01 | JDAM |
| Sandbox Warden | AC01 | None |
| M03 | AC01 | AAM |
| M04 combat trial | AC01 | JDAM |

AC01 nose-forward physical burst rounds, independent of cursor; current shared max range 204. AC02 continuous/heat remains optional, not equipped by default. AAM cursor designation, short lock/grace, guided projectile; two-shot magazine regenerates only after both spent. Finite steering/turn budget. NURS ground salvos, predicted footprint uses launch state; boost increases spread, tight turn improves precision, turning adds spread; each round samples pose. Ground targets/destruction active in M02. Legacy bombs, Gauss and cabrage retired.

## Enemy archetypes and arcade skills

Enemy behavior is not constrained to combinations of normal flight statistics. Distinct fictional arcade skills are encouraged when they create a recognizable problem and counterplay. A skill may use its own movement, turn, acceleration and timing rules; visual coherence is desirable, simulation fidelity is not a requirement. Telegraph the skill, give the player a response window, and bound its use by explicit state, duration, recovery or cooldown. No arbitrary invulnerability or invisible unavoidable damage. Prefer different roles over stat-only variants. Viper's counterturn is an accepted example; Jackal's JACKAL10 AttackDash is a provisional close-range approach skill, not a Viper-style counterturn. See [Jackal](Docs/JACKAL_COMBAT.md).

## Sandbox modes (select before Play)

| ID | Mode | Purpose |
| --- | --- | --- |
| 0 | Dogfight | Two Tiger fighters, independent AI and AAM cooldowns, imperfect gun aim and bounded pressure |
| 1 | GroundAttack | Scene Mantis rocket AA with authored route, vertical launch and limited correction |
| 2 | Interception | Ten default Sparrow cruise targets, offset routes/timed spawning |
| 3 | Warden | ED01 patrols, independently aimed twin cannons alternating shots; no evasive AI |
| 4 | Convoy | Straight six mobile Pickets and optional two Wardens, NURS |
| 5 | Interceptor | Current IN02 single fast interceptor, two staggered AAM, vulnerable breakaway and escape |
| 6 | Bastion | SAM combat trial |
| 7 | BuildingDestruction | NURS against static destruction props |
| 8 | MothAttack | Sparrow/Moth interception trial |
| 9 | Viper | Arcade flyby fighter |
| 10 | Jackal | One to three arcade gun-pass fighters |
| 11 | Jdam | Passive ground targets, free lock and contact-based arcade weapon |

Do not reorder enum IDs. [IN02 tuning and test](Docs/IN_02_INTERCEPTOR_PASS.md). Hostile AAM warnings/audio precede actual launch; kills cancel pending hostile shots but not already launched AAMs. Mobile Picket SAMs likewise survive launcher death, including their pitch-over phase (PICKET-SAM01). Reset cancels owned live projectiles and cleans radar/FX.

## Campaign

M01: six live SAMs, three required Watchers, optional Overlord (destruction or escape), objective-gated assisted RTB/landing. [M01](Docs/MISSION_01.md).

M02: six Pickets march, branch into fixed slots, park/unfold/arm; two Wardens escort. AC01/NURS; base defenses distributed BD07. Two optional cargo targets both must be destroyed; either escape fails optional. Empty Carryall kills count as air kills but not optional cargo success; one reserve with intact cargo. See [M02](Docs/MISSION_02.md) for timing, debug modes and outcomes. M02 assisted landing and shared STAT02 results card confirmed in Play Mode.

M03: two Sparrow waves (9 + 12), two Wardens with wave two, optional Overlord and one interceptor pair triggered only by accepted damage to Overlord. Both waves cruise at 49.5 units/s; base gameplay accepted. Normal objectives/RTB and enemy airfield remain unfinished. See [M03](Docs/MISSION_03.md).

M04: accepted mixed combat blockout (seven ships, six Jackals, four Bastion). Planned timed primary: clear ships so allied scripted missile reaches bridge; no required fighter/Bastion kills, no JDAM targeting of bridge/train. Not implemented yet. See [M04](Docs/MISSION_04.md).

One aircraft, one sortie, no extra lives/checkpoints planned; optional tasks may compete with primary objectives. Terrain has explicit aircraft collision and projectile blocking, warning cues; operation boundary fails sortie. M01–M03 share the amber/red boundary banner with distance and the existing warning audio; the mission owns the failure response. Aircraft collision/evasion penalties removed from campaign.

Future weapon/input prototypes and authored mission order: [next gameplay passes](Docs/NEXT_GAMEPLAY.md). JDAM is implemented in sandbox and M04 combat trial; controller support and airborne retry remain planned. Its rejected bad-approach warning is removed; see [JDAM](Docs/JDAM01.md).

## Feedback

Hit flashes, sparks, smoke/fire, wreckage, camera shake, radar threats, selected-target marks and offscreen bearings communicate actual gameplay. Warning != hit. Tab pauses through shared campaign owner. M01–M03 share engine mixer; final sound/juice deferred. Future radio warnings replace exact player-facing evacuation timers, not diagnostic data.
