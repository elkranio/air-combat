using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Mission-specific launch state. Normal flight remains owned by FlightController.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-40)] // Before normal flight; E1 session initializes first.
    public sealed class Mission01LaunchSequence : MonoBehaviour, IAirTargetFlightContext, IPlayerEngineAudioContext
    {
        public enum Phase { Intro, Ready, Takeoff, Flight, Crashed, BoundaryFailed, Landing, Landed }

        [SerializeField] private FlightController flight;
        [SerializeField] private PlayerWeaponTrigger weaponTrigger;
        [SerializeField] private bool skipIntro = true;
        [SerializeField] private CombatHud missionHud;
        [SerializeField] private SurfaceToAirLauncher[] samSites;
        private AircraftRadar samRadar;
        private PlayerHitPoints playerHealth;

        [Header("Terrain crash")]
        [SerializeField, Min(.1f)] private float terrainCrashRadius = 3.5f;

        [Header("Operation boundary (XZ)")]
        [SerializeField] private Rect operationBounds = new Rect(-1000f, -1000f, 3200f, 3200f);
        [SerializeField, Min(1f)] private float boundaryCautionDistance = 250f;
        [SerializeField, Min(1f)] private float boundaryCriticalDistance = 100f;

        [Header("Automatic takeoff (WIP)")]
        [SerializeField, Min(.1f)] private float rollSeconds = 2.2f;
        [SerializeField, Min(.1f)] private float climbSeconds = 2.5f;
        [SerializeField, Min(1f)] private float cruiseAltitude = 78f;
        [SerializeField, Range(0f, 35f)] private float maxPitch = 18f;

        [Header("Automatic landing (WIP, reverse runway heading)")]
        [SerializeField, Min(1f)] private float landingRevealDistance = 550f;
        [SerializeField, Min(1f)] private float landingCorridorNear = 150f;
        [SerializeField, Min(1f)] private float landingCorridorFar = 350f;
        [SerializeField, Range(.25f, 4f)] private float landingCorridorWidthScale = 1f;
        [SerializeField, Range(5f, 60f)] private float landingCaptureHeadingTolerance = 15f;
        [SerializeField, Min(.15f)] private float landingCaptureSeconds = 1f;
        [SerializeField, Min(10f)] private float landingTouchdownOffset = 65f;
        [SerializeField, Min(5f)] private float landingAutoTouchdownSpeed = 65f;

        private static readonly ProfilerMarker HandoverMarker = new ProfilerMarker("AirCombat.M01.Handover");
        private static readonly ProfilerMarker LandingMarker = new ProfilerMarker("AirCombat.M01.LandingCapture");
        private static readonly ProfilerMarker ResultsMarker = new ProfilerMarker("AirCombat.M01.Results");

        private ScriptedTakeoff takeoff;
        private ScriptedLanding landing;
        private IPrimaryObjectiveSource primaryObjectives;
        private bool landingTestOnly;
        private SortieStatistics statistics;
        private AutocannonWeapon statisticsGun;
        private OverlordTarget optionalTarget;
        internal SortieResult Results { get; private set; }
        internal OverlordTarget OptionalTarget => optionalTarget;
        private Transform aircraft;
        private Transform visual;
        private Afterburner boost;
        private AfterburnerVfx flames;
        private Vector3 runwayPosition;
        private Quaternion runwayRotation, visualRest;
        private bool handoverPending;
        private bool initialized;
        private MissionFlightSafety flightSafety;
        private CombatHitFeedback crashFeedback;
        private MissionBoundaryGuard boundary;
        private FlightSession flightSession;
        private MissionCheats cheats;

        public Phase State { get; private set; } = Phase.Intro;
        FlightController IPlayerEngineAudioContext.EngineAudioFlight => flight;
        PlayerEnginePhase IPlayerEngineAudioContext.EngineAudioPhase => !isActiveAndEnabled ? PlayerEnginePhase.Silent : State switch
        {
            Phase.Ready => PlayerEnginePhase.Ready,
            Phase.Takeoff => PlayerEnginePhase.Takeoff,
            Phase.Flight => PlayerEnginePhase.Flight,
            Phase.Landing => PlayerEnginePhase.Landing,
            _ => PlayerEnginePhase.Silent
        };
        internal MissionBoundaryGuard Boundary => boundary;
        internal ScriptedLanding Landing => landing;
        internal bool LandingTestOnly => landingTestOnly;
        public Rect OperationBounds => operationBounds;
        bool IAirTargetFlightContext.FlightActive => State == Phase.Flight;

#if UNITY_EDITOR
        public void ConfigureForAuthoring(FlightController controller, PlayerWeaponTrigger trigger)
        {
            flight = controller;
            weaponTrigger = trigger;
        }

        public void ConfigureHudForAuthoring(CombatHud hud) { missionHud = hud; }
        public void ConfigureSamSitesForAuthoring(SurfaceToAirLauncher[] sites) { samSites = sites; }
#endif

        private void Awake()
        {
            if (flight == null || weaponTrigger == null)
            {
                Debug.LogError("Mission01 launch: missing player references.", this);
                enabled = false;
                return;
            }
            aircraft = flight.transform;
            cheats = flight.GetComponent<MissionCheats>();
            visual = flight.Visual;
            boost = aircraft.GetComponent<Afterburner>();
            flames = visual != null ? visual.GetComponent<AfterburnerVfx>() : null;
            if (visual == null || boost == null || flames == null)
            {
                Debug.LogError("Mission01 launch: missing Lynx visual or afterburner.", this);
                enabled = false;
                return;
            }
            runwayPosition = aircraft.position;
            runwayRotation = aircraft.rotation;
            visualRest = visual.localRotation;
            takeoff = new ScriptedTakeoff(aircraft, visual, runwayPosition, runwayRotation, visualRest);
            flight.enabled = false;
            weaponTrigger.enabled = false;
            // Keep the authored operation rectangle independent of decorative ground.
            boundary = new MissionBoundaryGuard(transform, operationBounds,
                boundaryCautionDistance, boundaryCriticalDistance);
            flightSafety = new MissionFlightSafety(boundary);
            var landingRunway = Mission01RunwayGeometry.Resolve(transform, runwayPosition, runwayRotation, landingCorridorNear);
            landing = new ScriptedLanding(transform, landingRunway, visualRest,
                operationBounds, landingCorridorNear, landingCorridorFar, landingCorridorWidthScale,
                landingRevealDistance, landingCaptureHeadingTolerance, landingCaptureSeconds, landingTouchdownOffset,
                landingAutoTouchdownSpeed);
            initialized = true;
            State = Phase.Intro;
        }

        private void OnEnable()
        {
            if (initialized && !MissionRetry.Register(this)) enabled = false;
        }

        private void Start()
        {
            // The legacy flight session still configures the campaign player/camera.
            // Keep its reset side effects, but let the mission own the input.
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var session in root.GetComponentsInChildren<FlightSession>())
                {
                    if (!session.isActiveAndEnabled || !session.Controls(flight)) continue;
                    flightSession = session;
                    break;
                }
                if (flightSession != null) break;
            }
            primaryObjectives = GetComponent<IPrimaryObjectiveSource>();
            ResolveOptionalTarget();
            Mission01ObjectiveHud.Attach(this);
            Mission01StatusHud.Attach(this);
            samRadar = aircraft.GetComponent<AircraftRadar>();
            playerHealth = aircraft.GetComponent<PlayerHitPoints>();
            if (samSites != null && samSites.Length > 0)
            {
                if (samRadar == null || playerHealth == null)
                    Debug.LogError("Mission01: missing SAM radar receiver or player health.", this);
                else foreach (var site in samSites)
                {
                    if (site == null) continue;
                    samRadar.Register(site);
                    if (!site.IsConfigured) Debug.LogError("Mission01: SAM not configured; re-run Install Tactical Map.", site);
                    site.BindPicketTarget(aircraft, playerHealth, samRadar);
                }
            }
            // Dedicated scene-owned FX, not parented to the aircraft visual.
            var effects = new GameObject("Mission01 / terrain crash FX");
            effects.transform.SetParent(transform, false);
            crashFeedback = effects.AddComponent<CombatHitFeedback>();
            var crashCamera = FindAnyObjectByType<ArcadeCameraFollow>();
            crashFeedback.Bind(crashCamera != null ? crashCamera.GetComponent<Camera>() : null);
            if (missionHud != null)
            {
                // Explicit cannon-only loadout. The empty secondary uses the existing HUD label.
                weaponTrigger.ConfigureDualSlots(null);
                missionHud.BindOperationBoundary(boundary);
                if (missionHud.Marker != null) missionHud.Marker.BindNavigationTarget(ReturnNavigationPoint);
                // Mission-only terrain warning uses the already configured flight camera.
                var follow = FindAnyObjectByType<ArcadeCameraFollow>();
                if (follow != null)
                {
                    var camera = follow.GetComponent<Camera>();
                    TerrainCollisionWarning.Create(missionHud.transform, flight, camera);
                    var threatHud = missionHud.GetComponent<EnemyMissileThreatHud>();
                    if (threatHud == null) threatHud = missionHud.gameObject.AddComponent<EnemyMissileThreatHud>();
                    threatHud.BindSam(camera, aircraft, samSites);
                }
                missionHud.gameObject.SetActive(false);
            }
            statisticsGun = weaponTrigger.PrimaryHudStatus as AutocannonWeapon;
            ResetStatistics();
#if UNITY_EDITOR
            if (cheats != null && cheats.SkipTakeoff)
            {
                StartAirborne();
                return;
            }
#endif
            if (skipIntro) CompleteIntro();
        }

        // A future intro/cutscene can call this when it finishes.
        public void CompleteIntro()
        {
            if (State == Phase.Intro) State = Phase.Ready;
        }

        private void Update()
        {
            // Review pause preserves boundary/landing state as well as aircraft pose.
            if (MissionPause.IsVisualReviewPausedFor(gameObject.scene)) return;
            if (MissionPause.IsTacticalMapPausedFor(gameObject.scene))
            {
                boundary?.Clear();
                landing?.Clear();
                return;
            }
            var keyboard = Keyboard.current;
            if (Application.isFocused && keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                flightSession?.ResetForMissionRetry();
                ResetToReady();
#if UNITY_EDITOR
                if (cheats != null && cheats.SkipTakeoff) StartAirborne();
#endif
                // Consumers observe this accepted request in their existing update order.
                MissionRetry.MarkRequested(this);
                return;
            }
            statistics?.Tick(Time.deltaTime);
            // A lethal missile hit uses the same mission-loss/retry path as terrain.
            if (State == Phase.Flight && playerHealth != null && !playerHealth.IsAlive)
            {
                Crash(aircraft.position);
                return;
            }
            if (State == Phase.Ready && Application.isFocused && keyboard != null && keyboard.wKey.wasPressedThisFrame)
            {
                takeoff.ResetTimer();
                handoverPending = false;
                State = Phase.Takeoff;
                statistics?.Begin();
                // Existing straight twin plumes, independent of the gameplay tank.
                flames.SetManeuverFlames(true);
                return;
            }
            if (State == Phase.Takeoff)
            {
                if (takeoff.Tick(Time.deltaTime, flight.CruiseSpeed, rollSeconds, climbSeconds, cruiseAltitude, maxPitch))
                    handoverPending = true;
            }
            else if (State == Phase.Landing && landing.TickLanding(aircraft, visual, Time.deltaTime))
            {
                State = Phase.Landed;
                FinishStatistics();
            }
        }

        private void ResolveOptionalTarget()
        {
            optionalTarget = null;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<OverlordTarget>(true))
                {
                    if (optionalTarget != null)
                    {
                        optionalTarget = null;
                        Debug.LogWarning("M01: multiple Overlords; optional result unavailable.", this);
                        return;
                    }
                    optionalTarget = candidate;
                }
        }

        private void ResetStatistics()
        {
            statistics?.Stop();
            statistics = new SortieStatistics();
            Results = null;
            if (statisticsGun != null) statisticsGun.BindSortieStatistics(statistics);
        }

        private void FinishStatistics()
        {
            using var sample = ResultsMarker.Auto();
            if (statistics == null) return;
            statistics.Stop();
            if (missionHud != null) missionHud.gameObject.SetActive(false);
            var primary = PrimaryProgress;
            var optional = optionalTarget != null ? optionalTarget.ObjectiveState : ObjectiveTargetState.Pending;
            bool optionalDone = optional == ObjectiveTargetState.Destroyed;
            // All destroyable aircraft in M01 are these objective targets;
            // no allied kill sources exist in this mission.
            Results = new SortieResult("M01 / FIRST SORTIE", !landingTestOnly, statistics.Elapsed,
                playerHealth != null ? playerHealth.DamageTaken : -1,
                primary.Destroyed + (optionalDone ? 1 : 0), 0, 0,
                new[] {
                    new SortieObjectiveResult("Destroy Watchers", primary.Destroyed, primary.Total,
                        primary.Complete ? SortieObjectiveOutcome.Complete : primary.IsReady ?
                            SortieObjectiveOutcome.Incomplete : SortieObjectiveOutcome.Unavailable, false),
                    new SortieObjectiveResult("Destroy Overlord", optionalDone ? 1 : 0, 1,
                        optionalDone ? SortieObjectiveOutcome.Complete : optional == ObjectiveTargetState.Escaped ?
                            SortieObjectiveOutcome.Escaped : optional == ObjectiveTargetState.Pending ?
                            SortieObjectiveOutcome.Unavailable : SortieObjectiveOutcome.Incomplete, true)
                }, statistics.SnapshotWeapons());
        }

        private void LateUpdate()
        {
            if (MissionPause.IsTacticalMapPausedFor(gameObject.scene) ||
                MissionPause.IsVisualReviewPausedFor(gameObject.scene)) return;
            if (State == Phase.Flight)
            {
                // Flight motor has already moved; camera and weapon LateUpdate
                // run later. Resolve safety before attempting landing capture.
                bool checkTerrain = cheats == null || !cheats.NoClip;
                var result = flightSafety.Check(aircraft.gameObject.scene, aircraft.position,
                    checkTerrain, terrainCrashRadius, out Vector3 stop);
                if (result == MissionFlightSafety.Result.TerrainImpact) Crash(stop);
                else if (result == MissionFlightSafety.Result.BoundaryExit) FailBoundary(stop);
                else TickLandingApproach();
                return;
            }
            if (State != Phase.Takeoff || !handoverPending) return;
            // Enable after Update so the motor cannot translate twice on this frame.
            EnterFlight();
        }

        internal ObjectiveProgress PrimaryProgress => primaryObjectives != null ? primaryObjectives.PrimaryProgress : default;
        private bool PrimaryComplete => PrimaryProgress.Complete;

        private Vector3? ReturnNavigationPoint()
        {
            if (!isActiveAndEnabled || State != Phase.Flight || !PrimaryComplete || landing == null ||
                (playerHealth != null && !playerHealth.IsAlive)) return null;
            return landing.NavigationPoint;
        }

        private void TickLandingApproach()
        {
            bool primaryComplete = PrimaryComplete;
            bool available = primaryComplete || (cheats != null && cheats.AllowEarlyLanding);
            if (!Application.isFocused || (playerHealth != null && !playerHealth.IsAlive))
            { landing.Clear(); return; }
            if (!landing.TickApproach(aircraft, visual, flight.CurrentSpeed, available, Time.deltaTime)) return;
            using var sample = LandingMarker.Auto();
            landingTestOnly = !primaryComplete;
            State = Phase.Landing;
            boundary.Clear();
            flight.enabled = false;
            weaponTrigger.enabled = false;
            boost.enabled = false;
            flames.SetManeuverFlames(false);
            SetSamArmed(false);
            if (samSites != null) foreach (var site in samSites)
                if (site != null) site.CancelProjectiles();
            // No more player shots after control is committed to landing.
            foreach (var round in FindObjectsByType<BallisticProjectile>())
                if (round.gameObject.scene == gameObject.scene && round.IsOwnedBy(aircraft))
                { round.enabled = false; Destroy(round.gameObject); }
        }

        private void Crash(Vector3 impact)
        {
            if (State != Phase.Flight) return;
            State = Phase.Crashed;
            statistics?.Stop();
            landing?.Clear();
            boundary?.Clear();
            SetSamArmed(false);
            aircraft.position = impact;
            flight.enabled = false;
            weaponTrigger.enabled = false;
            boost.enabled = false;
            flames.SetManeuverFlames(false);
            var health = aircraft.GetComponent<PlayerHitPoints>();
            if (health != null && health.IsAlive) health.ApplyDamage(impact, health.Hp);
            visual.gameObject.SetActive(false);
            crashFeedback?.EmitTerrainCrash(impact);
        }

        private void FailBoundary(Vector3 stop)
        {
            if (State != Phase.Flight) return;
            State = Phase.BoundaryFailed;
            statistics?.Stop();
            landing?.Clear();
            aircraft.position = stop;
            flight.enabled = false;
            weaponTrigger.enabled = false;
            boost.enabled = false;
            flames.SetManeuverFlames(false);
            boundary.Clear();
            SetSamArmed(false);
            // No synthetic crash, damage or explosion. Freeze the failed sortie;
            // the existing R input runs even at timeScale zero.
            if (!MissionPause.TryAcquire(this, MissionPause.Reason.BoundaryFailure))
                Debug.LogError("Mission: could not acquire boundary-failure pause.", this);
        }

        private void ReleaseBoundaryPause()
        {
            MissionPause.Release(this);
        }

#if UNITY_EDITOR
        private void StartAirborne()
        {
            statistics?.Begin();
            takeoff.PlaceAtEnd(flight.CruiseSpeed, rollSeconds, climbSeconds, cruiseAltitude);
            // Editor-only, opt-in on the isolated art study; normal missions
            // keep their scripted takeoff endpoint.
            var massifReview = GetComponent<M01Massif02Review>();
            if (massifReview != null && massifReview.isActiveAndEnabled)
                massifReview.PlaceAircraft(aircraft, cruiseAltitude);
            EnterFlight();
            var camera = FindAnyObjectByType<ArcadeCameraFollow>();
            if (camera != null) camera.SnapToAircraft();
        }
#endif

        private void EnterFlight()
        {
            using var sample = HandoverMarker.Auto();
            handoverPending = false;
            visual.localRotation = visualRest;
            flames.SetManeuverFlames(false);
            flight.PrepareCruiseHandover();
            State = Phase.Flight;
            if (flightSafety.Begin(aircraft.position, out Vector3 stop))
            {
                FailBoundary(stop);
                return;
            }
            SetSamArmed(true);
            flight.enabled = true;
            Debug.Log($"Mission01: flight handover at Y{aircraft.position.y:F1}, speed {flight.CurrentSpeed:F1}.", this);
            // The mission HUD opt-in also equips the cannon-only loadout.
            if (missionHud != null)
            {
                weaponTrigger.enabled = true;
                missionHud.gameObject.SetActive(true);
            }
        }

        private void SetSamArmed(bool armed)
        {
            if (samSites != null) foreach (var site in samSites)
                if (site != null) site.SetArmed(armed);
        }

        private void ResetToReady()
        {
            ReleaseBoundaryPause();
            boundary?.Clear();
            landing?.Clear();
            landingTestOnly = false;
            ResetStatistics();
            SetSamArmed(false);
            if (samSites != null) foreach (var site in samSites)
                if (site != null) site.ResetEncounter();
            handoverPending = false;
            takeoff.ResetTimer();
            flight.enabled = false;
            weaponTrigger.enabled = false;
            flames.SetManeuverFlames(false);
            crashFeedback?.ResetEffects();
            visual.gameObject.SetActive(true);
            if (missionHud != null) missionHud.gameObject.SetActive(false);
            aircraft.GetComponent<PlayerHitPoints>()?.ResetHealth();
            // A repeat sortie starts with a full tank, as a fresh mission does.
            boost.RestoreForRetry();
            aircraft.SetPositionAndRotation(runwayPosition, runwayRotation);
            visual.localRotation = visualRest;
            State = Phase.Ready;
        }

        private void OnDestroy()
        {
            statistics?.Stop();
            if (statisticsGun != null) statisticsGun.BindSortieStatistics(null);
            if (missionHud != null && missionHud.Marker != null) missionHud.Marker.BindNavigationTarget(null);
            ReleaseBoundaryPause();
            boundary?.Dispose();
            landing?.Dispose();
            if (samRadar != null && samSites != null) foreach (var site in samSites)
                if (site != null) samRadar.Unregister(site);
        }

        private void OnDisable()
        {
            statistics?.Stop();
            MissionRetry.Unregister(this);
            ReleaseBoundaryPause();
            boundary?.Clear();
            landing?.Clear();
            SetSamArmed(false);
            if (initialized && flames != null) flames.SetManeuverFlames(false);
        }

    }
}
