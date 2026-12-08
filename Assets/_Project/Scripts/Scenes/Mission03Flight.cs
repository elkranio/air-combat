using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Flight lifecycle and shared aircraft systems. Wave presentation is owned separately.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-40)]
    public sealed class Mission03Flight : MonoBehaviour, IFlightSessionEncounter, IPlayerEngineAudioContext, IAirTargetFlightContext
    {
        [SerializeField] private CombatHud hud;
        [SerializeField] private Renderer ground;
        [SerializeField] private Transform runway;
        [SerializeField] private Rect operationBounds = new Rect(-1500f, -1200f, 3000f, 2400f);
        [SerializeField, Min(1f)] private float cruiseAltitude = 78f;
        [Header("M03 / two-wave arcade preview")]
        [SerializeField] private CruiseMissileTarget waveTargetPrefab;
        [SerializeField] private GameObject mothVisualPrefab;
        [SerializeField, Range(20f, 100f)] private float waveSpacing = 55f;
        [Header("M03 / second wave Warden escort")]
        [SerializeField] private WardenCombat escortPrefab;
        [SerializeField, Min(10f)] private float escortLateralRadius = 85f;
        [SerializeField, Min(10f)] private float escortEndClearance = 45f;
        [SerializeField, Min(1f)] private float escortPatrolSpeed = 80f;
        [Header("M03 / optional Overlord transit")]
        [SerializeField] private OverlordTarget overlordPrefab;
        [SerializeField] private Vector2 overlordEntry = new Vector2(1020f, 900f);
        [SerializeField] private Vector2 overlordExit = new Vector2(720f, -1090f);
        [SerializeField, Min(.1f)] private float overlordChargeSeconds = 6f;
        [Header("M03 / IN02 arcade encounter")]
        [SerializeField] private GameObject interceptorPrefab;
        [SerializeField] private Vector2 interceptorEntry = new Vector2(1320f, 1000f);
        [SerializeField, Min(0f)] private float interceptorWingmanDelay = 2f;
        [SerializeField, Min(0f)] private float interceptorWingmanOffset = 120f;
        [SerializeField] private InterceptorPassTrial.Settings interceptorPass = new InterceptorPassTrial.Settings();
        [SerializeField] private EnemyAamLoadout interceptorAam;
        [Header("M03 / decorative friendly sites")]
        [SerializeField] private Transform[] additionalFriendlySites = System.Array.Empty<Transform>();
        [SerializeField, Min(0f)] private float additionalFriendlyMapRadius = 155f;
        internal int FriendlySiteCount => additionalFriendlySites?.Length ?? 0;
        internal Transform FriendlySiteAt(int index) => additionalFriendlySites[index];
        internal float FriendlyMapRadiusAt(int index) => additionalFriendlyMapRadius;

        public Renderer MapGround => ground;
        public Transform MapRunway => runway;
        public Rect OperationBounds => operationBounds;
        public float CruiseAltitude => cruiseAltitude;
        internal MissionBoundaryGuard Boundary => boundary;
        public bool FlightActive => phase == Phase.Flight;

        private enum Phase { Ready, Takeoff, Flight, Landing, Landed, Failed }
        private Phase phase;
        private bool bound, handover;
        private string failure;
        private Transform aircraft, visual;
        private Vector3 spawn;
        private Quaternion spawnRotation, visualRest;
        private FlightController flight;
        private Afterburner boost;
        private AfterburnerVfx flames;
        private MissionCheats cheats;
        private PlayerHitPoints health;
        private PlayerWeaponTrigger trigger;
        private ArcadeMissileLauncher missiles;
        private TargetingCursor cursor;
        private CombatHitFeedback feedback;
        private Camera view;
        internal Mission03PowerComplex PowerComplex { get; private set; }
        private Mission03WavePreview wave;
        private WardenOrbitEscort escort;
        private AircraftRadar escortRadar;
        private bool escortAttempted;
        private OverlordTarget overlord;
        private AirTargetCombatEffects overlordEffects;
        private bool overlordSpawnAttempted;
        private InterceptorPairTrial interceptors;
        private EnemyMissileStressTest interceptorThreats;
        private bool interceptorAttempted, interceptorStarted, interceptorResolved;
        private float interceptorTime;
        private MissionBoundaryGuard boundary;
        private MissionFlightSafety safety;
        private ScriptedTakeoff takeoff;
        private ScriptedLanding landing;
        private SortieStatistics statistics;
        private SortieResult results;
        private GUIStyle messageStyle;
        [SerializeField, Tooltip("Restore the wave/recon/interceptor diagnostic overlay instead of objectives.")]
        private bool showObjectiveDiagnostics;
        private float sortieTime, waveResolvedAt;
        private string SortieTiming => waveResolvedAt >= 0f
            ? $"SORTIE {sortieTime:F1}s / WAVES RESOLVED {waveResolvedAt:F1}s"
            : $"SORTIE {sortieTime:F1}s";
        private const float Roll = 2.2f, Climb = 2.5f, MaxPitch = 18f;

        public string DebugStatus => $"M03 | {phase} | {wave?.Status ?? "WAVE UNAVAILABLE"}";
        FlightController IPlayerEngineAudioContext.EngineAudioFlight => flight;
        PlayerEnginePhase IPlayerEngineAudioContext.EngineAudioPhase => !bound || !isActiveAndEnabled
            ? PlayerEnginePhase.Silent : phase switch
            {
                Phase.Ready => PlayerEnginePhase.Ready,
                Phase.Takeoff => PlayerEnginePhase.Takeoff,
                Phase.Flight => PlayerEnginePhase.Flight,
                Phase.Landing => PlayerEnginePhase.Landing,
                _ => PlayerEnginePhase.Silent
            };

#if UNITY_EDITOR
        public void ConfigureForAuthoring(CombatHud display, Renderer surface, Transform runwayCenter,
            EnemyAamLoadout interceptorLoadout, Rect bounds)
        {
            hud = display; ground = surface; runway = runwayCenter;
            interceptorAam = interceptorLoadout; operationBounds = bounds;
        }
#endif

        public void Bind(JetAssembly player, Camera camera, AircraftRadar radar,
            PlayerHitPoints playerHealth, float halfExtent)
        {
            aircraft = player.transform; health = playerHealth; view = camera;
            escortRadar = radar;
            flight = player.GetComponent<FlightController>();
            boost = player.GetComponent<Afterburner>();
            cheats = player.GetComponent<MissionCheats>();
            trigger = player.GetComponent<PlayerWeaponTrigger>();
            visual = flight != null ? flight.Visual : null;
            flames = visual != null ? visual.GetComponent<AfterburnerVfx>() : null;
            missiles = player.GetComponentInChildren<ArcadeMissileLauncher>(true);
            var nurs = player.GetComponentInChildren<ArcadeNursLauncher>(true);
            var team = player.GetComponent<AircraftTeam>();
            if (flight == null || boost == null || trigger == null || health == null ||
                radar == null || visual == null || flames == null || missiles == null ||
                nurs == null || team == null || camera == null || hud == null ||
                runway == null || ground == null || !missiles.HasProjectile ||
                (interceptorPrefab != null && (interceptorAam == null || !interceptorAam.IsConfigured)))
            {
                Debug.LogError("M03: incomplete shared flight references.", this);
                if (flight != null) flight.enabled = false;
                if (trigger != null) trigger.enabled = false;
                enabled = false; return;
            }
            spawn = aircraft.position; spawnRotation = aircraft.rotation;
            visualRest = visual.localRotation;
            flight.enabled = false; trigger.enabled = false;
            team.SetSide(AircraftSide.Player);
            boundary = new MissionBoundaryGuard(transform, operationBounds, 250f, 100f);
            safety = new MissionFlightSafety(boundary);
            takeoff = new ScriptedTakeoff(aircraft, visual, spawn, spawnRotation, visualRest);
            // The builder supplies an explicit runway center, so adding an enemy
            // airfield later cannot make our approach resolve to the wrong mesh.
            Vector3 axis = Vector3.ProjectOnPlane(runway.forward, Vector3.up).normalized;
            float threshold = Vector3.Dot(runway.position + axis * 120f - spawn, axis);
            var landingRunway = new LandingRunway(spawn, axis, 24f, threshold, runway.position.y + .2f);
            landing = new ScriptedLanding(transform, landingRunway, visualRest, operationBounds,
                150f, 350f, 1f, 550f, 15f, 1f, 65f, 65f);
            feedback = gameObject.AddComponent<CombatHitFeedback>();
            feedback.Bind(camera, ground.GetComponent<MeshFilter>()); feedback.Track(health, true);
            nurs.gameObject.SetActive(false);
            cursor = camera.gameObject.AddComponent<TargetingCursor>();
            cursor.Bind(camera); cursor.enabled = false;
            missiles.gameObject.SetActive(true);
            missiles.Bind(camera, cursor, player, feedback);
            trigger.ConfigureDualSlots(missiles);
            for (int i = 0; i < FriendlySiteCount; i++) SeatFriendlySite(FriendlySiteAt(i));
            PowerComplex = Mission03PowerComplex.Bind(gameObject.scene);
            if (PowerComplex != null && waveTargetPrefab != null && mothVisualPrefab != null)
                wave = new Mission03WavePreview(PowerComplex, waveTargetPrefab, mothVisualPrefab,
                    radar, missiles, feedback, cruiseAltitude, operationBounds, waveSpacing);
            else Debug.LogError("M03: wave preview is missing a game prop or prefab.", this);
            if (overlordPrefab != null) overlordEffects = new AirTargetCombatEffects(transform, aircraft, view);
            else Debug.LogError("M03: missing Overlord combat prefab.", this);
            if (interceptorPrefab != null)
            {
                interceptorThreats = gameObject.AddComponent<EnemyMissileStressTest>();
                interceptorThreats.Bind(health, interceptorAam, feedback, radar);
                gameObject.AddComponent<EnemyMissileThreatHud>().Bind(view, interceptorThreats);
                interceptors = new InterceptorPairTrial(transform, interceptorPrefab, aircraft,
                    radar, missiles, interceptorThreats, feedback, interceptorPass, halfExtent,
                    true, interceptorWingmanDelay, interceptorWingmanOffset, operationBounds, interceptorEntry);
            }
            else Debug.LogError("M03: missing IN02 interceptor prefab.", this);
            bound = true;
        }

        private void SeatFriendlySite(Transform site)
        {
            if (site == null) return;
            Vector3 p = site.position;
            if (!feedback.Surface.TrySample(p, out float height))
            {
                Debug.LogWarning("M03: decorative site is outside the ground surface.", this);
                return;
            }
            p.y = height + .08f;
            site.position = p;
        }

        private void OnEnable()
        {
            if (bound && !MissionRetry.Register(this)) enabled = false;
        }

        private void Start()
        {
            if (!bound || !MissionRetry.Register(this)) { enabled = false; return; }
            hud.BindOperationBoundary(boundary);
            TerrainCollisionWarning.Create(hud.transform, flight, view);
            if (hud.Marker != null) hud.Marker.BindNavigationTarget(() =>
                phase == Phase.Flight && EarlyLanding ? (Vector3?)landing.NavigationPoint : null);
            Restart();
        }

        private bool EarlyLanding => cheats != null && cheats.AllowEarlyLanding;

        public void Restart()
        {
            if (!bound) return;
            statistics?.Stop();
            statistics = new SortieStatistics();
            statistics.BindWeapons(trigger);
            results = null;
            ClearOverlord();
            overlordEffects?.Reset();
            overlordSpawnAttempted = false;
            ClearEscort(); escortAttempted = false;
            wave?.Clear();
            interceptors?.Clear();
            if (interceptorThreats != null) interceptorThreats.ResetTest();
            interceptorAttempted = interceptorStarted = interceptorResolved = false;
            interceptorTime = 0f;
            MissionPause.Release(this);
            boundary.Clear(); landing.Clear();
            flight.enabled = false; trigger.enabled = false; cursor.enabled = false;
            missiles.ResetMagazine(); BallisticProjectile.ClearOwned(aircraft, gameObject.scene);
            foreach (var gun in aircraft.GetComponentsInChildren<AutocannonWeapon>())
                gun.ResetContinuous(Time.time);
            feedback.ResetEffects(); health.ResetHealth();
            boost.RestoreForRetry();
            visual.gameObject.SetActive(true);
            flames.SetManeuverFlames(false);
            aircraft.SetPositionAndRotation(spawn, spawnRotation); visual.localRotation = visualRest;
            takeoff.ResetTimer(); handover = false; failure = null; phase = Phase.Ready;
            sortieTime = 0f;
            waveResolvedAt = -1f;
            PowerComplex?.ResetTargets();
            hud.gameObject.SetActive(false);
#if UNITY_EDITOR
            if (cheats != null && cheats.SkipTakeoff)
            {
                takeoff.PlaceAtEnd(flight.CruiseSpeed, Roll, Climb, cruiseAltitude);
                EnterFlight();
            }
#endif
            view.GetComponent<ArcadeCameraFollow>()?.SnapToAircraft();
        }

        private void Update()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            var keys = Keyboard.current;
            if (Application.isFocused && keys != null && keys.rKey.wasPressedThisFrame)
            {
                Restart(); MissionRetry.MarkRequested(this); return;
            }
#if UNITY_EDITOR
            // Temporary art-only preview; no production objective logic here.
            if (phase == Phase.Flight && Application.isFocused && keys != null && PowerComplex != null)
            {
                if (keys.f6Key.wasPressedThisFrame) PowerComplex.PreviewDestroy(0);
                if (keys.f7Key.wasPressedThisFrame) PowerComplex.PreviewDestroy(1);
                if (keys.f8Key.wasPressedThisFrame) PowerComplex.PreviewDestroy(2);
            }
#endif
            statistics?.Tick(Time.deltaTime);
            if (phase == Phase.Ready && Application.isFocused && keys != null && keys.wKey.wasPressedThisFrame)
            {
                phase = Phase.Takeoff; statistics?.Begin(); flames.SetManeuverFlames(true); return;
            }
            if (phase == Phase.Takeoff)
            {
                sortieTime += Time.deltaTime;
                handover = takeoff.Tick(Time.deltaTime, flight.CruiseSpeed, Roll, Climb, cruiseAltitude, MaxPitch);
            }
            else if (phase == Phase.Flight)
            {
                sortieTime += Time.deltaTime;
                wave?.Tick(Time.deltaTime, sortieTime);
                if (!escortAttempted && wave != null && wave.SecondWaveStarted)
                {
                    escortAttempted = true;
                    SpawnEscort();
                }
                else escort?.TickMovement(Time.deltaTime);
                if (waveResolvedAt < 0f && wave != null && wave.IsComplete) waveResolvedAt = sortieTime;
                if (!overlordSpawnAttempted && sortieTime >= Mission03WavePreview.SecondWaveAt)
                {
                    overlordSpawnAttempted = true;
                    SpawnOverlord();
                }
                if (!interceptorAttempted && overlord != null && overlord.WasAttacked && health.IsAlive)
                {
                    interceptorAttempted = true;
                    interceptorStarted = interceptors != null && interceptors.Restart();
                }
                else if (interceptorStarted && !interceptorResolved)
                {
                    interceptorTime += Time.deltaTime;
                    interceptors.Tick(Time.deltaTime, Time.time);
                }
            }
            else if (phase == Phase.Landing && landing.TickLanding(aircraft, visual, Time.deltaTime))
            {
                using var sample = ResultsMarker.Auto();
                phase = Phase.Landed;
                results = statistics?.FinishLanding(results, health);
            }
        }

        private void SpawnEscort()
        {
            if (escortPrefab == null) { Debug.LogError("M03: missing Warden escort prefab.", this); return; }
            escort = new WardenOrbitEscort(() => wave.EscortHead, () => wave.EscortForward,
                () => wave.EscortSpeed, Mission03WavePreview.EscortHalfLength, cruiseAltitude,
                escortPrefab, escortRadar, transform, health, flight, feedback, escortLateralRadius,
                escortEndClearance, escortPatrolSpeed, .15f, 1.25f, "M03", missiles);
            if (!escort.Spawn()) ClearEscort();
        }

        private void ClearEscort()
        {
            escort?.Dispose();
            escort = null;
        }

        private void SpawnOverlord()
        {
            if (overlordPrefab == null || overlordEffects == null) return;
            Vector3 start = new Vector3(overlordEntry.x, cruiseAltitude, overlordEntry.y);
            Vector3 end = new Vector3(overlordExit.x, cruiseAltitude, overlordExit.y);
            if (!operationBounds.Contains(overlordEntry) || !operationBounds.Contains(overlordExit) ||
                (end - start).sqrMagnitude < 1f)
            { Debug.LogError("M03: invalid Overlord transit points.", this); return; }
            overlord = Instantiate(overlordPrefab, start, Quaternion.LookRotation(end - start, Vector3.up), transform);
            overlord.name = "M03 / AE01 Overlord";
            if (!overlord.BindTransit(this, overlordEffects, flight, view, end, feedback.Surface, overlordChargeSeconds))
            { ClearOverlord(); return; }
            missiles.Register(overlord);
        }

        private void ClearOverlord()
        {
            if (overlord == null) return;
            missiles?.Unregister(overlord);
            overlord.gameObject.SetActive(false);
            Destroy(overlord.gameObject);
            overlord = null;
        }

        private static readonly ProfilerMarker HandoverMarker = new ProfilerMarker("AirCombat.M03.Handover");
        private static readonly ProfilerMarker LandingMarker = new ProfilerMarker("AirCombat.M03.LandingCapture");
        private static readonly ProfilerMarker ResultsMarker = new ProfilerMarker("AirCombat.M03.Results");

        private void EnterFlight()
        {
            using var sample = HandoverMarker.Auto();
            handover = false; visual.localRotation = visualRest;
            flames.SetManeuverFlames(false); flight.PrepareCruiseHandover();
            phase = Phase.Flight;
            statistics?.Begin();
            if (safety.Begin(aircraft.position, out Vector3 stop))
            { Fail(stop, "OPERATION AREA ABANDONED", false, true); return; }
            flight.enabled = true; trigger.enabled = true; cursor.enabled = true;
            hud.gameObject.SetActive(true);
            wave?.Begin();
        }

        private void LateUpdate()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (phase == Phase.Takeoff && handover) { EnterFlight(); return; }
            if (phase != Phase.Flight) return;
            if (!health.IsAlive) { Fail(aircraft.position, "AIRCRAFT LOST", false, false); return; }
            var result = safety.Check(gameObject.scene, aircraft.position,
                cheats == null || !cheats.NoClip, 3.5f, out Vector3 stop);
            if (result == MissionFlightSafety.Result.TerrainImpact)
            { Fail(stop, "TERRAIN IMPACT", true, false); return; }
            if (result == MissionFlightSafety.Result.BoundaryExit)
            { Fail(stop, "OPERATION AREA ABANDONED", false, true); return; }
            if (interceptorStarted && !interceptorResolved)
            {
                interceptorThreats.Tick(Time.time);
                interceptorResolved = interceptors.IsResolved && interceptorThreats.InFlight == 0;
            }
            escort?.TickFire(Time.time, Time.deltaTime);
            if (!Application.isFocused) { landing.Clear(); return; }
            // No normal victory/RTB before actual objectives exist. DEV01 can
            // already exercise the same assisted landing path as M01.
            if (landing.TickApproach(aircraft, visual, flight.CurrentSpeed, EarlyLanding, Time.deltaTime))
            {
                using var sample = LandingMarker.Auto();
                CaptureResults();
                phase = Phase.Landing; boundary.Clear(); StopCombat();
            }
        }

        private void CaptureResults()
        {
            int down = wave != null ? wave.DestroyedCount : 0;
            int total = wave != null ? wave.TargetCount : 0;
            int fighterKills = interceptorStarted && interceptors != null ? interceptors.DestroyedCount : 0;
            var recon = overlord != null ? overlord.ObjectiveState : ObjectiveTargetState.Pending;
            bool reconDown = recon == ObjectiveTargetState.Destroyed;
            // Preview-only report: no production M03 success/optional policy yet.
            results = statistics?.CaptureLanding("M03 / SPARROW INTERCEPTION", false, health,
                down + fighterKills + (escort?.DestroyedCount ?? 0) + (reconDown ? 1 : 0), 0, 0, new[]
                {
                    new SortieObjectiveResult("Intercept incoming drones", down, total,
                        wave == null ? SortieObjectiveOutcome.Unavailable : down == total ?
                            SortieObjectiveOutcome.Complete : SortieObjectiveOutcome.Incomplete, false),
                    new SortieObjectiveResult("Destroy Overlord", reconDown ? 1 : 0, 1,
                        reconDown ? SortieObjectiveOutcome.Complete : recon == ObjectiveTargetState.Escaped ?
                            SortieObjectiveOutcome.Escaped : recon == ObjectiveTargetState.Pending ?
                            SortieObjectiveOutcome.Unavailable : SortieObjectiveOutcome.Incomplete, true),
                    new SortieObjectiveResult("Destroy interceptors", fighterKills, 2,
                        !interceptorStarted ? SortieObjectiveOutcome.Unavailable : fighterKills == 2 ?
                            SortieObjectiveOutcome.Complete : SortieObjectiveOutcome.Incomplete, true)
                });
        }

        private void StopCombat()
        {
            ClearOverlord();
            ClearEscort();
            wave?.Clear();
            interceptors?.Clear();
            if (interceptorThreats != null) interceptorThreats.StopTest();
            flight.enabled = false; trigger.enabled = false; cursor.enabled = false;
            boost.enabled = false; flames.SetManeuverFlames(false);
            missiles.CancelMissiles(); BallisticProjectile.ClearOwned(aircraft, gameObject.scene);
            hud.gameObject.SetActive(false);
        }

        private void Fail(Vector3 stop, string reason, bool terrain, bool edge)
        {
            statistics?.Stop();
            aircraft.position = stop; phase = Phase.Failed; failure = reason;
            boundary.Clear(); landing.Clear(); StopCombat();
            if (terrain)
            {
                if (health.IsAlive) health.ApplyDamage(stop, health.Hp);
                visual.gameObject.SetActive(false); feedback.EmitTerrainCrash(stop);
            }
            else if (!health.IsAlive) feedback.SpawnWreck(health, flight.CurrentSpeed);
            if (edge) MissionPause.TryAcquire(this, MissionPause.Reason.BoundaryFailure);
        }

        public void SetAltitude(float altitude) { } // Campaign altitude is authored.

        private void OnGUI()
        {
            if (!bound || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (phase == Phase.Landed && results != null)
            {
                SortieResultsView.Draw(results);
                return;
            }
            if (phase == Phase.Flight && !showObjectiveDiagnostics) DrawObjectivePanel();
            if (phase == Phase.Flight && wave != null && showObjectiveDiagnostics)
            {
                float width = Mathf.Min(960f, Screen.width - 24f);
                GUI.Box(new Rect((Screen.width - width) * .5f, 12f, width, 30f), wave.Status + (escort != null ? $" | WARDENS {escort.AliveCount}/2" : ""));
                GUI.Box(new Rect((Screen.width - width) * .5f, 42f, width, 25f), SortieTiming);
                string reconStatus = overlord != null ? overlord.ObjectiveStatus + (overlord.IsAlive ? $" / HP {overlord.HitPoints}" : "") :
                    !overlordSpawnAttempted ? "ETA " + Mathf.Max(0f, Mission03WavePreview.SecondWaveAt - sortieTime).ToString("F1") + "s" : "UNAVAILABLE";
                GUI.Box(new Rect((Screen.width - width) * .5f, 67f, width, 25f), "OVERLORD / " + reconStatus + (interceptorAttempted ? " / RESPONSE TRIGGERED" : ""));
                if (interceptorAttempted)
                {
                    float inWidth = Mathf.Min(1050f, Screen.width - 24f);
                    string status = !interceptorStarted ? "IN02 / UNAVAILABLE" :
                        $"{interceptors.Status} | PHASE {interceptorTime:F1}s{(interceptorResolved ? " / COMPLETE" : "")}";
                    GUI.Box(new Rect((Screen.width - inWidth) * .5f, 92f, inWidth, 25f), status);
                }
            }
            string message = phase switch
            {
                Phase.Ready => "PRESS W TO TAKE OFF",
                Phase.Takeoff => "TAKEOFF",
                Phase.Landing => "AUTOPILOT / LANDING",
                Phase.Landed => "LANDING TEST COMPLETE / R TO RETRY",
                Phase.Failed => failure + " / R TO RETRY",
                _ => landing.ApproachVisible ? "ALIGN WITH LANDING CORRIDOR" : null
            };
            if (message == null) return;
            if (messageStyle == null) messageStyle = new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            messageStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height * .025f, 16f, 32f));
            var rect = new Rect(0f, Screen.height * (phase == Phase.Flight ? .085f : .84f), Screen.width, 42f);
            messageStyle.normal.textColor = new Color(.05f, .07f, .09f, .9f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), message, messageStyle);
            messageStyle.normal.textColor = phase == Phase.Failed
                ? new Color(1f, .40f, .32f) : Color.white;
            GUI.Label(rect, message, messageStyle);
        }

        private void DrawObjectivePanel()
        {
            // Preview state only: the final M03 victory / RTB policy is still undecided.
            var incoming = MissionObjectiveRow.Counter("Intercept Sparrows", wave?.DestroyedCount ?? 0, wave?.TargetCount ?? 0,
                wave != null, resolved: wave != null && wave.IsComplete);
            var recon = overlord != null ? MissionObjectiveRow.Target("Destroy Overlord", overlord.ObjectiveState, hp: overlord.IsAlive ? overlord.HitPoints : (int?)null) :
                new MissionObjectiveRow("Destroy Overlord", overlordSpawnAttempted ? MissionObjectiveState.Unavailable : MissionObjectiveState.Pending,
                    overlordSpawnAttempted ? null : $"{Mathf.CeilToInt(Mathf.Max(0f, Mission03WavePreview.SecondWaveAt - sortieTime))}s", true);
            var response = !interceptorAttempted ? default : interceptorStarted && interceptors != null
                ? MissionObjectiveRow.Counter("Destroy interceptors", interceptors.DestroyedCount, 2, true,
                    optional: true, resolved: interceptorResolved)
                : new MissionObjectiveRow("Destroy interceptors", MissionObjectiveState.Unavailable, optional: true);
            MissionObjectivesView.Draw(null, false, incoming, recon, response);
        }

        private void OnDisable()
        {
            statistics?.Stop();
            ClearOverlord();
            overlordEffects?.Reset();
            ClearEscort();
            wave?.Clear();
            interceptors?.Clear();
            if (interceptorThreats != null) interceptorThreats.StopTest();
            MissionRetry.Unregister(this); MissionPause.Release(this);
            boundary?.Clear(); landing?.Clear();
        }
        private void OnDestroy()
        {
            overlordEffects?.Dispose();
            if (hud != null && hud.Marker != null) hud.Marker.BindNavigationTarget(null);
            boundary?.Dispose(); landing?.Dispose();
            if (cursor != null) Destroy(cursor);
        }
    }
}
