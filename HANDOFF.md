# Air Combat — current handoff

2026-12-03 | PLAYERKIT01. Master; small verifiable atoms, review/apply locally, compile/Play Mode, then commit green. Unity 6000.6.10f1 / URP. Open existing authored scenes; do not regenerate.

## Resume here

**PLAYERKIT01:** engine mixer now belongs to both player prefabs; M01–M03 no longer carry scene-local mixers. M04 and CombatSandbox inherit sound. Kestrel gains the same editor-only cheats as Lynx; existing scene flags preserved. Shared FlightSession owns player hitbox initialization and the default primary-only loadout where no encounter binds it. Shared Settings audit checks both kits and active scene. Unity regression pending (all four missions + CombatSandbox: engine phases, W/S, pause, defeat/retry, cheats and primary/secondary slots). No gameplay tuning changes.

**Combat baseline: CLEAN-JDAM07.** JDAM sandbox gameplay provisionally accepted: JDAM05 balance, free cursor lock without S. JDAM06 warning worked in user flight but distracted from the battlefield; removed its icon and preview computation. Keep the existing arcade flight model and actual contact behavior. Jackal V5/JACKAL08 and Viper V2/VIPER06 are good enough; individual enemies intentionally modest, to be combined in groups and mixed encounters. No campaign JDAM integration yet. Editor menu cleaned: open existing scenes; CombatSandbox mode Inspector or Air Combat > Sandbox > Jackal / Viper / JDAM. See [combat rules](GAMEPLAY_COMBAT.md) and [JDAM](Docs/JDAM01.md). User confirmed cleanup pushed.

1. **Current atom: M04-MAP01.** [LAYOUT02](Docs/M04_LAYOUT02.svg) defines the fictional 4000 x 2800 geographic blockout. The existing M04 scene now contains the generated ground and water meshes. Preserve WATER09, existing Lynx, camera and daylight. User reports the geometry looks promising in Unity. M04-MAP01 adds the existing Tab/Esc paused map, automatically baked from the actual water mesh within the 4000 x 2800 layout. No runway marker until a real airfield is authored. Verify map alignment, heading and pause/resume; save the generated map asset and scene reference. First accept the bare Y junction, then build boat, bridge and train placeholders and assemble the mission. Defer destruction and sinking polish. [Water baseline and installation](Docs/MISSION_04_WATER.md), [design queue](Docs/NEXT_GAMEPLAY.md).
2. **GAMEPAD01 after M04.** Test analog pilot control and secondary designation; replay all four missions on controller. If better, use gamepad as primary design reference while retaining keyboard/mouse. Airborne R retry remains a separate QoL idea.
3. **Training from base (future).** Optional weapon-specific virtual firing range. Grid rises from below and resolves into targets/environment; free practice, no mission stakes. Teach weapon feel rather than mandatory on-target advice. Not implemented.
4. M01–M03 base gameplay accepted. Park M03 normal objectives/RTB, enemy airfield operations and visual polish. OperationsSandbox and ArtLab are saved reusable studies, not new campaign scenes. No scope expansion now.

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
