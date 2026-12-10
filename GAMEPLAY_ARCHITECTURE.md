# Gameplay architecture — current boundaries

**Current terrain contract (2026-12-10):** M01 uses its baked F ground index and separate closed-cliff obstacles. The locked WALL08J sandbox has its own serialized exact Y78 radar snapshot and one authoritative closed exterior; the 2-unit fallback is presentation-only, not a flight/warning/projectile collider. Preserve the reference; derived production geometry requires its own relevant bakes. `RadarTerrainObstacle` caches readable world-space triangles and altitude slices; sources are stationary. Do not use an overlapping concatenated mesh as a union or mutate shared geometry without rebuilding caches. See [cliff workflow](Docs/CLIFF_WORKFLOW.md) and [M01 production](Docs/M01_PRODUCTION.md). Earlier campaign lifecycle notes are historical where superseded by saved scenes and mission-specific docs (notably M04/M05 combat/cinematics).
## Scene composition

| Scene | Owner | Responsibility |
| --- | --- | --- |
| Mission01_FirstSortie | FlightSession + Mission01LaunchSequence | Campaign phase, takeoff/landing, objectives, failure/retry |
| Mission02_ConvoyInterdiction | FlightSession + Mission02RouteTrial | Sortie clock, flight/safety, convoy/escort/cargo composition, diagnostic modes/reset |
| Mission03_SparrowInterception | FlightSession + Mission03Flight | Flight lifecycle, two waves, Warden escort, Overlord-triggered pair, early landing test |
| Mission05_Airshow | FlightSession + Mission05Airshow | Show phase/score/safety, shared HUD/map navigation, Atlas rendezvous enable/reset/failure; AtlasDocking on transport owns route and assisted motion |
| AtlasSandbox | FlightSession + AtlasDocking | Isolated short holding route, full docking/release loop and editor edge-case jumps |
| CombatSandbox | FlightSession + CombatSandboxEncounter | Selectable isolated combat trials, loadout, enemies, retry and cleanup |

M01/CombatSandbox in Build Settings, M02/M03 editor-only. FlightSession (-80) binds player, camera, health, radar, flight tuning and HUD; owns common pose/camera reset. `IFlightSessionEncounter` provides bind/restart/altitude/status without dependency on concrete mission or sandbox. Campaign owns its retry lifecycle. Do not regenerate authored scenes. OperationsSandbox and ArtLab are separate labs, not campaign scenes.

## Campaign lifecycle

- `Mission01LaunchSequence`: Intro/Ready/Takeoff/Flight/Crashed/BoundaryFailed/Landing/Landed, gating and mission retry. `ScriptedTakeoff`, `ScriptedLanding` own pose changes; `Mission01RunwayGeometry` adapts active runway to `LandingRunway`.
- `MissionFlightSafety`, `MissionBoundaryGuard`, `TerrainFlightCollision`: movement segment and bounds checks. `RadarTerrainObstacle`, `TerrainSectionUnion`: shared solid terrain sections for projectiles/radar; decoration is not automatically collidable. Mission chooses failure response.
- `MissionPause` owns exclusive tactical-map/failure pause and time/audio restoration. `MissionRetry` registers owner and publishes accepted retry. No competing time-scale writers or duplicate R paths.
- `Mission01ReconEncounter` binds `WatcherTarget` and `AirTargetCombatEffects`; `DestroyTargetsObjective` reads `IObjectiveTarget`, exposes `ObjectiveProgress` via `IPrimaryObjectiveSource`. Missing/unready targets cannot silently complete. `OverlordTarget` uses `IAirTargetFlightContext` / `IAirTargetEffects`; escape != destruction.
- `Mission02RouteTrial` owns clock and composition; `ConvoyMarchPreview` shares convoy motion/slot/deployment across M02 and sandbox, validates depot route, manages mobile SAM arming and destruction. `Mission02ConvoyEscort` composes two independent `WardenCombat` units. `Mission02CargoEvacuation` owns two sites and optional outcome; `CarryallEvacuationSite` owns individual dispatch/reserve/escape and damage linkage, reusing `CarryallPickupSequence` and crash/breakup visuals. M02-RTB01 adds primary completion (six Pickets and five active `DepotBuildingTarget` buildings), home navigation marker and shared `ScriptedLanding` using `Mission01RunwayGeometry`. M02 owns Landing/Landed, combat shutdown and optional result snapshot; R clears recovery state. Final debrief/progression deferred. See [M02](Docs/MISSION_02.md).
- `Mission03Flight` composes `Mission03WavePreview`, `Mission03PowerComplex`, shared Warden escort behavior, Overlord transit and `InterceptorPairTrial`. Accepted damage to Overlord triggers the pair once; wave completion does not. `AirRouteMotor` supports M03-specific cruise scaling; its nominal escort center shares that speed. Shared takeoff/landing/safety, prototype objectives and early landing only. Final victory/RTB and actual airfield operations remain deferred. See [M03](Docs/MISSION_03.md).
- `Mission05Airshow` is the sole FlightSession encounter and engine-audio context in M05. `AirshowCourse` owns ordered gate progress and score; `AirshowCourseVisuals`, `AirshowEntryPresentation` and `AirshowExhibition` own show presentation/pulse. After FINISH, mission suspends exhibition and enables `AtlasDocking` via its mission binding; AtlasDocking owns holding-route pose, capture feasibility, assisted player motion and handover. M05 owns mission reset, safety and failure. AtlasSandbox instead binds AtlasDocking directly as its encounter. `TacticalMapView` reads the live Atlas transform and shared mission navigation. Editor skip is local to M05. No combat rearm, cinematic or checkpoint owner implemented yet. See [M05](Docs/MISSION_05.md), [SERVICE04](Docs/SERVICE04.md).
- `SurfaceToAirLauncher` owns arming, warning, rail/vertical launch profile and owned projectiles. Mission owns when sites are armed. Picket mobile controller uses existing template, PicketHealth owns damage.

## Aircraft, weapons and enemies

- `JetAssembly` / `JetChassis` configure visuals and sockets. `FlightController` + `AircraftMotor` own player movement. `Afterburner` owns the shared fuel state and its explicit `RestoreForRetry` transition. `AfterburnerVfx` handles presentation. `CombatAircraftFlight` takes enemy pilot commands. No legacy player Q/E break turn.
- `PlayerWeaponTrigger` dispatches independent `ITriggeredWeapon` slots; `IWeaponHudStatus` reports readiness. `AutocannonWeapon` uses `AutocannonPreset`, `AutocannonEmitter`, `BallisticProjectile`; `ArcadeMissileLauncher`, `TargetDesignation`, `WeaponLock`, `TargetingCursor`, `MissileProjectile` implement AAM; `ArcadeNursLauncher`, `NursProjectile`, `NursImpactMarker` implement ground salvos. No legacy WeaponController/TargetLock.
- `ArcadeFighterUnit` owns Tiger flight/health/weapon/pilot binding, `ArcadeFighterPilot` owns individual decisions. `EnemyMissileStressTest` owns hostile AAM launch scheduling, warning and live radar contacts (historical name). IN02 adds manual two-shot salvo alongside unchanged Tiger cooldown policy.
- `InterceptorPassTrial` provides single-aircraft phase/motion, damage, launch props and explicit contact registration; `InterceptorPairTrial` is used by M03. Uses the IN01 visual-only prefab, not a Tiger pilot. Keep airfield logistics separate from the current combat-pass trial until integrated.
- `GroundPatrolRoute` / `GroundPatrolPath` authored route/rounded geometry, `GroundPatrolMotor` motion, `MantisGun` / `MantisVerticalRocket` mobile rocket AA. `DamageableTarget` separates air/ground; `PlayerHitPoints` and ground receivers own health. `CombatHitFeedback` / `AirTargetCombatEffects` own effects, not objectives.

## AAM asset ownership (MAINT02b)

- `Prefabs/Weapons/AAM_Player.prefab`, `AAM_Tiger.prefab`, and `AAM_Interceptor.prefab` own their projectile flight values and hit damage. All use `MissileProjectile` and reference the same visual mesh/material resources; no launch-time tuning override.
- Both player aircraft reference `AAM_Player` directly on `ArcadeMissileLauncher`. The aircraft still owns lock, grace, magazine and reload policy.
- `Settings/AAM_Tiger_Loadout.asset` and `Settings/AAM_Interceptor_Loadout.asset` own enemy attack policy plus the projectile reference. Sandbox and M03 bind the same interceptor loadout. Scenes do not own enemy AAM tuning. Runtime warning, radar, cancellation and salvo behavior remain in `EnemyMissileStressTest`.
- MAINT02b preserves the values from `503875b`; the original IN02 balance restoration is deferred to MAINT03. The legacy `Art/Weapons/Missile.prefab` is retained pending the dependency sweep in MAINT02d.

## SAM asset ownership (MAINT02c)

- Stationary and mobile Picket intentionally use the same weapon tuning from `Environment/SAM01_Picket.prefab` and `Enemies/SAM01_PicketMissile.prefab` (paths relative to `Prefabs/`). Mobile Picket keeps its existing rail and damage ownership.
- Bastion uses `Settings/SAM02_Bastion_Loadout.asset` for its independent weapon policy, HP, salvo spacing and projectile reference. Its `Enemies/SAM02_BastionMissile.prefab` has independent projectile settings and shares existing visual resources with Picket. The visual-only Bastion prefab and its generator are unchanged.
- The Sandbox selects the Bastion loadout; the shared launcher still owns timing, targeting, radar, audio, salvo and reset. No Picket template is consulted by Bastion. Current balance is copied unchanged from `c13e36c`.
- Legacy launch behavior and decorative Sentinel are retained; no new unused legacy/Sentinel assets are introduced.

## Presentation

`CombatCameraRig` binds one `ArcadeCameraFollow` (fixed world yaw, heading/boost lead). `AircraftRadar` receives explicit `IRadarContact` sources. CombatHud, RadarHud, FlightHud, WeaponHud, TargetMarkerHud, EnemyMissileThreatHud and TerrainCollisionWarning display runtime state. Mission01ObjectiveHud/Mission01StatusHud are runtime views. TacticalMapView owns UI/input; objective state remains in controllers. `Mission01EngineAudio` retains its historical name/GUID and lives on both player prefabs. It resolves `IPlayerEngineAudioContext` by aircraft once after mission binding, or follows local flight/boost in free flight; both reuse the shared cruise/boost profile. `CockpitWarningAudio` handles warnings. Future radio and full debrief/progression systems not implemented.

OBJECTIVES01: M01–M05 adapt existing authoritative objective/phase state to `MissionObjectiveRow` and draw through the single `MissionObjectivesView` renderer. No generic mission success inference, new timers or serialized HUD binding. M04 editor story and M05 not-yet-connected cinematic are represented honestly; legacy M02/M03 diagnostics are Inspector opt-in. [Objective HUD and verification](Docs/OBJECTIVES01.md).

STAT01: `SortieStatistics` is a mission-owned per-sortie recorder (elapsed game time, per-weapon attacks and effective attacks). Weapons obtain a one-hit token on actual attack emission; accepted damage credits that token once. Old callbacks cannot credit a subsequent sortie. `PlayerHitPoints.DamageTaken` accumulates actual HP removed until `ResetHealth`; future repair must preserve that counter. M01 converts objective state and damage to a frozen `SortieResult` at full stop; `SortieResultsView` draws the shared card without input or actor ownership. STAT02 binds the equipped player slots in M02/M03, counts one attack per NURS salvo (any accepted blast damage) or per AAM launch (accepted damage), and captures objective/kill/weapon state before combat cleanup; final elapsed time includes rollout. M03 remains landing-test-only. Current mission adapters read their own target outcomes, not a global kill attribution system; future allied combat needs explicit ownership. No score, rank or progression.

BOUNDARY01: `CombatHud.BindOperationBoundary` binds the mission-owned `MissionBoundaryGuard` to both radar and the common screen banner. HUD reads level/distance, shows amber caution and pulsing red critical, hides on tactical map or loss of focus; no per-mission duplicate boundary text. The guard owns warning state/audio, `MissionFlightSafety` checks exits, mission controllers own failure/reset and clear state on disable. M01/M03 landing/status presentation remains separate. Banner uses a fixed screen-relative Y of .66 to avoid diagnostic panels.

## Reusable authoring

Paths relative to `Assets/_Project/Prefabs/`:

| Prefab | Use |
| --- | --- |
| Aircraft/PlayerLynx_Combat.prefab | Campaign player |
| Aircraft/PlayerKestrel_Combat.prefab | Sandbox player |
| Aircraft/EF01_Tiger_Fighter.prefab | Fighter with authored pilot/flight/weapon settings |
| Aircraft/IN01_Interceptor.prefab | Visual-only IN01 V2; IN02 attaches combat components at runtime |
| Aircraft/RE01_Watcher_Combat.prefab, Aircraft/AE01_Overlord_Combat.prefab | Objective aircraft |
| Aircraft/CM01_Sparrow.prefab | Cruise missile target |
| Ground/AA02_Mantis_Combat.prefab | Mobile AA, motor, launcher and rocket carrier visual |
| Environment/SAM01_Picket.prefab | Stationary SAM and mobile weapon tuning template |
| Environment/Base/Airfield_B.prefab | Base composition |
| Camera/ArcadeCameraRig.prefab, UI/CombatHUD.prefab | Shared camera/HUD |

For new mobile AA, place AA02_Mantis_Combat in Sandbox and assign authored `GroundPatrolMotor` route (Air Combat > Mission > Create Patrol Route). No route = stationary. Move/yaw route group, not vehicle scale. Ground Attack binds scene Mantis units, including inactive. Scene references stay on scene instances. Use current M02 scene for Carryall/CG01/Warden/mobile Picket/base prefab links rather than old installer notes.

Keep generic controllers free of mission coordinates. Scene-scoped ownership, explicit binding, controller/view separation. Bake tactical map after terrain/geography changes. Preserve GUIDs and actual dependency closure before removing assets. Historical setup notes remain in [Git snapshots](Docs/Archive/README.md).
