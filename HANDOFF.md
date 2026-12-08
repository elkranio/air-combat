# Air Combat — current handoff

2026-12-08 | Master; Unity 6000.6.10f1 / URP. Small verifiable atoms; patch + docs, local compile/Play Mode, commit green. Preserve saved scenes; no regeneration. M01–M04 gameplay frozen. M05 is the first-act climax, not a template for the size of every later mission.

## Resume here — M05 assembly

**NEXT: validate LIFECYCLE01 in the saved M05 scene.** Editor Play now wires show FINISH → Atlas capture/hold → C05d combined cinematic → release and manual control. F9 skips only the automatic story; R resets the whole attempt. Test normal and skipped playback. Next atom: persistent Inspector-only post-release start, not a save/checkpoint system. Then prototype bomber role and first mixed 3+3 with Gauss + BOMB03. [Lifecycle](Docs/M05_LIFECYCLE01.md) / [Objectives](Docs/OBJECTIVES01.md) / [M05 plan](Docs/MISSION_05.md).

Water research is parked: WATERLAB11 mode 7 and Dual Strong mode 3 remain comparison candidates for final environment polish only; WATER09 in M04/M05 stays unchanged.

**Accepted or provisionally frozen:**

- Show: Staircase (03), 93 gates, eight balloons, Ribbon Vector, SHOW PULSE; UX01–05. Actual time + x3 outside penalty -2 s per balloon; GO +/-15 degrees, recovery markers and Tab. F8 clean reference 40.0451 s. Displaced recovery-guide issue remains polish debt. [M05 polish](Docs/MISSION_05_POLISH.md).
- Atlas SERVICE01–04: inland ROUTE02 loop (1520/1010, R180; Unity route retest pending), manual approach/capture after FINISH, accepted automatic entry/hold/drop/release. Saved M05 starts on approach (Skip Takeoff on, Skip Airshow off); Skip Airshow debug rendezvous has no genuine score. Keep AtlasSandbox. LIFECYCLE01 adds story hold and one-shot release; rearm/checkpoint not implemented. [SERVICE04](Docs/SERVICE04.md).
- M05C03b, C04a.1–4, C05a–d: inland relocation (-730,0,0), coastal shot, lift/launch storyboard, accepted rough visual baseline. Existing M05 F4/F5/F10 and BulwarkSequenceSandbox reviews remain. C05d linked in editor Play by LIFECYCLE01; player-build promotion, expanded map and final polish deferred. [Cinematic](Docs/M05_CINEMATIC.md). Carrier DC11b A2 is still a visual comparison, not a committed replacement; retain DC01 baseline. [DC01](Docs/DC01.md).
- Harrier VTOL06d / VTOL07c: three Gauss fighters provisionally accepted; cool lighter fighter / dark warm bomber liveries. Existing GaussSandbox, LMB / R / H. Bomber behavior not yet implemented. Magnetron and Burst Pods rejected, not part of gameplay. [Gauss](Docs/GAUSS01.md).
- Moray SUB10: user accepted Good Enough for combined mission testing. Three moving submerged radar-only contacts; separate live arcade rounds, surface vulnerability, independent Inspector values. Existing MorayFlightSandbox, RMB BOMB03 / R. Do not rebalance alone. Art sandbox retains rejected underwater overlay for possible comparison. [Moray](Docs/MORAY.md).
- M04 frozen: seven Barracuda (3.5 s), six Bastion, six Jackal, BOMB03, 150 s Flamingo / 90 s station cue, evacuation/RTB prototypes. [M04](Docs/MISSION_04.md).

**Candidate combined flow, not implemented:** only one rearm after Atlas/cinematic; initial 3 fighters + 3 bombers, possible 4+2 second wave and 2–3 fighter reserve; advance toward carrier between waves as appropriate. Mix Harriers, Moray and modest carrier pressure; no final counts locked. Friendly special aircraft deliver the final authored disable/retreat beat; one or two aircraft TBD. Surviving Moray may prioritize the friendly aircraft in this fictional scripted encounter. Prefer visible command/sensor module destruction over a full hull HP boss. Success with one surviving strike is a proposal, not final policy. Checkpoint at manual post-cinematic handoff, preserving actual show result. [Mission plan](Docs/MISSION_05.md).

**Act II parked:** roughly five more concentrated special-operations missions: canyon precision challenge and multi-designation JDAM, formal ace duel, agent-protection idea, transport escort, Long Way Home. Order and count provisional; no work before M05. [Future missions](Docs/FUTURE_MISSIONS.md) / [gameplay queue](Docs/NEXT_GAMEPLAY.md).

## Technical baseline

- ARCH01: clean c30c142 passed 20 Play Mode cases, editor authoring/render-profile checks and Windows build (0 errors, 16 warnings); D02/P01 follow-up fixes documented. This is historical coverage, not a new verification of SUB10. [Audit](Docs/ARCH01_CODE_QUALITY.md) / [runner](Tools/Unity/Regression/README.md).
- SCENES01/EXPERIMENTS01/CLEAN-04: missions and sandboxes organized, nine redundant reviews retired; accepted assets preserved. [Scene layout](Docs/SCENE_LAYOUT.md), [experiments](Docs/EXPERIMENTS.md), [AGENTS](AGENTS.md). Keep remaining art reviews needed for polish; no scene rebake or bulk asset deletion.
- GAMEPAD01 is required but deferred; player prefab engine sound, shared FlightSession and fixed camera preserved. PERF01 takeoff hitch work and full-sortie manual regressions remain tracked in previous handoff and relevant mission docs.
- Historical handoff before this consolidation: https://github.com/elkranio/air-combat/blob/60cde2706fa14843683f344c91228f4e1f7eb416/HANDOFF.md

## Campaign status

- M01: playable through assisted landing. Three required Watchers, optional escaping Overlord, six Pickets, AC01 only. STAT01 compact results card after landing (AC01 burst effectiveness, time, damage, objectives and kills); first visual pass accepted (79%, 15/19 shown). Final rewards/progression deferred. [Mission01](Docs/MISSION_01.md).
- M02: gameplay slice accepted for now; retain six Pickets, BD07 geometry/tuning and two Wardens. Real C1/C2 evacuation and convoy deployment. Saved Base Assault Trial OFF; normal sortie flags restored in the reviewed scene. M02-RTB01 adds recovery after six Pickets and five buildings are destroyed; optional cargo and Warden survival do not block RTB. STAT02 replaces the landing completion banner with the shared results card, including NURS salvo effectiveness and optional cargo progress. Full sortie/results confirmed in Play Mode (14/14 NURS, all objectives complete). PICKET-SAM01 separates launcher death from encounter missile cleanup; regression test pending; final campaign progression deferred. [Mission02](Docs/MISSION_02.md).
- M03: base gameplay accepted after SPEED01 user flight. Lynx AC01 + AAM, two waves (9 + 12) at 49.5 units/s, two Wardens, optional Overlord at 35 s and IN02 pair only after accepted damage. User destroyed both interceptors but lost Overlord after leaving it at 1 HP: intended priority trade-off, not a bug. No claim of a perfect clear. Keep current tuning; STAT02 is early-landing test only. Final objectives/RTB, optional target identity, enemy airfield, terrain and feedback remain deferred. [Mission03](Docs/MISSION_03.md).
- M04: gameplay accepted after BARRACUDA02; station installed, timed editor primary and assisted recovery playable. Final objective/result lifecycle and art/set pieces deferred. [Mission04](Docs/MISSION_04.md).
- M05: noncombat show and looping Atlas rendezvous accepted. The saved editor scene starts on approach via Skip Takeoff. Skip Airshow opens the optional debug rendezvous. Cinematic, map expansion, real rearm, carrier battle and checkpoint remain deferred. [Mission05](Docs/MISSION_05.md).
- OperationsSandbox: separate airfield visual/operations trial; use for paired takeoff, recovery and damaged aircraft behavior. [OPS01](Docs/OPS01_OPERATIONS_SANDBOX.md). Do not treat it as integrated M03 combat AI.
- Build Settings currently include M01 and CombatSandbox only; M02/M03 remain editor-only.

## Design decisions

One Lynx, one sortie; no extra lives. Authored checkpoints are now approved at act boundaries, with a choice of checkpoint retry or full sortie restart; not implemented. M05's first checkpoint is planned at post-attack manual handoff and retains the earned show result even if poor. Separate future hardcore campaign: 1 HP, permadeath, no checkpoint retry or saves; implementation and resume semantics not yet specified. Authored arcade campaign centered on precision and maneuverability. Optional tasks can compete for time but must be genuinely optional, especially early on. No permanent AI wingmen: allied groups may carry out parallel authored operations or distinct roles, without deciding mission success by uncontrolled RNG. Future radio replaces diagnostic evacuation timers with actionable event-based warnings; preserve critical warnings when banter is disabled. No finished radio/debrief/progression system yet.

Trident vs Dominion; target readable low-poly art and a distinctive character-driven world. Later mission concepts, additional enemy archetypes, bosses, airshow, canyon/ace pair and airborne service are design ideas, not implemented commitments. Public editor and co-op are possible follow-ups, not current scope.

## Regression gates

BOUNDARY01: M01/M02/M03 use the same `CombatHud` warning banner bound to `MissionBoundaryGuard`. Check caution at 250 units and critical at 100 (verify authored M01 values), displayed distance, clear on turning away, no duplicate labels, Tab/pause/focus, failure and R retry. Audio and failure policy remain mission-owned; M02 clears on disable. User playtests establish the accepted gameplay baseline; this documentation/cleanup pass adds no new runtime verification.

M01: normal launch, primary/optional, terrain/boundary, landing, retry; STAT01 results, plus shared Overlord initialization/escape regression. M02: full sortie, C1/C2, SAM arming and pause/R; landing/results accepted, launched SAM survival regression pending. M03: wave timing, 35 s second wave, Wardens and Overlord, ignore/visibility-only (no scramble), first hit (one pair), escape, diagonal attack, crash FX, R and early-landing card. M04: preserve accepted seven Barracuda / six Bastion / six Jackal / BOMB03 baseline, timed 150+30 editor objective, station and RTB; finishing regression deferred. M05: F9 Staircase, strict current-gate progress, outside x3/red, re-entry, balloon hit/miss/cooldown/credit, freeze, R/F11/F10, F6–F8 and Shift+F8, F12 modes; verify venue readability and instancing cost. Future map expansion must preserve Tab/pause/reset and avoid changing M01–M04. Bake/validate campaign maps after geography changes. Automated regression runner exists; historical ARCH01 coverage above, fresh combined regression pending.

Use current scene Inspector values and code over historical documents. [Architecture](GAMEPLAY_ARCHITECTURE.md) | [Combat](GAMEPLAY_COMBAT.md) | [History](Docs/Archive/README.md).
