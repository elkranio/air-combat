# M05 MORAY05 — next implementation task (OPEN)

2026-12-08 | Baseline master `e970906e6f8dd67a1f147b876ea6493eff509c06`. Prior implementation turn was interrupted; no code applied or committed. Resume by implementing, not repeating the plan. User will apply a downloadable patch locally and test. Read AGENTS.md; preserve the saved scene. This task describes requested behavior, not an accepted implementation.

## User feedback / intent

First mixed wave (3 Gauss Harriers + 3 bombers + 4 Moray) provisionally feels fair. The user died during relaxed play because of a personal error, not unfair attacks. Moray contribute during initial contact, but as Lynx maneuvers after fighters or pursues bombers, they cannot keep up. All four tend to lag behind; the player later returns and destroys them in an easy isolated cleanup. The goal is sustained overlapping pressure, not more lethal individual attacks. User requests submerged speed 125% of Lynx and enough maneuverability to hunt effectively. Also requests a simple running timer from the checkpoint, for measuring the combat section.

## Implement both changes in one atom

- M05 only: effective submerged hunt speed = `1.25 * FlightController.CruiseSpeed` (87.5u/s if cruise is 70). Do not use current throttle/boost speed. Expose a mission Inspector ratio (1.25) and turn rate. Suggested initial 315 deg/s, derived from preserving the previous approximate turning radius (32u/s at 115 deg/s); provisional, not explicitly approved as a numerical value. Existing nested tuning fields must not silently override the new M05 settings. Prefer a per-attempt tuning copy or M05-only override, not mutation of sandbox settings. Preserve revealed hunt over navigable water, waiting over land, coast and separation checks, and existing attack/launch/cooldown/reveal/HP/round values. Keep SUB10 sandbox unchanged. No attacks or wave count changes.
- Simple elapsed count-up `Checkpoint time` on M05 combat objectives, e.g. MM:SS.t. Start at first post-Atlas manual handoff (same point as first combat wave) and at debug Start After Atlas. Reset with R; no counting during show/cinematic or Tab pause; freeze on failure, retain last value for review if practical. Prototype free flight after WAVE CLEARED can keep counting until retry; final stop policy deferred. No countdown, new failure timer, scoring or real checkpoint persistence. Do not change other missions' HUD layout or show score.

## Implementation pointers (inspect latest master again)

- `Assets/_Project/Scripts/Scenes/M05CombatWave.cs`: Begin constructs `M05MorayCombat`, holds `player.CruiseSpeed` and existing `age` initialized at Begin, incremented in Tick, reset on R. Use the existing combat clock rather than a second independent wall-clock. `Stop` retains age, `Reset` clears it. Confirm pause/failure semantics in the actual source.
- `Assets/_Project/Scripts/Scenes/Mission05Airshow.cs`: serialized Moray settings, `BeginCombat` passes tuning into wave; actual and debug post-Atlas release converge here; `OnGUI` uses `MissionObjectivesView.Draw` and `MissionObjectiveRow`. Add clock as an ordinary row, no global HUD rewrite.
- `Assets/_Project/Scripts/Scenes/MoraySandboxUnit.cs`: `MoraySandboxTuning` currently 32 submerged / 19 patrol, yaw 115; `Tick` uses these for speed and turn, M05 passes open-water flag. `M05MorayCombat.cs` binds all four units from same tuning. Keep existing sandbox overload and settings.
- No rebake/installer expected. Avoid editing scene YAML if new serialized fields with defaults suffice. Update this task and HANDOFF to implemented only after producing the actual patch. No Unity runtime claim without local execution.

## Acceptance

Apply/check patch and compile. Play/R with Start After Atlas; verify effective speed/turn parameters, timer starts near zero, increments only in combat, pauses with Tab, resets on R and holds on defeat. Verify normal Atlas handoff too. Compare pressure while fighting first Harriers and intercepting bombers; Moray should follow the migrating fight rather than all remaining far behind. Check that they still wait over land, remain in valid water, preserve surface vulnerability and BOMB03 kill, and do not spawn duplicates. Check SUB10 sandbox remains unchanged. User to decide whether 125% and turn rate feel right before further wave work.

## Parked

Bomber evasion sandbox experiments; RADAR01 visual acceptance and narrative first-discovery explanation; later waves, carrier/final friendly special-aircraft event, staged map reveal, actual checkpoint persistence and final cinematic/visual polish. Do not implement these in MORAY05.
