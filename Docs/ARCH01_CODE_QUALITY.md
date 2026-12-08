# ARCH01 — Code quality and architecture

## Baseline and verified changes

Baseline `475633021d5b1882193fb006ca5e29993e181fd2` on `master`, working tree clean at the start. Unity 6000.6.10f1 with URP. The saved M05 starts in the editor-only Skip Airshow rendezvous with Atlas. The first audit used the accepted scene files from that revision.

The first refactoring batch ended at `830bb4f` before independent carrier/VTOL work. The initial regression and Windows build below cover that revision.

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
| Finalization infrastructure | VERIFIED | `c30c142` | Versioned isolated runner, 20 retained scenarios, lifecycle and authoring probes, new radar/landing, JDAM and render profile probes |

Run the complete suite from Git Bash on Windows. The [runner documentation](../Tools/Unity/Regression/README.md) covers Unity selection, artifacts and keeping the disposable project for diagnosis.

```bash
bash Tools/Unity/Regression/run.sh --build-player
```

## Coverage

Tracked baseline inventory includes 189 project files and 10 auxiliary airfield variant/authoring files. Excluded six imported water/shader tools under `Assets/ThirdParty` and package contents. Every owned file was included in inventory and source-pattern scans for lifecycles, object allocation/disposal, serialization boundaries and API shape. The local Roslyn pass used both editor and player conditionals and indexed 1,769 method, constructor and local-function declarations with zero parse errors. Local reports are `Library/ARCH01/source-inventory.csv`, `source-methods.csv` and `exact-method-bodies.txt`. Targeted review and runtime coverage are recorded below.

| Area | Baseline files | Final audit and automated coverage |
|---|---:|---|
| Scenes and encounter controllers | 44 | Reviewed M01–M05, Atlas and Sandbox reset, pause and handover. Traced crew preview ownership and CM02 camera/inset restoration on reset or disable. M04 station uses the sortie clock and owns its three actor sequences. M02 cargo owns dispatch per site and convoy uses shared progress with stable slots. Controlled probes exercise station dispatch, runner abort, tank escape, cargo dispatch/outcome and convoy attrition and retry. |
| Aircraft, Flight, Camera | 19 | Traced FlightSession, fuel, safety, camera retry, radar cache registration and assisted landing. Radar coverage includes the closed slice, projectile scene scope, embedded start and disable/reactivation. Landing coverage includes heading rejection, interrupted dwell, reacquisition and rollout. Production camera/flight behavior is covered by the existing resets and Atlas handback. |
| Combat, Enemy, Weapons, Targeting | 70 | Traced enemy lifecycle in M01 reconnaissance, Interceptor, Viper, Jackal, Warden and SAM, and projectile ownership in the player launchers, cold launch and JDAM. Boot/reset covers all 12 sandbox modes. The suite also exercises normal Dogfight/Jackal kills, external Jackal teardown, independent wrecks and real M04 JDAM contact. Full enemy attack sequences and every weapon interaction remain manual. |
| UI, Visual, Environment, ArtLab | 39 | Traced map canvas and pause teardown, HUD/engine ownership and disposal of air-target, wreck, cargo and ground-crash effects. The persistent OperationsSandbox actors each own a damage pool. The paired takeoff, damaged repair return, healthy parking, pause and retry are covered. ArtLab remains a static visual study and visual output remains a manual check. |
| Editor and external airfield variants | 27 | Reviewed source write and rollback points for the mission, carrier and sandbox menus. Executed read-only dependency/shared mission audits and the three CombatSandbox installers on saved copies, including repeated saves and rejection. Tested the three actual airfield scenes for standalone and additive pipeline ownership. Full asset authoring rebuilds remain unverified. |

The initial 19 scenarios are recorded in `Library/ARCH01/baseline.log`. The versioned suite retains them and the OperationsSandbox case. It uses committed maps with Auto Bake disabled only in memory in the disposable project. Current automated coverage and open manual checks are listed in the [runner documentation](../Tools/Unity/Regression/README.md).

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
| **D03 · JDAM contact allocations.** The contact query inspects every physics candidate alongside cached rock geometry and ignores unrelated colliders. [JDAM sweep](../Assets/_Project/Scripts/Weapons/JdamProjectile.cs#L252) | Keep the full query. The sampled M04 release had one allocation event including impact. | The probe retained the ship behind 128 ignored colliders. Fixed-size truncation would need a saturation path. | KEEP |
| **E01 · Tactical map is coupled to concrete mission components and a literal M04 scene name.** Its snapshot builder searches the same components across layout methods. The searches are on map build, so this is a composition problem. [Map snapshot](../Assets/_Project/Scripts/UI/TacticalMapView.cs#L125) · [Mission labels](../Assets/_Project/Scripts/UI/TacticalMapView.cs#L645) | Resolve each shared dependency once per build. Keep each mission's overlay and layering explicit. Add no universal map model. | Low–medium. Play Mode open/close in M01–M05 and compare navigation/Atlas annotation; visual layer verification for intentional map drawing changes. | P1 / S |
| **Render-profile ownership.** The three package scenes use equivalent logic under separate namespaces, assembly definitions and serialized references. [Verdant](https://github.com/elkranio/air-combat/blob/a454d5de33481b659a5cecf5029c2ef091ab3146/Assets/Experiments/VerdantAirfield/Rendering/AirfieldRenderProfile.cs) · [Arcade](../Assets/Experiments/VerdantAirfieldArcade/Rendering/AirfieldRenderProfile.cs) · [Gremlin](https://github.com/elkranio/air-combat/blob/a454d5de33481b659a5cecf5029c2ef091ab3146/Assets/Experiments/GremlinDispatch/Rendering/AirfieldRenderProfile.cs) | Keep the separate assemblies and the existing standalone-only override rule. | Tested the three actual profiles, additive active-scene changes, disabling, unload and return to the editor. | KEEP |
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

`ArchDamageProbe.cs` ran three damage/kill/retry cycles per mode, with 10 copied hull renderers in Dogfight and 32 in Jackal. The wrecks dropped 1.2333 units over four 1/30 s steps. Dogfight spawns have randomized headings. The Jackal traces matched. External removal left four stale registrations in Dogfight and five in Jackal at the baseline and zero in both after the fix. Includes direct Jackal actor removal, explicit untrack after destruction and a renderer that survives destruction of its health owner. The versioned suite expects zero stale registrations.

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

## Final verification

The full Git Bash command ran on clean `master` at `c30c142b38473613e3b7ec0637bda6a6086dbb36` under Unity 6000.6.10f1. The runner exited successfully and removed its temporary project. Logs and build output are under `Library/Regression/arch01.75twjNNK/results`.

- **Play Mode:** all 20 cases passed. M05 retained its 4.7000 s takeoff and 40.0451 s F8 score. The final run also exercised D02, Atlas interruption and failure, terrain, landing and the JDAM probes.
- **Editor:** dependency and reachability reports, five shared mission audits and all three authoring contracts passed. The two existing M01 authored-state warnings remained. The duplicate-encounter probes intentionally logged one rejection per menu.
- **Rendering:** actual Verdant, Arcade and Gremlin scenes passed standalone and additive transitions, disable/unload and editor settings restoration.
- **Windows:** both enabled scenes, M01 and CombatSandbox, built with 0 errors and 16 reported warnings. The warnings include the existing crowd drawing deprecation and editor-only fields unused by the Player.
- Unity's Search startup reported an internal indexing exception on the disposable project. The Play Mode, editor, render and build stages each reached their success markers. The finalization diff contains tools and documentation only. Original scenes, assets and project settings match `e581c8f`.

## Decisions to retain

### D03 · JDAM allocations

The batch Editor probe used the M04 ship trial's normal target and ground geometry. The real projectile step hit the selected hull on the sampled release in 41 ticks at 30 Hz, with one `GC.Alloc` event including impact. The suite also sampled the production contact query directly, with the recorder scoped to the current thread and checked against a byte-array allocation. Unity's event counts and the net Mono heap readings are listed separately. [Unity allocation profiling](https://docs.unity3d.com/6000.0/Documentation/Manual/performance-track-garbage-collection.html)

| Sample | GC.Alloc events / 128 queries | Net managed heap growth in sample | CPU time per query over 4,096 calls |
|---|---:|---:|---:|
| Empty segment | 0 | 0 B | 0.42 μs |
| Authored ship contact | 128 | 12,288 B | 1.06 μs |
| Synthetic dense segment | 128 | 1,048,576 B | 46.03 μs |

The dense segment put 128 ignored colliders before the ship. The sweep received 129 physics candidates and chose the authored target. The heap deltas describe a sampled change in memory in use. The event counts establish the allocations even when heap growth rounds to zero. The timing is a headless Editor sample and includes the production rules for cached rocks and scene-local physics contacts.

**KEEP.** The sampled normal release allocates at contact, with no measured event on empty segments. Bounded query results can discard an eligible hit before scene and layer-specific filtering. Revisit only if a development build on the target hardware shows sustained pressure in a representative dense encounter.

### Render-profile ownership

**Historical decision, superseded by RENDER01.** The independent airfield comparison is retired. Production missions, sandboxes and art workbenches now inherit one global profile; the current contract and pending regression are in [RENDER01](RENDER01.md).

Each airfield variant has a scene-local type, render-pipeline asset and rendering assembly with automatic referencing disabled. The staging tool derives both variants from Verdant with package-local namespaces and editor/rendering files. Sharing a runtime type would add a dependency and require a serialized migration across those independently staged folders. [Variant staging](../Tools/Archive/AirfieldVariants/Stage-AirfieldVariants.ps1)

**KEEP.** The three authored airfield scenes applied their own override when loaded alone. Adding another variant gave the override back to the host quality level, including when the additive variant became active. Unloading the original scene activated the remaining standalone profile. Disabling or unloading the profile returned the incoming quality override. Exiting Play Mode restored the editor setting. No changes were justified for the three scene-local implementations.

## Deferred and unverified

- **DEFERRED.** Concurrent combat and ArtLab render owners need an explicit policy if additive gameplay is introduced. In a separate disposable reproduction, disabling the first of two combat rigs that shared a pipeline restored the host override while the second rig was active. Disabling Combat before ArtLab then caused ArtLab to restore the retired combat pipeline at release. The experiments combine actual project pipelines, but the reviewed gameplay has no additive combat/ArtLab load path. Keep the current standalone lighting behavior. To reproduce, enable two instances of `CombatLightingRig.prefab` in different loaded scenes and disable the older one. For the other case, enable one combat rig, then an `ArtLabStaticViews` with `ArtLab_URP.asset`, and disable Combat before ArtLab. Evidence is in `Library/Regression/arch01.oTKRpjI9/results/render-mixed-owners.log`.
- **DEFERRED.** Profile input-dependent encounter timing and performance in a development Player if follow-up changes require it. Keep the existing authored scene values, layouts and accepted play behavior as the comparison baseline.
- **Manual / unverified.** Full sortie outcomes, focused keyboard and mouse controls, M04 F3 and CM02 diagnostic framing, subjective visual and audio output, fresh Viper projectile bake and its rollback, variant export/import as independent packages, and running the built Windows executable.
