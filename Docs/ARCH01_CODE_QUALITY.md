# ARCH01 — Code quality and architecture

## Baseline and continuation

Baseline `475633021d5b1882193fb006ca5e29993e181fd2` on `master`, working tree clean at the start. Unity 6000.6.10f1 with URP. The saved M05 starts in the editor-only Skip Airshow rendezvous with Atlas. The first audit used the accepted scene files from that revision.

**Checkpoint — 2026-12-07.** ARCH01 is paused for the visual task. The first refactoring batch ends at `830bb4f`. The workspace had advanced to `ae7d5fc` with independent carrier/VTOL work when this checkpoint was recorded. The regression and Windows build below cover the refactoring revision. Recheck the new baseline after the visual task.

**Resumption — 2026-12-07.** Working baseline `799ed38`. The intervening runtime additions are carrier comparison/preview code. The only serialized M01–M05 change is M05's `skipAirshow` switching from on to off. The refreshed disposable harness verifies the saved approach with Skip Takeoff enabled, then explicitly exercises Skip Airshow and full takeoff. The resumed baseline and D02 each passed all 19 Play Mode cases. See `D02-before-confirmed.log` and `D02-after.log`.

| Atom | Status | Local commit | Evidence |
|---|---|---|---|
| ARCH00 | VERIFIED | `86e9e71` | Inventory of 199 owned C# files, current docs and a baseline Play Mode run |
| ARCH01A01 | VERIFIED | `b749244` | Matched all 19 baseline cases and the additive-scene ownership traces |
| ARCH01B01 | VERIFIED | `944ec71` | Fuel, recharge and activation state matched in production reset paths and lifecycle tests |
| ARCH01C01 | VERIFIED | `4d3a400` | Identical replay telemetry for fast and variable-frame paths and unchanged M05 QA |
| ARCH01E01 | VERIFIED | `a979492` | Identical Tab map layout and content digests for all five missions |
| ARCH01F01 | VERIFIED | `05a2835` | Both editor audit reports matched byte for byte |
| ARCH01D01 | VERIFIED | `9035ec0` | Both rockets hit once for 3 HP and retained identical sampled motion and renderer state |
| ARCH01B02 | VERIFIED | `93dd532` | All 12 mode-specific reset signatures retain their authored poses, readiness, loadout and fuel behavior |
| ARCH01C02 | VERIFIED | `830bb4f` | All 12 mode actor fingerprints matched at startup and after reset |
| ARCH01G | VERIFIED | `ARCH01G record regression and continuation` | All 19 Play Mode cases passed and Windows Player built with 0 errors |
| ARCH01D02 | VERIFIED | `ARCH01D02 retire destroyed hit feedback targets` | External removal dropped four/five stale registrations to zero; normal damage/wreck/retry and all 19 cases passed |
| ARCH01P01 | VERIFIED | `ARCH01P01 centralize Atlas flight handback` | Matched normal release, interruption in both scenes and mission-owned failure |
| ARCH01G02 | VERIFIED | `ARCH01G02 record resumed regression` | 20 Play Mode cases and Windows Player build from `b58bbdd` |
| ARCH01F02 | VERIFIED | `ARCH01F02 verify sandbox authoring contracts` | Three saved-scene menu checks, repeated saves and duplicate-encounter rejection |

On resumption, read this file and HANDOFF, check `git status` and the commits since the last verified atom, and sync relevant changes to the isolated copy. Use `git log --oneline --grep='^ARCH'` to resolve commit subjects in this table.

## Coverage

Tracked baseline inventory includes 189 project files and 10 auxiliary airfield variant/authoring files. Excluded six imported water/shader tools under `Assets/ThirdParty` and package contents. Every owned file was included in inventory and source-pattern scans for lifecycles, object allocation/disposal, serialization boundaries and API shape. The local Roslyn pass used both editor and player conditionals and indexed 1,769 method, constructor and local-function declarations with zero parse errors. Local reports are `Library/ARCH01/source-inventory.csv`, `source-methods.csv` and `exact-method-bodies.txt`. Targeted review and runtime coverage are recorded below.

| Area | Files | Review status |
|---|---:|---|
| Scenes and encounter controllers | 44 | Read ownership, reset, pause and handover paths in M01–M05, Atlas and Sandbox. Continue with M04 diagnostics, cargo and convoy internals. |
| Aircraft, Flight, Camera | 19 | Read FlightSession consumers, fuel and movement boundaries, safety and camera retry ownership. Continue with radar terrain and landing internals. |
| Combat, Enemy, Weapons, Targeting | 70 | Read player slots, ballistic rounds, missile ownership and existing contracts. Continue tracing enemy-policy and projectile internals individually. |
| UI, Visual, Environment, ArtLab | 39 | Read map build/teardown, HUD/engine bindings and damage FX ownership. Continue with individual effect lifetimes and shared render setup. |
| Editor and external airfield variants | 27 | Checked all batch/menu entry points, authoring write sites and variant provenance. Continue with safety contracts of individual installers. |

Initial documentation read included HANDOFF, Gameplay Architecture, Gameplay Combat, current mission and service baselines and shared settings. Baseline `Library/ARCH01/baseline.log` reports 19 passing cases in batch Play Mode. It covers M01–M04 boot, retry/handover handlers and round ownership, M05 ordinary 4.70 s takeoff and F6/F7/F8 handlers with 40.0451 s baseline score, saved Skip Airshow with Atlas capture and release, Tab pause/restore and live Atlas annotation, AtlasSandbox two docking cycles with resets and two turn rejection cases, all 12 CombatSandbox mode boots/resets and AirshowSandbox reset. Scene loads use the committed map with Auto Bake disabled only inside the disposable copy. The harness is local at `Library/AS05a-Review/Project/Assets/_Project/Editor/ArchSmoke.cs`. Launch Unity via `-batchmode -nographics -projectPath <test copy> -executeMethod AirCombat.ArchSmoke.Run -logFile <log>`.

Handlers and controlled flight steps bypass focus-dependent input. Focused keys, full combat wins, subjective presentation and generated audio playback remain manual coverage. The Windows build is recorded separately below. Existing gameplay findings remain outside the refactor.

## Findings and queue

| Finding and evidence | Action and dependencies | Risk and check | Priority |
|---|---|---|---|
| **A01 · Cannon-round disposal.** M02/M03 each filter by scene and owner. M02 escort, M04 and CombatSandbox use owner alone. These five copies must agree on immediate deactivation and deferred destruction. M01 disables only the projectile component and leaves its presentation until deferred destruction. [M02](../Assets/_Project/Scripts/Scenes/Mission02RouteTrial.cs#L656) · [M03](../Assets/_Project/Scripts/Scenes/Mission03Flight.cs#L455) · [Sandbox](../Assets/_Project/Scripts/Scenes/CombatSandboxEncounter.cs#L927) · [M01](../Assets/_Project/Scripts/Scenes/Mission01LaunchSequence.cs#L364) | Put the shared deactivate-and-destroy operation next to `BallisticProjectile.IsOwnedBy` and retain each caller's scene scope. Keep the M01 path. | Low. Play Mode retry plus owned, unrelated and cross-scene projectiles. | P2 / S |
| **B01 · Fuel reset through lifecycle.** Mission and lab code toggles `Afterburner.enabled` to trigger `OnEnable`, so callers depend on component lifecycle for an ordinary sortie reset. [Afterburner](../Assets/_Project/Scripts/Flight/Afterburner.cs) · [M05](../Assets/_Project/Scripts/Scenes/Mission05Airshow.cs#L261) · [Atlas](../Assets/_Project/Scripts/Scenes/AtlasDocking.cs#L205) | Give Afterburner an explicit enable-and-restore operation. Preserve deferred initialization on inactive player hierarchies. Keep deliberate disabling for landing/failure. | Low–medium. Check active/depleted, disabled and inactive cases and run all affected encounter resets. | P1 / S |
| **B02 · Repeated relocated starts in CombatSandbox.** Seven modes use the same altitude-preserving pose, cruise and fuel handover. The other modes use a different retry path. [Sandbox reset](../Assets/_Project/Scripts/Scenes/CombatSandboxEncounter.cs#L518) | Extract the common handover inside the encounter and keep camera snap and scenario initialization at their current call sites. | Low. Compare each mode's pose, speed, fuel, readiness and armed weapon slots after R. | P2 / S · VERIFIED |
| **C01 · Replay timing lives in two different owners.** M05 F7/F8 and the airshow lab each hold the command list, index and fractional credit and apply the same advancement threshold. Mission-specific stop policy lives in M05, and sample capture and fast mode live in the lab. [M05](../Assets/_Project/Scripts/Scenes/Mission05Airshow.cs#L459) · [Flight lab](../Assets/_Project/Scripts/Scenes/AirshowFlightLab.cs) | Share the small cursor for the ordered, expanded commands. Keep each consumer's step, stop policy and cleanup. | Low–medium. Compare the full command sequence via fast and ticked telemetry, plus F6/F7/F8 and Atlas activation. | P1 / S |
| **C02 · CombatSandbox mode selection scattered across bind, reset, update and cleanup.** Adding a mode requires matching multiple decision sites and preserving the explicit enum IDs. [CombatSandbox](../Assets/_Project/Scripts/Scenes/CombatSandboxEncounter.cs) | Start with one mode family and one repeated decision after mapping serialized overrides. Preserve existing per-mode prerequisites and stop conditions. | Medium. All 12 mode-specific boot/reset probes, weapon availability and focused tests of the changed modes. | P1 / M |
| **D01 · Duplicated cold-launch renderer setup.** Mantis and ship rockets independently create the same body, five line renderers and trail. Their flight and collision code has different policy. [Mantis](../Assets/_Project/Scripts/Weapons/MantisVerticalRocket.cs#L30) · [Ship](../Assets/_Project/Scripts/Weapons/ShipVerticalRocket.cs#L44) | Share presentation construction at launch. Keep the two controllers' phase and collision behavior. | Low. Compare renderer hierarchy, flags and sampled motion at the same steps before and after. | P2 / S · VERIFIED |
| **D02 · Destroyed actors retained by damage FX.** Standard encounter teardown untracks before destruction. Direct removal of a Jackal actor left a destroyed health component as a managed dictionary key. [CombatHitFeedback](../Assets/_Project/Scripts/Visual/CombatHitFeedback.cs) | Retire destroyed health keys on the existing FX update and through explicit untrack. Restore any surviving renderer and leave wreck lifetime independent. | Medium. Repeated damage, kill, retry, deactivate/reactivate and external destroy in Play Mode. | P1 / M · VERIFIED |
| **D03 · JDAM uses an allocating contact query in its active sweep.** `Physics.RaycastAll` preserves visibility of every candidate while checking both targets and terrain. A fixed-size non-alloc buffer could silently drop the closest eligible collision. [JDAM sweep](../Assets/_Project/Scripts/Weapons/JdamProjectile.cs#L252) | Measure allocation and timing in the actual ship trial before considering a buffer with a saturation fallback. | Medium. Compare the first hit for overlapping and high-density geometry. | P2 / M · DEFERRED |
| **E01 · Tactical map is coupled to concrete mission components and a literal M04 scene name.** Its snapshot builder searches the same components across layout methods. The searches are on map build, so this is a composition problem. [Map snapshot](../Assets/_Project/Scripts/UI/TacticalMapView.cs#L125) · [Mission labels](../Assets/_Project/Scripts/UI/TacticalMapView.cs#L645) | Resolve each shared dependency once per build. Keep each mission's overlay and layering explicit. Add no universal map model. | Low–medium. Play Mode open/close in M01–M05 and compare navigation/Atlas annotation; visual layer verification for intentional map drawing changes. | P1 / S |
| **F01 · Three airfield render profile scripts have identical bodies.** Normalizing namespaces gives one hash. Each separately subscribes to global render-pipeline/scene lifecycle and carries its own serialized type GUID. [Verdant](../Assets/VerdantAirfield/Rendering/AirfieldRenderProfile.cs) · [Arcade](../Assets/VerdantAirfieldArcade/Rendering/AirfieldRenderProfile.cs) · [Gremlin](../Assets/GremlinDispatch/Rendering/AirfieldRenderProfile.cs) | Establish whether these variants must ship independently. If sharing is appropriate, preserve their public component types and move only shared global ownership behind those types. | Medium. Check active/additive scene transitions in all three variants, with editor restore and serialized profile references. | P2 / M · DISCOVERED |
| **F02 · Sandbox authoring mutates the canonical scene when switching modes.** Jackal/JDAM/Viper use distinct serialized setup and save policies. [Jackal](../Assets/_Project/Editor/JackalCombatAuthoring.cs) · [JDAM](../Assets/_Project/Editor/JdamSandboxAuthoring.cs) · [Viper](../Assets/_Project/Editor/ViperCombatAuthoring.cs) | Verify the persisted behavior and retain the separate installers. | Medium. Ran all three in the disposable editor and compared exact saved diffs and rejection paths. | P2 / M · VERIFIED |
| **F03 · Repeated imported-path query and dependency closure.** Both read-only dependency audits use the same path inventory and closure rule but expressed it twice. [AssetDependencyAudit](../Assets/_Project/Editor/AssetDependencyAudit.cs) | Share those operations while keeping distinct root policies, sort order and reports. | Low. Compare both reports byte for byte against the same asset database. | P2 / S · VERIFIED in F01 |

### KEEP

- `MissionPause` centrally owns runtime writes to timeScale and audio pause. `MissionRetry` publishes an accepted, scene-local signal for mission-owned retries, while FlightSession supplies the standalone fallback. Keep those different input ownerships unless tests justify a change.
- `ScriptedTakeoff`, `ScriptedLanding` and `MissionFlightSafety` have independent consumers and explicit responsibilities. Missions own the failure, progression and handover timing. A generic campaign base class would hide that timing.
- Keep independent weapon input and HUD-status contracts. Player and AI reuse input-agnostic weapon work, while the M05 display pulse participates in HUD status without inheriting combat behavior.
- Keep the scopes of actual work explicit. Scene sequencing, theatre map geography, authored override values and accepted M05/Atlas behavior are control cases for the refactors.

## Completed atoms

### ARCH01A01 · Cannon-round cleanup

`BallisticProjectile.ClearOwned` now performs the common immediate deactivation and deferred destruction. M02 and M03 pass the original mission scene, while the shared Warden escort, M04 and CombatSandbox keep the owner-only search. M01 retains its component-only shutdown. Unity 6000.6.10f1 batch Play Mode matched all 19 cases and the exact `ARCH rounds` signatures in `A01-scope-before.log` and `A01-after.log`. The tests cover the same owner in an additive scene, an unrelated owner, M02's Warden rounds and M01 disabling its own round without hiding the object that frame. No serialized files in the atom.

### ARCH01B01 · Fuel reset

`Afterburner.RestoreForRetry` is the explicit path used by M01–M05, AtlasSandbox and AirshowSandbox, including M05 QA. Active components fill the tank in place. A disabled component uses the normal activation path. An inactive aircraft keeps its depleted value until activation, as before. Both `B01-before.log` and `B01-after.log` pass all 19 cases. The probe checks held W/S, pending recharge delay, a disabled component, an inactive GameObject and reactivation, plus actual stage resets. The cloned AirshowSandbox fast and variable-frame replay also produced identical telemetry, SHA-256 `2B582D69…99FB36`, as the upcoming C01 baseline.

### ARCH01C01 · Shared replay cursor

`AirshowReplayCursor` owns the expanded command cursor and fractional time budget for AirshowSandbox and M05. Consumers still own the flight step, safety, sample recording, scoring and termination. Batch Play Mode matched all 19 cases in `B01-after.log` and `C01-after.log`. Fast and variable-frame Staircase telemetry remained byte-identical across the change. F7 still popped B1 before returning to manual flight. F8 kept 93/93, 0/8, zero outside time and 40.0451 s, then enabled Atlas capture.

### ARCH01E01 · Tactical map sources

The map resolves repeated mission component lookups once for each canvas build. Boundary and objective progress live in the build that uses them. Concrete military geography and labels, draw order and the M04 scene-name branch keep their existing behavior. Layout tree, sibling order, coordinates, text, textures and colors produced identical hashes in all five saved maps. Tab pause, release and the Atlas annotation checks also passed. See `E01-before.log` and `E01-after.log`. The atom touches only `TacticalMapView.cs` and documentation.

### ARCH01F01 · Read-only editor inventory

The two dependency audit menus share the imported-path query and a common dependency closure. Their different definitions of a root stay explicit. Batch editor compilation and both existing commands passed, with identical report hashes before and after. The first report found 98 candidates. The second reported 9 unreachable prefabs, 18 prefab-only assets and 37 orphan candidates. The shared-settings audit also ran on M01–M05. M01's two existing authored-state warnings are for flight/boost and trigger/primary weapon. They matched the baseline. M02–M05 reported zero warnings. See `F01-before.log` and `F01-after.log`.

### ARCH01D01 · Cold-launch render setup

`ColdLaunchRocketVisuals` builds the common hierarchy, line renderers and trail. Mantis and Ship keep their existing motion, target selection, terrain contact and FX updates. The new non-serialized helper has its own script GUID. Both engine probes advanced from ejection through collision and puff. Each scored one 3 HP hit. Sampled trajectory, render geometry, colors, active flags and trail parameters matched before and after. The 19 scenario suite still passed. See `D01-before.log` and `D01-after.log`.

### ARCH01B02 · CombatSandbox start restoration

`PrepareTrialStart` preserves height, sets the trial pose and restores cruise and fuel together in the seven modes that already did all three. The other five retain their depleted-fuel behavior. Mode-specific reset order and camera snap stay at their existing locations. All 12 mode signatures matched for final position, yaw, speed, fuel, readiness and armed slots. The 19-case suite and rocket traces also matched. See `D01-after.log` and `B02-after.log`.

### ARCH01C02 · CombatSandbox trial isolation

`HideAuthoredTrials` replaces five copies of the same sweep. Each mode explicitly keeps its original mask for Bastion and Tiger visual roots. The Interceptor root and authored Mantis, Warden and SAM components are handled in the same order as before. All 12 activation fingerprints matched at startup and after the retry probe. Existing slots, fuel, poses, map and replay traces also matched. See `C02-before.log` and `C02-after.log`.

### ARCH01G · Regression checkpoint

- `Library/ARCH01/G-final.log` records 19 passing Play Mode cases. M01–M04 cover binding, retry and scoped round cleanup. The 12 CombatSandbox modes cover startup, actor isolation and retry. Both cold-launch projectiles retain the verified renderer and impact traces.
- In M05, F6 reached normal GO, F7 popped B1 and a controlled miss followed by recovery took gate 5. The mixed result was 2.4520 s actual, 0.3333 s outside and 1.1187 s adjusted. F8 kept 93/93, zero outside time, 0/8 and 40.0451 s. Skip Airshow, the Atlas marker in Tab and normal handback passed. AtlasSandbox completed a second docking in the same attempt and rejected a late straight and a turn.
- The Windows Player built from the two enabled scenes, M01 and CombatSandbox, with 0 errors and 16 warnings. Warnings include editor-only values that are unused in Player and the deprecated crowd drawing overload. The build was compiled and packaged. Running the resulting executable remains separate coverage. See `Library/ARCH01/G-player.log`.
- The refactoring commits through `830bb4f` contain C#, one new script meta and documentation. The build copy matched that revision for the changed code, metadata and the saved M05 scene. Subsequent visual commits carry their own scene and asset changes.

### ARCH01D02 · Damage FX registration lifetime

The existing FX update retires destroyed Unity health references after enumerating registrations. Explicit untrack also accepts destroyed managed references and restores any surviving renderer's previous property block. Temporarily inactive targets stay registered. Existing normal kill paths still publish the hit, create one wreck with the original hull and remove the aircraft registration. Retry clears wrecks and restores the original registered counts.

The local `ArchDamageProbe.cs` beside `ArchSmoke.cs` ran three damage/kill/retry cycles per mode, with 10 copied hull renderers in Dogfight and 32 in Jackal. The wrecks dropped 1.2333 units over four 1/30 s steps. Dogfight spawns have randomized headings; the Jackal traces matched. External removal left four stale registrations in Dogfight and five in Jackal at the baseline and zero in both after the fix. Includes direct Jackal actor removal, explicit untrack after destruction and a renderer that survives destruction of its health owner. All 19 scenario cases passed, including authored M05 approach, debug rendezvous, F6/F7/F8, 40.0451 s replay and Atlas docking. Set `TRIDENT_ARCH01_D02_EXPECT_CLEANUP=true` when running the disposable post-fix harness.

### ARCH01P01 · M05 and Atlas flight ownership

`AtlasDocking.ReturnFlightControl` restores the visual pose, cruise motor, ownership flag and flight controller in one operation. Normal departure keeps its computed release pose. Disabling Atlas during assistance still flattens the aircraft to cruise altitude and aligns it with the original Atlas heading before handback. M05 failure still halts Atlas without returning control to a failed aircraft. M05 owns the show phase and score. Atlas owns guided capture, service and departure after M05 opens capture.

`P1-before.log` and `P1-after.log` pass all 19 Unity Play Mode cases. Added full ordinary capture/release checks plus mid-climb interruption in M05 and AtlasSandbox at the same positions, altitude 78 and cruise speed 70. After M05 failed in assisted climb, disabling Atlas left the aircraft in place with flight still disabled. The authored approach, ordinary takeoff, F6/F7/F8, Atlas map annotation, repeat docking and turn rejection still pass. No serialized files in the atom.

### ARCH01G02 · Regression after the visual work

The expanded Unity Play Mode suite passed 20 cases in `Library/ARCH01/G02-resumed-coverage.log`. `ArchLifecycleProbe.cs` in the disposable editor harness extends M02 and M04 coverage and adds OperationsSandbox:

- M02 moved all six convoy slots, removed one Picket, and advanced the surviving slot without compacting the convoy. C1 and C2 dispatched at 49 s and 124 s. Both cargo kills reported optional success. Retry retired the old cargo sites and restored the convoy.
- M04 dispatched the longest route first at 90 s. Killing a tank turned back its visible runner and disabled the target hitbox. The other tanks escaped. Retry restored all tanks and reset the runner state. Station F3 and diagnostic GUI remain manual.
- OperationsSandbox launched the pair 2.500 s apart, paused and resumed damage presentation and sent the damaged aircraft to the repair bay. The other parked. Reset cleared both FX registrations. Keyboard focus and visual appearance remain manual.
- The Windows Player build included the two enabled scenes, M01 and CombatSandbox. It completed with zero errors and 30 reported warnings in `G02-player.log`. The warnings are repeated build diagnostics for existing editor-only fields and the deprecated crowd drawing overload. No warning points at `CombatHitFeedback` or `AtlasDocking`. The executable was built and packaged. The 20 scenarios ran in the editor.

### ARCH01F02 · CombatSandbox menu persistence

The local `ArchAuthoringProbe.Run` invoked Jackal, JDAM and Viper against the same starting scene in the disposable editor. Each opened, configured, selected and saved the expected encounter. All assigned prefabs were validated. A repeat save was byte-identical after the first save. With two encounter components, each menu rejected the input and kept the scene bytes.

The current scene already has the required references and is set to JDAM (11). Jackal changed the mode to 10 and Viper to 9. On the first save Unity also serialized the existing `showCombatWeapons: 1` default and removed the obsolete `requireManeuver` field for all three menus. See `F02-menu-diffs.log` and the three `F02-*.unity` snapshots under `Library/ARCH01`. The original worktree and disposable baseline scene hashes match after the probes. The Viper missing-projectile creation and rollback path was reviewed in source. Asset generation was outside these menu checks.

### Remaining queue

1. **D03 · DEFERRED.** Profile JDAM contact queries in the actual ship trial before changing allocation behavior.
2. **Render profiles · DISCOVERED.** Establish ownership across additive scenes and variant packaging before modifying serialized links. Manual diagnostics and full sorties remain separate from the batch probes.
