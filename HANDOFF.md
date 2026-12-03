# Air Combat — current handoff

2026-12-02 | Reviewed code baseline `e285aff173878b2667d56847b0fe20eef1971758` (M03-SPEED01 committed). Master, small verifiable atoms; review/apply locally, compile and Play Mode, then commit green. Unity 6000.6.10f1 / URP. Open existing scenes; never regenerate authored scenes.

## Mission04 water

`Mission04_BridgeOperation` saves with **WATER09** on the existing river plane. The current version is matte, with sparse angular crests, depth-based shallows, broken shoreline foam and the existing realtime shadows. It supersedes the earlier soft-glint version after the full-size view showed a plastic look against the faceted banks. Play Mode checks on Direct3D 12 covered both banks and Y78 cruise. The WATER09 → WATER04 → WATER09 menu switch was verified. [Water study and comparisons](Docs/MISSION_04_WATER.md)

## Resume here

**Current atom: JDAM06.** Jackal and Viper provisionally accepted; individual threat deliberately modest, intended for mixed encounters and groups. Final VFX polish deferred. JDAM02 flight tested by user; release angle preferred as the gameplay trade-off. JDAM03 removes mandatory S; JDAM04 increases horizontal acquisition/release range to 195. JDAM05 reduces acquisition from 0.75 s to 0.5 s and increases arcade turn rate from 100 to 120 (+20%), retaining the total turn budget, grace, range, cooldown and damage. JDAM06 adds an advisory blinking warning in the locked target frame, using the existing arcade motion steps and selected static collider only (15 Hz, no obstacle preview or release gate). See [JDAM01–06](Docs/JDAM01.md). Unity validation pending. No campaign integration.

1. **Next atom: JDAM06 playtest.** Evaluate warning readability and agreement with unobstructed static target hits at different headings and speeds; check lock loss and reset. Do not gate release or change NURS/AAM tuning. Read [JDAM01](Docs/JDAM01.md) and [next gameplay passes](Docs/NEXT_GAMEPLAY.md).
2. **M04 / bridge operation.** Next campaign scenario: a fictional railway bridge, moving military train, water, enemy air/ground opposition and a memorable scripted destruction set piece. After JDAM06 acceptance, build the bridge and floating-unit placeholders and balance the mission before sinking/destruction polish; use mission-authored loadouts rather than player weapon selection. Jackal V5 visual accepted; JACKAL06 sandbox behavior provisionally accepted against three aircraft; Viper has an accepted provisional sandbox combat baseline. Details and open decisions in [next gameplay passes](Docs/NEXT_GAMEPLAY.md).
3. **GAMEPAD01 after M04.** Test analog pilot control and secondary designation; replay all four missions on controller. If it feels better, make gamepad the primary design/input reference while keeping keyboard/mouse fully supported. Separate QoL atom: R restarts a fresh sortie already airborne after the initial takeoff; not implemented.
4. M01–M03 base gameplay accepted. Park M03 composition/timing; return for objectives/normal RTB, airfield operations, terrain, feedback and final polish. ArtLab is parked as a reusable visual study ([README](Assets/_Project/ArtLab/README.md)). No campaign editor, multiplayer or additional player aircraft now.

## Campaign status

- M01: playable through assisted landing. Three required Watchers, optional escaping Overlord, six Pickets, AC01 only. STAT01 compact results card after landing (AC01 burst effectiveness, time, damage, objectives and kills); first visual pass accepted (79%, 15/19 shown). Final rewards/progression deferred. [Mission01](Docs/MISSION_01.md).
- M02: gameplay slice accepted for now; retain six Pickets, BD07 geometry/tuning and two Wardens. Real C1/C2 evacuation and convoy deployment. Saved Base Assault Trial OFF; normal sortie flags restored in the reviewed scene. M02-RTB01 adds recovery after six Pickets and five buildings are destroyed; optional cargo and Warden survival do not block RTB. STAT02 replaces the landing completion banner with the shared results card, including NURS salvo effectiveness and optional cargo progress. Full sortie/results confirmed in Play Mode (14/14 NURS, all objectives complete). PICKET-SAM01 separates launcher death from encounter missile cleanup; regression test pending; final campaign progression deferred. [Mission02](Docs/MISSION_02.md).
- M03: base gameplay accepted after SPEED01 user flight. Lynx AC01 + AAM, two waves (9 + 12) at 49.5 units/s, two Wardens, optional Overlord at 35 s and IN02 pair only after accepted damage. User destroyed both interceptors but lost Overlord after leaving it at 1 HP: intended priority trade-off, not a bug. No claim of a perfect clear. Keep current tuning; STAT02 is early-landing test only. Final objectives/RTB, optional target identity, enemy airfield, terrain and feedback remain deferred. [Mission03](Docs/MISSION_03.md).
- OperationsSandbox: separate airfield visual/operations trial; use for paired takeoff, recovery and damaged aircraft behavior. [OPS01](Docs/OPS01_OPERATIONS_SANDBOX.md). Do not treat it as integrated M03 combat AI.
- Build Settings currently include M01 and CombatSandbox only; M02/M03 remain editor-only.

## Design decisions

One Lynx, one sortie; no extra lives or intermediate checkpoints. Authored arcade campaign centered on precision and maneuverability. Optional tasks can compete for time but must be genuinely optional, especially early on. No permanent AI wingmen: allied groups may carry out parallel authored operations or distinct roles, without deciding mission success by uncontrolled RNG. Future radio replaces diagnostic evacuation timers with actionable event-based warnings; preserve critical warnings when banter is disabled. No finished radio/debrief/progression system yet.

Trident vs Dominion; target readable low-poly art and a distinctive character-driven world. Later mission concepts, additional enemy archetypes, bosses, airshow, canyon/ace pair and airborne service are design ideas, not implemented commitments. Public editor and co-op are possible follow-ups, not current scope.

## Regression gates

BOUNDARY01: M01/M02/M03 use the same `CombatHud` warning banner bound to `MissionBoundaryGuard`. Check caution at 250 units and critical at 100 (verify authored M01 values), displayed distance, clear on turning away, no duplicate labels, Tab/pause/focus, failure and R retry. Audio and failure policy remain mission-owned; M02 clears on disable. User playtests establish the accepted gameplay baseline; this documentation-only pass adds no new runtime verification.

M01: normal launch, primary/optional, terrain/boundary, landing, retry; STAT01 results, plus shared Overlord initialization/escape regression. M02: full sortie, C1/C2, SAM arming and pause/R; landing/results accepted, launched SAM survival regression pending. M03: wave timing, 35 s second wave, Wardens and Overlord, ignore/visibility-only (no scramble), first hit (one pair), escape, diagonal attack, crash FX, R and early-landing card. Bake/validate tactical maps after geography changes. Automated regression suite still planned.

Use current scene Inspector values and code over historical documents. [Architecture](GAMEPLAY_ARCHITECTURE.md) | [Combat](GAMEPLAY_COMBAT.md) | [History](Docs/Archive/README.md).
