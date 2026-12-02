# Air Combat — current handoff

2026-12-02 | Reviewed code baseline `015f4a11f2e1c4fc4f8a23ac0565d624b0ce6f3c` (BOUNDARY01 committed). Master, small verifiable atoms; review/apply locally, compile and Play Mode, then commit green. Unity 6000.6.10f1 / URP. Open existing scenes; never regenerate authored scenes.

## Resume here

1. M03-WAVE03 timing pass: open existing `Mission03_SparrowInterception.unity`. Playtest original nine Sparrow plus 12 NE Sparrow, two Warden escorts and optional Overlord at 35 s. No interceptor response unless Overlord takes damage. See [M03](Docs/MISSION_03.md).
2. M03-SPEED01: both Sparrow waves and the nominal escort formation move at 49.5 instead of 55 units/s. The user nearly cleared WAVE03 on the first attempt (one interceptor escaped); two Wardens felt appropriately mild. Recheck timing and keep the scenario otherwise stable for now. Terrain/art, hit/crash/audio polish, optional target identity and airborne retry UX are future passes. Integrate accepted airfield operations for the pair; decide friendly-AA policy only when those sites are operational. Normal M03 objective/RTB policy remains pending.
3. ArtLab is parked as a reusable visual/modeling sandbox. Existing C4 Lynx study, three liveries, apron, rectangular maintenance hangar and three individual concrete shelters are present. No campaign art migration yet. See [ArtLab](Assets/_Project/ArtLab/README.md).
4. Continue small refactors as needed; do not broaden scope to a campaign editor, multiplayer or new player aircraft now.

## Campaign status

- M01: playable through assisted landing. Three required Watchers, optional escaping Overlord, six Pickets, AC01 only. STAT01 compact results card after landing (AC01 burst effectiveness, time, damage, objectives and kills); first visual pass accepted (79%, 15/19 shown). Final rewards/progression deferred. [Mission01](Docs/MISSION_01.md).
- M02: gameplay slice accepted for now; retain six Pickets, BD07 geometry/tuning and two Wardens. Real C1/C2 evacuation and convoy deployment. Saved Base Assault Trial OFF; normal sortie flags restored in the reviewed scene. M02-RTB01 adds recovery after six Pickets and five buildings are destroyed; optional cargo and Warden survival do not block RTB. STAT02 replaces the landing completion banner with the shared results card, including NURS salvo effectiveness and optional cargo progress. Full sortie/results confirmed in Play Mode (14/14 NURS, all objectives complete). PICKET-SAM01 separates launcher death from encounter missile cleanup; regression test pending; final campaign progression deferred. [Mission02](Docs/MISSION_02.md).
- M03: editor-playable prototype; Lynx AC01 + AAM, power complex, two waves (9 + 12), two Wardens, Overlord transit at 35 s, optional IN02 response on first accepted hit. STAT02 early-landing results include Overlord and both waves. WAVE03 initial flight accepted as a working prototype; SPEED01 timing test pending. Final victory/RTB and airfield operations deferred. [Mission03](Docs/MISSION_03.md).
- OperationsSandbox: separate airfield visual/operations trial; use for paired takeoff, recovery and damaged aircraft behavior. [OPS01](Docs/OPS01_OPERATIONS_SANDBOX.md). Do not treat it as integrated M03 combat AI.
- Build Settings currently include M01 and CombatSandbox only; M02/M03 remain editor-only.

## Design decisions

One Lynx, one sortie; no extra lives or intermediate checkpoints. Authored arcade campaign centered on precision and maneuverability. Optional tasks can compete for time but must be genuinely optional, especially early on. No permanent AI wingmen: allied groups may carry out parallel authored operations or distinct roles, without deciding mission success by uncontrolled RNG. Future radio replaces diagnostic evacuation timers with actionable event-based warnings; preserve critical warnings when banter is disabled. No finished radio/debrief/progression system yet.

Trident vs Dominion; target readable low-poly art and a distinctive character-driven world. Later mission concepts, additional enemy archetypes, bosses, airshow, canyon/ace pair and airborne service are design ideas, not implemented commitments. Public editor and co-op are possible follow-ups, not current scope.

## Regression gates

BOUNDARY01: M01/M02/M03 use the same `CombatHud` warning banner bound to `MissionBoundaryGuard`. Check caution at 250 units and critical at 100 (verify authored M01 values), displayed distance, clear on turning away, no duplicate labels, Tab/pause/focus, failure and R retry. Audio and failure policy remain mission-owned; M02 clears on disable. Latest code is committed; no new local Play Mode test performed by this documentation pass.

M01: normal launch, primary/optional, terrain/boundary, landing, retry; STAT01 results, plus shared Overlord initialization/escape regression. M02: full sortie, C1/C2, SAM arming and pause/R; landing/results accepted, launched SAM survival regression pending. M03: wave timing, 35 s second wave, Wardens and Overlord, ignore/visibility-only (no scramble), first hit (one pair), escape, diagonal attack, crash FX, R and early-landing card. Bake/validate tactical maps after geography changes. Automated regression suite still planned.

Use current scene Inspector values and code over historical documents. [Architecture](GAMEPLAY_ARCHITECTURE.md) | [Combat](GAMEPLAY_COMBAT.md) | [History](Docs/Archive/README.md).
