using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // AS03: FlightSession owns R and the player reset pose. This is the only
    // encounter/phase owner in M05; the flight laboratory is not present.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public sealed class Mission05Airshow : MonoBehaviour, IFlightSessionEncounter, IPlayerEngineAudioContext
    {
        [SerializeField] private Transform takeoffSpawn, courseStart;
        [Header("M05 / Atlas rendezvous")]
        [SerializeField] private AtlasDocking atlasService;
#if UNITY_EDITOR
        [Tooltip("Editor only: Play/R start after the show, aligned behind Atlas. F6 still retries the actual show.")]
        [SerializeField] private bool skipAirshow;
        [Tooltip("Editor only: Play/R start at the completed Atlas departure. F6 still retries the show.")]
        [SerializeField] private bool startAfterAtlas;
#endif
        [Header("M05 / First combat wave")]
        [SerializeField] private GameObject harrierFighter, harrierBomber;
        [SerializeField] private Transform waveCarrier;
        [SerializeField] private Material gaussCore, gaussTrail;
        [SerializeField, Min(1f)] private float bomberArrivalRadius = 110f;
        [SerializeField, Range(.1f, 1.5f)] private float bomberSpeedRatio = .738f;
        [SerializeField, Min(1f)] private float bomberEvasionRange = 320f;
        [SerializeField, Range(0f, 25f)] private float bomberEvasionAngle = 12f;
        [SerializeField, Min(1f)] private float bomberEvasionPeriod = 5f;
        [Tooltip("Airborne bomber group center this far from the carrier toward the runway.")]
        [SerializeField, Min(0f)] private float bomberCarrierOffset = 150f;
        [SerializeField, Min(1f)] private float fighterLead = 450f;
        [SerializeField, Min(1f)] private float wingSpacing = 110f;
        [Header("M05 / Second combat wave (LAUNCH02)")]
        [SerializeField, Min(0f)] private float secondWaveDelay = 35f;
        [Header("M05 / Friendly strike (STRIKE03)")]
        [SerializeField] private GameObject friendlyStrikeArt;
        [Header("M05 / Carrier AA (CARRIERAA04)")]
        [SerializeField] private CarrierAaLoadout carrierAaLoadout;
        [Header("M05 / Moray combat (hunt profile on Moray prefab)")]
        [SerializeField, Min(1f)] private float morayZoneRadius = 400f;
        [Tooltip("Off = lateral (A), on = fore/aft (B), relative to Lynx at trigger.")]
        [SerializeField] private bool morayForeAft;
        [SerializeField] private GameObject morayPrefab;
        [SerializeField, Min(0f)] private float morayRevealSeconds = 1.25f;
        [SerializeField] private MoraySandboxTuning morayTuning = new MoraySandboxTuning();
        [SerializeField] private MoraySandboxRoundTuning morayRoundTuning = new MoraySandboxRoundTuning();
#if UNITY_EDITOR
        [SerializeField] private bool showMorayDebug = true;
#endif
        private AircraftRadar combatRadar;
        private M05CombatWave combat;
        internal bool CombatStarted => combat != null && combat.Started;
        internal string CombatMapStatus => combat != null ? combat.Status : "COMBAT UNAVAILABLE";
        internal M05MorayReserve MapMorayReserve
        {
            get
            {
#if UNITY_EDITOR
                return showMorayDebug && CombatStarted ? combat.MorayReserve : null;
#else
                return null;
#endif
            }
        }
        internal Vector3? MapMorayGroupCenter(bool bomber) => CombatStarted ? combat.GroupCenter(bomber) : null;
        internal Transform MapCarrier => CombatStarted ? waveCarrier : null;
        internal int MapMorayCount => CombatStarted ? combat.MapMorayCount : 0;
        internal string MorayMapStatus => CombatStarted ? $"MORAY {combat.MorayDown}/4 DOWN | {combat.MoraySpawned}/4 SPAWNED" : "";
        internal bool TryGetMapMoray(int index, out Vector3 position, out bool exposed)
        {
            position = default; exposed = false;
            return CombatStarted && combat.TryGetMapMoray(index, out position, out exposed, MapMorayReserve != null);
        }
        internal int MapHarrierCount => CombatStarted ? combat.MapAircraftCount : 0;
        internal string MapStrikeStatus => CombatStarted ? combat.StrikeStatus : "";
        internal string MapCarrierAaStatus => CombatStarted ? combat.CarrierAaStatus : "";
        internal bool TryGetMapCarrierAa(int index,out Vector3 position,out float radius)
        {
            position=default; radius=0f;
            return CombatStarted && combat.TryGetMapCarrierAa(index,out position,out radius);
        }
        internal bool TryGetMapStrike(int index,out Vector3 position,out Vector3 forward)
        {
            position=forward=default;
            return CombatStarted && combat.TryGetMapStrike(index,out position,out forward);
        }
        internal bool TryGetMapHarrier(int index, out Vector3 position, out Vector3 forward, out bool bomber)
        {
            if (CombatStarted) return combat.TryGetMapAircraft(index, out position, out forward, out bomber);
            position = forward = default; bomber = false;
            return false;
        }
        private bool debugShowSkipped;
        internal Transform MapAtlas => atlasService ? atlasService.MapAircraft : null;
        [Header("Shared mission systems")]
        [SerializeField] private CombatHud hud;
        [SerializeField] private Renderer mapGround;
        [SerializeField] private MeshFilter mapWater;
        [SerializeField] private Transform mapRunway;
        [SerializeField] private Rect operationBounds = new Rect(-2000f, -2000f, 4000f, 4000f);
        public Renderer MapGround => mapGround;
        public MeshFilter MapWater => mapWater;
        public Transform MapRunway => mapRunway;
        public Transform MapStart => courseStart;
        public Rect OperationBounds => operationBounds;
        public float CruiseAltitude => courseStart ? courseStart.position.y : 78f;
        internal MissionBoundaryGuard Boundary => boundary;
        internal AirshowCourse MapCourse => CombatStarted ? null : course;
        internal string MapPhase => phase == Phase.Failed ? "FAILED" : phase == Phase.Succeeded ? "SUCCESS" : CombatStarted ? "DEFEND AIRFIELD" : phase.ToString().ToUpperInvariant();
        internal string MapBalloonStatus => debugShowSkipped ? "NOT SCORED (DEBUG)" : (exhibition?.Status ?? "BALLOONS 0/8");
        internal string CourseTimeHeadline
        {
            get
            {
                if (course == null) return "COURSE | 0/93";
                if (debugShowSkipped) return "AIRSHOW SKIPPED (DEBUG)";
                if (course.Complete) return $"FINISH | RESULT {course.AdjustedTime:F2}s";
                string warning = course.Outside ? $"  OUT ×{course.OutsideTimeMultiplier:0.##}" : "";
                return $"COURSE | {course.NextSection}/{course.SectionCount} | ACTUAL {course.ActualTime:F2}s{warning}";
            }
        }
        internal string CourseTimeBreakdown
        {
            get
            {
                if (course == null || debugShowSkipped) return "";
                string penalty = $"PENALTY +{course.OutsidePenalty:F2}s (OUT {course.OutsideSeconds:F2}s)";
                return course.Complete ? $"ACTUAL {course.ActualTime:F2}s | {penalty}" : penalty;
            }
        }
        internal Vector3? ApproachNavigationTarget => bound && isActiveAndEnabled && phase == Phase.Approach && !course.Started
            ? (Vector3?)ApproachPoint : null;
        internal Vector3? RecoveryNavigationTarget => bound && isActiveAndEnabled && phase == Phase.Show && recovery != Recovery.None
            ? recoveryTarget : (Vector3?)null;
        internal Vector3? NavigationTarget => ApproachNavigationTarget ?? RecoveryNavigationTarget ??
            (phase == Phase.Complete && atlasService && !CombatStarted ? atlasService.MissionNavigationTarget : null);
        [SerializeField] private TextAsset referenceGzip, referenceCommands, balloonLayout;
        [SerializeField, Range(1f, 85f)] private float entryHeadingTolerance = 15f;
        // Explicit asset dependencies for the shared runtime Shader.Find calls.
        [SerializeField] private Shader[] showShaders;
        private enum Phase { Ready, Takeoff, Approach, Show, Complete, Failed, Succeeded }
        private enum Recovery { None, Setup, Gate }
        private Phase phase;
        private Recovery recovery;
        private Vector3 recoveryTarget;
        private const float Roll = 2.2f, Climb = 2.5f, Pitch = 18f;
        private const float BriefingSeconds = 7f, ApproachNoticeSeconds = 3.5f;
        private const float ApproachSetupDistance = 140f, ApproachSetupRadius = 42f;
        private const float RecoverySetupDistance = 36f, RecoveryInboundDepth = 14f, RecoveryMissDepth = 5f;
        private bool approachAligned;
        private float guidanceUntil, entryRejectionUntil;
        private FlightController flight;
        private Afterburner fuel;
        private PlayerWeaponTrigger weapons;
        private AfterburnerVfx flames;
        private ArcadeCameraFollow follow;
        private PlayerHitPoints health;
        private MissionCheats cheats;
        private MissionBoundaryGuard boundary;
        private MissionFlightSafety safety;
        private CombatHitFeedback feedback;
        private string failure;
        private Camera view;
        private Quaternion visualRest;
        private ScriptedTakeoff takeoff;
        private AirshowCourse course;
        private AirshowCourseVisuals visuals;
        private AirshowExhibition exhibition;
        private AirshowEntryPresentation entry;
        private bool bound;
        private enum StoryState { Unavailable, Pending, Playing, Finished, Skipped, Failed }
        private StoryState storyState;
#if UNITY_EDITOR
        private M05CarrierOpeningReview storyReview;
        private bool restoreStoryHud;
#endif
#if UNITY_EDITOR
        private const float QuickRetryDistance = 100f;
        private AirshowReplayCursor qaReplay;
        private bool qaProbe, qaFired;
#endif
        public string DebugStatus => course == null ? "M05 / UNBOUND" : $"M05 / {phase} | {course.Status}";
        public FlightController EngineAudioFlight => flight;
        public PlayerEnginePhase EngineAudioPhase => !bound || !isActiveAndEnabled ? PlayerEnginePhase.Silent : phase switch
        {
            Phase.Ready => PlayerEnginePhase.Ready,
            Phase.Takeoff => PlayerEnginePhase.Takeoff,
            Phase.Failed or Phase.Succeeded => PlayerEnginePhase.Silent,
            Phase.Complete when atlasService && atlasService.MissionEngineSilent => PlayerEnginePhase.Silent,
            _ => PlayerEnginePhase.Flight
        };

#if UNITY_EDITOR
        public void ConfigureAtlasForAuthoring(AtlasDocking service)
        {
            atlasService = service;
            skipAirshow = true; // First installation is a dedicated rendezvous test.
        }

        public void ConfigureSharedForAuthoring(CombatHud display, Renderer ground, MeshFilter water, Transform runway)
        {
            hud = display; mapGround = ground; mapWater = water; mapRunway = runway;
        }

        public void ConfigureForAuthoring(Transform spawn, Transform start, TextAsset telemetry,
            TextAsset commands, TextAsset balloons, Shader[] shaders)
        {
            takeoffSpawn = spawn; courseStart = start;
            referenceGzip = telemetry; referenceCommands = commands; balloonLayout = balloons;
            showShaders = shaders;
            // Fail the binding pass before saving if the imported pair is invalid.
            ReadReference();
        }
#endif
        private static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        }

        private AirshowRunResult ReadReference()
        {
            if (!referenceGzip || !referenceCommands || !balloonLayout)
                throw new InvalidDataException("AS03: missing serialized Staircase assets.");
            using var source = new MemoryStream(referenceGzip.bytes, false);
            using var gzip = new GZipStream(source, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip, Encoding.UTF8);
            var result = JsonUtility.FromJson<AirshowRunResult>(reader.ReadToEnd());
            // Git on Windows may normalize text line endings. Accept only the
            // exact command bytes, or the LF/CRLF representations of that text.
            string lf = referenceCommands.text.Replace("\r\n", "\n");
            bool matches = result != null && !string.IsNullOrEmpty(result.inputHash) &&
                (string.Equals(result.inputHash, Hash(referenceCommands.bytes), StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(result.inputHash, Hash(Encoding.UTF8.GetBytes(lf)), StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(result.inputHash, Hash(Encoding.UTF8.GetBytes(lf.Replace("\n", "\r\n"))), StringComparison.OrdinalIgnoreCase));
            if (!matches) throw new InvalidDataException("AS03: telemetry does not match the committed reference commands.");
            return result;
        }

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar radar,
            PlayerHitPoints playerHealth, float halfExtent)
        {
            combatRadar = radar;
            flight = aircraft.GetComponent<FlightController>();
            fuel = aircraft.GetComponent<Afterburner>();
            weapons = aircraft.GetComponent<PlayerWeaponTrigger>();
            health = playerHealth;
            view = camera;
            follow = camera.GetComponent<ArcadeCameraFollow>();
            if (!flight || !flight.Visual || !fuel || !weapons || !takeoffSpawn || !courseStart || !follow)
                throw new InvalidOperationException("AS03: incomplete flight/session binding.");
            if (Vector3.Distance(flight.transform.position, takeoffSpawn.position) > .05f ||
                Quaternion.Angle(flight.transform.rotation, takeoffSpawn.rotation) > .05f)
                throw new InvalidOperationException("AS03: saved player pose must match the runway spawn.");
            if (Quaternion.Angle(courseStart.rotation, Quaternion.identity) > .05f)
                throw new InvalidOperationException("AS03: Staircase start anchor was rotated.");
            flight.enabled = false;
            weapons.enabled = false;
            // The common cheat component is enabled on the saved player instance.
            // Its flags are editor-only; combat remains disabled independently.
            cheats = aircraft.GetComponent<MissionCheats>();
            visualRest = flight.Visual.localRotation;
            flames = flight.Visual.GetComponent<AfterburnerVfx>();
            takeoff = new ScriptedTakeoff(flight.transform, flight.Visual, takeoffSpawn.position,
                takeoffSpawn.rotation, visualRest);
            try
            {
                course = new AirshowCourse(flight, ReadReference(), 12f, 28f, 1.5f, 3f,
                    new Pose(courseStart.position, courseStart.rotation), waitForStart: true, saveDiagnostics: false,
                    entryHeadingTolerance: entryHeadingTolerance, translateReference: true);
                if (course.SectionCount != 93) throw new InvalidDataException("AS03: expected 93 Staircase gates.");
                visuals = new AirshowCourseVisuals(transform, course, AirshowCourseStyle.RibbonVector);
                exhibition = AirshowExhibition.CreateFromJson(transform, flight, course, balloonLayout.text,
                    courseStart.position.y, 5.5f, 36f, 135f, 2f, 2f, usePulse: true);
                entry = new AirshowEntryPresentation(transform, courseStart, course.EffectiveHalfWidth);
                boundary = new MissionBoundaryGuard(transform, operationBounds, 250f, 100f);
                safety = new MissionFlightSafety(boundary);
                if (atlasService)
                    atlasService.BindMission(aircraft, camera, radar, playerHealth, halfExtent, CruiseAltitude);
                bound = true;
            }
            catch
            {
                DisposeShow();
                throw;
            }
        }

        private void Start()
        {
            if (!bound) return;
            feedback = GetComponent<CombatHitFeedback>();
            if (!feedback) feedback = gameObject.AddComponent<CombatHitFeedback>();
            feedback.Bind(view, mapGround ? mapGround.GetComponent<MeshFilter>() : null);
            feedback.Track(health, true);
            if (atlasService && harrierFighter && harrierBomber && gaussCore && gaussTrail && mapRunway && mapGround && waveCarrier)
                combat = new M05CombatWave(this, flight, weapons, health, view, combatRadar, feedback, hud,
                    mapGround.GetComponent<Collider>(), mapRunway, waveCarrier, harrierFighter, harrierBomber, gaussCore, gaussTrail);
            else Debug.LogError("M05 COMBAT01: missing combat references. Run M05CombatAuthoring.Install in Edit Mode.", this);
            if (hud)
            {
                hud.BindOperationBoundary(boundary);
                TerrainCollisionWarning.Create(hud.transform, flight, view);
                hud.BindNavigationTarget(() => NavigationTarget);
                hud.BindPrimaryWeaponStatus(exhibition);
            }
            Restart();
        }

        public void Restart() => ResetAttempt(null);

        private void ResetAttempt(Pose? airborneStart)
        {
            if (!bound) return;
#if UNITY_EDITOR
            CancelStory();
            storyState = StoryState.Pending;
            StopQa();
#else
            storyState = StoryState.Unavailable;
#endif
            MissionPause.Release(this);
            combat?.Reset();
            boundary.Clear();
            failure = null;
            debugShowSkipped = false;
            phase = Phase.Ready;
            approachAligned = false;
            recovery = Recovery.None;
            entryRejectionUntil = 0f;
            guidanceUntil = Time.time + BriefingSeconds;
            flight.enabled = false;
            flight.SetInputSource(null);
            flight.SetManualDrive(false);
            weapons.enabled = false;
            flight.transform.SetPositionAndRotation(takeoffSpawn.position, takeoffSpawn.rotation);
            feedback?.ResetEffects();
            flight.Visual.gameObject.SetActive(true);
            flight.Visual.localRotation = visualRest;
            if (flames) flames.SetManeuverFlames(false);
            fuel.RestoreForRetry();
            flight.PrepareCruiseHandover();
            if (health) health.ResetHealth();
            takeoff.ResetTimer();
            course.Restart();
            visuals.Reset(0f);
            exhibition.Restart();
            entry.Reset();
            if (hud) hud.BindPrimaryWeaponStatus(exhibition);
#if UNITY_EDITOR
            if (atlasService) atlasService.ResetMission(waitForStory: true);
#else
            // C05d currently loads editor-only art. Preserve the pre-existing
            // non-editor service test; never report its story as completed.
            if (atlasService) atlasService.ResetMission();
#endif
            if (airborneStart.HasValue)
            {
                var pose = airborneStart.Value;
                flight.transform.SetPositionAndRotation(pose.position, pose.rotation);
                EnterApproach();
            }
#if UNITY_EDITOR
            else if (startAfterAtlas && atlasService && combat != null)
            {
                var pose = atlasService.DebugCompleteMissionRelease();
                flight.transform.SetPositionAndRotation(pose.position, pose.rotation);
                EnterApproach();
                if (phase != Phase.Failed)
                {
                    debugShowSkipped = true;
                    course.MarkCompleteForDebug();
                    storyState = StoryState.Skipped;
                    phase = Phase.Complete;
                    BeginPostShowService();
                    BeginCombat();
                }
            }
            else if (skipAirshow && atlasService)
            {
                var pose = atlasService.DebugApproachPose();
                flight.transform.SetPositionAndRotation(pose.position, pose.rotation);
                EnterApproach();
                if (phase != Phase.Failed)
                {
                    debugShowSkipped = true;
                    course.MarkCompleteForDebug();
                    phase = Phase.Complete;
                    BeginPostShowService();
                }
            }
            else if (cheats && cheats.SkipTakeoff)
            {
                takeoff.PlaceAtEnd(flight.CruiseSpeed, Roll, Climb, CruiseAltitude);
                EnterApproach();
            }
#endif
            follow.SnapToAircraft();
        }

        public void SetAltitude(float altitude) { } // no lab height switching in M05

        private void BeginTakeoff()
        {
            phase = Phase.Takeoff;
            if (flames) flames.SetManeuverFlames(true);
        }

        private void EnterApproach()
        {
            flight.Visual.localRotation = visualRest;
            if (flames) flames.SetManeuverFlames(false);
            flight.PrepareCruiseHandover();
            // ScriptedTakeoff does not emit FlightStepped. Reset the sweep origin
            // at its real end, never sweep from the runway across the show gate.
            course.Restart();
            phase = Phase.Approach;
            entryRejectionUntil = 0f;
            if (safety.Begin(flight.transform.position, out Vector3 stop))
            { Fail(stop, "OPERATION AREA ABANDONED", false, true); return; }
            guidanceUntil = Time.time + ApproachNoticeSeconds;
            UpdateApproachNavigation();
            entry.UpdateApproach(flight.transform.position, flight.transform.forward, 0f);
            flight.enabled = true;
            exhibition.TickFlight(0f, false);
        }

        private void LateUpdate()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene) ||
                MissionPause.IsVisualReviewPausedFor(gameObject.scene)) return;
            var keys = Keyboard.current;
            bool focused = Application.isFocused;
            // FlightSession.Update already handled R; do not launch or fire on
            // the reset frame, even if W/LMB are pressed simultaneously.
            if (focused && keys != null && keys.rKey.wasPressedThisFrame) return;
#if UNITY_EDITOR
            // M05-only debug shortcut. Keep R owned by FlightSession.
            if (focused && keys != null && keys.f6Key.wasPressedThisFrame && cheats && cheats.isActiveAndEnabled)
            { QuickRetry(); return; }
#endif
            float dt = Time.deltaTime;
            if (phase == Phase.Failed || dt <= 0f) return;
            if (phase == Phase.Succeeded) { combat?.TickSuccessVisual(dt); return; }
#if UNITY_EDITOR
            // Skip Takeoff enters Approach directly; keep both isolated QA
            // shortcuts accessible before the real start gate has been crossed.
            if (qaReplay == null && (phase == Phase.Ready || (phase == Phase.Approach && !course.Started)) &&
                focused && keys != null && (keys.f7Key.wasPressedThisFrame || keys.f8Key.wasPressedThisFrame))
            { BeginQa(keys.f7Key.wasPressedThisFrame); return; }
#endif
            if (phase == Phase.Ready)
            {
                if (focused && keys != null && keys.wKey.wasPressedThisFrame) BeginTakeoff();
                return;
            }
            if (phase == Phase.Takeoff)
            {
                if (takeoff.Tick(dt, flight.CruiseSpeed, Roll, Climb, courseStart.position.y, Pitch)) EnterApproach();
                return; // no extra flight displacement on the handover frame
            }
#if UNITY_EDITOR
            bool wasQa = qaReplay != null;
            if (wasQa) TickQa(dt);
#else
            const bool wasQa = false;
#endif
            // Free flight after the result is still subject to the same
            // operation boundary. The completed score itself never changes.
            if (phase == Phase.Failed || (!wasQa && !CheckSafety())) return;
            if (phase == Phase.Complete && atlasService)
            {
#if UNITY_EDITOR
                TryStartStory();
#endif
                if (atlasService.MissionReleased && !CombatStarted) BeginCombat();
                if (phase == Phase.Failed) return;
                if (CombatStarted)
                {
                    if (combat.Tick(dt))
                        Fail(flight.transform.position, "AIRFIELD REACHED BY BOMBER / MISSION FAILED", false, false);
                    else if (!health.IsAlive)
                        Fail(flight.transform.position, "AIRCRAFT LOST", false, false);
                    else if (combat.StrikeFailed)
                        Fail(flight.transform.position,"FRIENDLY STRIKE LOST / BRIDGE INTACT",false,false);
                    else if (combat.Succeeded) FinishStrike();
                }
                return;
            }
            var mouse = Mouse.current;
            // QA advances the same projectile in each fixed replay step; never
            // advance it again by the outer frame delta or accept manual LMB.
            if (!wasQa) exhibition.TickFlight(dt, focused && mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (phase == Phase.Complete) return;
            if (phase == Phase.Approach)
            {
                if (course.Started)
                {
                    phase = Phase.Show;
                    entry.BeginShow();
                    Debug.Log($"AS03: start crossed; course clock {course.ActualTime:F3}s (post-crossing fraction only).", this);
                }
                else
                {
                    if (course.TakeEntryHeadingRejection())
                        entryRejectionUntil = Time.time + ApproachNoticeSeconds;
                    UpdateApproachNavigation();
                    entry.UpdateApproach(flight.transform.position, flight.transform.forward, dt);
                }
            }
            if (phase == Phase.Show)
            {
                UpdateRecoveryNavigation();
                entry.UpdateRecovery(course, recovery != Recovery.None);
                entry.UpdateShow(dt);
            }
            visuals.Refresh(Time.unscaledDeltaTime, entry.Reveal);
            if (course.Complete)
            {
                phase = Phase.Complete;
#if UNITY_EDITOR
                StopQa();
#endif
                Debug.Log($"AS03 COMPLETE: {course.Status} | actual {course.ActualTime:F4}s | outside {course.OutsideSeconds:F4}s | {exhibition.Status}", this);
                BeginPostShowService();
            }
        }

        private void BeginPostShowService()
        {
            if (!atlasService) return;
            recovery = Recovery.None;
            entry.Reset();
            visuals.Reset(0f);
            exhibition.SuspendFlightWeapon();
            if (hud) hud.BindPrimaryWeaponStatus(null);
            atlasService.EnableMissionCapture();
        }

        private void BeginCombat()
        {
            if (CombatStarted || phase == Phase.Failed) return;
            if (combat == null)
            { Fail(flight.transform.position, "COMBAT LOADOUT UNAVAILABLE", false, false); return; }
            if (!combat.Begin(CruiseAltitude, operationBounds, bomberCarrierOffset, fighterLead,
                wingSpacing, bomberSpeedRatio, bomberArrivalRadius,
                bomberEvasionRange, bomberEvasionAngle, bomberEvasionPeriod, mapWater, morayZoneRadius, morayForeAft,
                morayPrefab, morayTuning, morayRoundTuning, morayRevealSeconds, secondWaveDelay, friendlyStrikeArt, gaussTrail, carrierAaLoadout))
                Fail(flight.transform.position, "COMBAT SETUP INVALID / CHECK CONSOLE", false, false);
        }

#if UNITY_EDITOR
        private void TryStartStory()
        {
            if (storyState != StoryState.Pending || !atlasService.MissionWaitingForStory) return;
            // The accepted C05d review host is installed on M05 Play by its
            // existing editor-only scene initializer. No scene rebuild or new prefab.
            foreach (var candidate in FindObjectsByType<M05CarrierOpeningReview>())
                if (candidate.gameObject.scene == gameObject.scene)
                { storyReview = candidate; break; }
            storyState = StoryState.Playing;
            if (!storyReview || !storyReview.TryBeginMissionStory(StoryEnded))
            {
                storyReview = null;
                storyState = StoryState.Failed;
                Debug.LogError("M05 story: could not start accepted storyboard. R retries; release remains locked.", this);
                return;
            }
            restoreStoryHud = hud && hud.gameObject.activeSelf;
            if (restoreStoryHud) hud.gameObject.SetActive(false);
        }

        private void StoryEnded(bool completed, bool skipped)
        {
            storyReview = null;
            RestoreStoryHud();
            if (storyState != StoryState.Playing) return;
            if (!completed || !atlasService || !atlasService.AuthorizeMissionRelease())
            {
                storyState = StoryState.Failed;
                Debug.LogError("M05 story: interrupted or release authorization failed. R retries.", this);
                return;
            }
            storyState = skipped ? StoryState.Skipped : StoryState.Finished;
            // Install weapons before the belly opens; the trigger stays disabled
            // until the actual manual handoff.
            combat?.Equip();
            Debug.Log(skipped ? "M05 story skipped (debug); release authorized." :
                "M05 story complete; release authorized.", this);
        }

        private void RestoreStoryHud()
        {
            if (restoreStoryHud && hud && hud.gameObject.scene.isLoaded) hud.gameObject.SetActive(true);
            restoreStoryHud = false;
        }

        private void CancelStory()
        {
            var active = storyReview;
            storyReview = null;
            if (active) active.CancelMissionStory();
            RestoreStoryHud();
        }
#endif

        private bool CheckSafety()
        {
            if (!health.IsAlive)
            { Fail(flight.transform.position, "AIRCRAFT LOST", false, false); return false; }
            var result = safety.Check(gameObject.scene, flight.transform.position,
                !cheats || !cheats.NoClip, 3.5f, out Vector3 stop);
            if (result == MissionFlightSafety.Result.TerrainImpact)
            { Fail(stop, "TERRAIN IMPACT", true, false); return false; }
            if (result == MissionFlightSafety.Result.BoundaryExit)
            { Fail(stop, "OPERATION AREA ABANDONED", false, true); return false; }
            return true;
        }

        private void FinishStrike()
        {
            phase=Phase.Succeeded;
            flight.enabled=false; weapons.enabled=false;
            fuel.Tick(false,0f);
            if (flames) flames.SetManeuverFlames(false);
            if (atlasService) atlasService.HaltMission();
            boundary.Clear();
            // Keep the accepted bridge wreck and final objective state until R.
            Debug.Log("M05 STRIKE03: MISSION SUCCESS / R RETRY",this);
        }

        private void Fail(Vector3 stop, string reason, bool terrain, bool edge)
        {
            flight.transform.position = stop;
            phase = Phase.Failed; failure = reason;
            combat?.Stop();
            if (atlasService) atlasService.HaltMission();
#if UNITY_EDITOR
            CancelStory();
            StopQa();
#endif
            flight.enabled = false; weapons.enabled = false;
            fuel.Tick(false, 0f);
            if (flames) flames.SetManeuverFlames(false);
            boundary.Clear();
            entry.Reset();
            visuals.Reset(0f);
            exhibition.SuspendFlightWeapon();
            if (terrain)
            {
                if (health.IsAlive) health.ApplyDamage(stop, health.Hp);
                flight.Visual.gameObject.SetActive(false);
                feedback?.EmitTerrainCrash(stop);
            }
            else if (!health.IsAlive) feedback?.SpawnWreck(health, flight.CurrentSpeed);
            if (edge) MissionPause.TryAcquire(this, MissionPause.Reason.BoundaryFailure);
            Debug.Log("AS04: " + reason, this);
        }

#if UNITY_EDITOR
        private void QuickRetry()
        {
            ResetAttempt(new Pose(courseStart.position - courseStart.forward * QuickRetryDistance, courseStart.rotation));
        }

        // Explicit isolated QA entry, before course start. Never used by W launch
        // or manual approach. Start on the exact reference plane; the first
        // positive flight step must still satisfy the shared entry condition.
        private void BeginQa(bool probe)
        {
            var steps = JsonUtility.FromJson<AirshowFlightRun>(referenceCommands.text).Expand();
            qaReplay = new AirshowReplayCursor(steps);
            qaProbe = probe; qaFired = false;
            flight.transform.SetPositionAndRotation(courseStart.position, courseStart.rotation);
            flight.Visual.localRotation = visualRest;
            fuel.RestoreForRetry();
            exhibition.Restart();
            EnterApproach();
            flight.SetManualDrive(true);
            follow.SnapToAircraft();
            Debug.Log("AS03 QA: isolated airborne reference start (not the normal launch path).", this);
        }

        private void TickQa(float dt)
        {
            if (qaReplay == null) return;
            qaReplay.AddFrameTime(dt);
            while (qaReplay != null && qaReplay.TryTakeDue(out var command))
            {
                flight.StepManual(command.Input, command.duration);
                if (!CheckSafety()) return;
                // UX03: the B1 pulse takes about .27 s on the reference line.
                // Fire on the same reference sample and integrate its flight in
                // the following manual steps, not by an instant score shortcut.
                bool fire = qaProbe && !qaFired && course.ActualTime >= 1.478f;
                if (fire) qaFired = true;
                exhibition.TickFlight(command.duration, fire);
                if (course.Complete || qaReplay.Finished || (qaProbe && course.ActualTime >= 1.95f))
                {
                    if (!qaProbe && !course.Complete)
                        Debug.LogError("AS03 QA: reference input ended before the final gate.", this);
                    if (qaProbe)
                    {
                        Debug.Log("AS07 QA B1: " + exhibition.Status + " | " + exhibition.WeaponStatus, this);
                        Debug.Log("AS03 QA: manual control; deliberately leave the corridor and rejoin the current gate.", this);
                    }
                    StopQa();
                }
            }
        }

        private void StopQa()
        {
            qaReplay = null; qaProbe = qaFired = false;
            if (flight) flight.SetManualDrive(false);
        }
#endif

        private void OnGUI()
        {
            if (!bound || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (storyState == StoryState.Playing) return;
            entry.DrawGo();
            if (phase == Phase.Failed)
            {
                MissionObjectivesView.Draw(failure + " / R RETRY", true,
                    CombatStarted ? combat.CheckpointClock : default);
                return;
            }

            if (CombatStarted)
            {
                string combatInstruction=phase == Phase.Succeeded ? "MISSION SUCCESS / R RETRY" : combat.WaveCleared ? "STRIKE SUPPORT" : "DEFEND AIRFIELD / STRIKE SUPPORT";
                MissionObjectivesView.Draw(combatInstruction,false, combat.BomberObjective, combat.FighterObjective,
                    combat.MorayObjective, combat.CarrierAaObjective, combat.StrikeObjective, combat.BridgeObjective, combat.CheckpointClock);
                return;
            }

            var courseState = debugShowSkipped ? MissionObjectiveState.Skipped : course.Complete ? MissionObjectiveState.Complete :
                course.Started ? MissionObjectiveState.Active : MissionObjectiveState.Pending;
            string courseValue = debugShowSkipped ? "DEBUG" : course.Complete ? $"{course.AdjustedTime:F2}s" :
                $"{course.NextSection}/{course.SectionCount}";
            var show = new MissionObjectiveRow("Complete airshow", courseState, courseValue);
            var balloonState = debugShowSkipped ? MissionObjectiveState.Skipped :
                exhibition.ScoredHits == exhibition.ScoringTargetCount ? MissionObjectiveState.Complete :
                course.Complete ? MissionObjectiveState.Incomplete : course.Started ? MissionObjectiveState.Active : MissionObjectiveState.Pending;
            var balloons = new MissionObjectiveRow("Pop balloons", balloonState, debugShowSkipped ? null :
                $"{exhibition.ScoredHits}/{exhibition.ScoringTargetCount}  -{exhibition.ScoredBonus:F0}s", true);

            bool postShow = phase == Phase.Complete;
            bool atlasAvailable = atlasService && atlasService.MissionObjectiveAvailable;
            bool docked = atlasAvailable && atlasService.MissionDocked;
            bool released = atlasAvailable && atlasService.MissionReleased;
            var dock = postShow ? new MissionObjectiveRow("Dock with Atlas", !atlasAvailable ? MissionObjectiveState.Unavailable :
                docked ? MissionObjectiveState.Complete : MissionObjectiveState.Active) : default;
            var cinematicState = storyState switch
            {
                StoryState.Pending => MissionObjectiveState.Pending,
                StoryState.Playing => MissionObjectiveState.Active,
                StoryState.Finished => MissionObjectiveState.Complete,
                StoryState.Skipped => MissionObjectiveState.Skipped,
                StoryState.Failed => MissionObjectiveState.Failed,
                _ => MissionObjectiveState.Unavailable
            };
            var cinematic = docked ? new MissionObjectiveRow("Attack cinematic", cinematicState,
                storyState == StoryState.Unavailable ? "EDITOR ONLY" : null) : default;
            var release = docked ? new MissionObjectiveRow("Release from Atlas", released ? MissionObjectiveState.Complete :
                atlasService.MissionReleaseStarted ? MissionObjectiveState.Active : MissionObjectiveState.Pending) : default;

            string instruction;
            if (phase == Phase.Ready)
                instruction = Time.time < guidanceUntil ? "W takeoff. Follow cyan marker; enter course from south." : "W takeoff  |  TAB map";
            else if (phase == Phase.Takeoff) instruction = "TAKEOFF";
            else if (phase == Phase.Approach)
                instruction = ApproachGuidance() + "\n" + (Time.time < entryRejectionUntil ? "ALIGN WITH THE START GATE" : "Time starts at entry") + " | LMB practice (no credit)";
            else if (phase == Phase.Show)
            {
                instruction = ShowGuidance() + $"\nACTUAL {course.ActualTime:F2}s | PENALTY +{course.OutsidePenalty:F2}s";
                if (course.Outside) instruction += $" | OUT ×{course.OutsideTimeMultiplier:0.##}";
                if (!string.IsNullOrEmpty(exhibition.ShotFeedback)) instruction += " | " + exhibition.ShotFeedback;
            }
            else
            {
                instruction = released ? "FLIGHT CONTROL RESTORED" : atlasAvailable ? atlasService.MissionStatus : "Exhibition finished — free flight";
                if (storyState == StoryState.Failed) instruction = "CUTSCENE FAILED / R RETRY";
                if (debugShowSkipped) instruction += "\nR retry rendezvous | F6 retry show";
                else instruction += $"\nACTUAL {course.ActualTime:F2}s | PENALTY +{course.OutsidePenalty:F2}s";
            }
            MissionObjectivesView.Draw(instruction, phase == Phase.Show && course.Outside, show, balloons, dock, cinematic, release);
        }

        private Vector3 ApproachSetup => courseStart.position - courseStart.forward * ApproachSetupDistance;
        private Vector3 ApproachPoint => approachAligned ? courseStart.position : ApproachSetup;

        private void UpdateApproachNavigation()
        {
            Vector3 position = flight.transform.position;
            Vector3 fromEntry = position - courseStart.position;
            float along = Vector3.Dot(fromEntry, courseStart.forward);
            if (along >= 0f)
            {
                // A missed pass sends the pilot back to the inbound side.
                approachAligned = false;
                return;
            }
            if (approachAligned) return;

            Vector3 heading = flight.transform.forward;
            float forward = Vector3.Dot(heading, courseStart.forward);
            Vector3 toSetup = ApproachSetup - position;
            toSetup.y = 0f;
            if (forward > -.15f && toSetup.sqrMagnitude <= ApproachSetupRadius * ApproachSetupRadius)
            {
                approachAligned = true;
                return;
            }
            // A pilot already lined up can fly straight in. The setup point is guidance only.
            if (!course.IsEntryHeadingAligned(heading)) return;
            float crossingOffset = Vector3.Dot(fromEntry, courseStart.right) -
                along * Vector3.Dot(heading, courseStart.right) / forward;
            approachAligned = Mathf.Abs(crossingOffset) <= course.HalfWidth;
        }

        private string ApproachGuidance()
        {
            string instruction = approachAligned ? "FLY NORTH THROUGH ENTRY" : "LINE UP SOUTH OF ENTRY";
            return NavigationGuidance(ApproachPoint, instruction);
        }

        private void UpdateRecoveryNavigation()
        {
            if (!course.MissedActiveGate || course.Complete)
            {
                recovery = Recovery.None;
                return;
            }

            var section = course.Section(course.NextSection);
            var gate = section[section.Length - 1];
            float depth = Vector3.Dot(flight.transform.position - gate.position, gate.Forward);
            // The plane miss is latched by the course. Wait until the aircraft
            // is clearly past it, and use separate thresholds for the return.
            if (depth >= RecoveryMissDepth && (recovery != Recovery.None || course.Outside))
                recovery = Recovery.Setup;
            else if (recovery == Recovery.Setup && depth <= -RecoveryInboundDepth)
                recovery = Recovery.Gate;

            if (recovery == Recovery.Setup) recoveryTarget = course.RecoveryApproach(RecoverySetupDistance);
            else if (recovery == Recovery.Gate) recoveryTarget = gate.position;
        }

        private string ShowGuidance()
        {
            if (recovery == Recovery.None) return course.Guidance;
            string instruction = recovery == Recovery.Setup
                ? $"SET UP FOR GATE {course.NextSection + 1}"
                : $"REJOIN GATE {course.NextSection + 1}";
            return NavigationGuidance(recoveryTarget, instruction);
        }

        private string NavigationGuidance(Vector3 target, string instruction)
        {
            Vector3 aim = target - flight.transform.position;
            aim.y = 0f;
            float angle = Vector3.SignedAngle(flight.transform.forward, aim, Vector3.up);
            string bearing = angle < -5f ? $"LEFT {Mathf.Abs(angle):F0}°" : angle > 5f ? $"RIGHT {angle:F0}°" : "AHEAD";
            return $"{instruction}  |  {aim.magnitude:F0}u  |  {bearing}";
        }

        private void DisposeShow()
        {
            exhibition?.Dispose(); exhibition = null;
            visuals?.Dispose(); visuals = null;
            course?.Dispose(); course = null;
            entry?.Dispose(); entry = null;
        }

        private void OnDisable()
        {
            combat?.Stop();
            if (atlasService) atlasService.HaltMission();
#if UNITY_EDITOR
            CancelStory();
#endif
            MissionPause.Release(this);
            boundary?.Clear();
            entry?.Reset();
            exhibition?.SuspendFlightWeapon();
        }

        private void OnDestroy()
        {
            combat?.Dispose(); combat = null;
            if (hud)
            {
                hud.BindNavigationTarget(null);
                hud.BindPrimaryWeaponStatus(null);
            }
            boundary?.Dispose();
#if UNITY_EDITOR
            StopQa();
#endif
            DisposeShow();
        }
    }
}
