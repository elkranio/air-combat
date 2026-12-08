using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // SERVICE03/04: shared airborne service controller. FlightSession owns the
    // sandbox lifecycle; M05 owns mission lifecycle and only enables capture after FINISH.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(90)] // after FlightController.Update, before camera LateUpdate
    public sealed class AtlasDocking : MonoBehaviour, IFlightSessionEncounter, IPlayerEngineAudioContext
    {
        [SerializeField] private Transform atlas;
        [Header("Holding pattern (cross leg = 0 for sandbox stadium)")]
        [SerializeField, Min(100f)] private float straightLength = 630f;
        [SerializeField, Min(0f)] private float crossStraightLength;
        [SerializeField, Min(40f)] private float turnRadius = 72f;
        [SerializeField, Range(0f, 20f)] private float turnBankDegrees = 9f;
        [SerializeField, Min(.25f)] private float turnReserveSeconds = .75f;
        [SerializeField, Min(1f)] private float atlasSpeed = 45f;
        [Header("Capture (relative to rear mouth)")]
        [SerializeField, Min(12f)] private float nearDistance = 60f;
        [SerializeField, Min(13f)] private float farDistance = 110f;
        [SerializeField, Min(1f)] private float lateralTolerance = 5f;
        [SerializeField, Range(1f, 35f)] private float headingTolerance = 15f;
        [SerializeField, Min(.1f)] private float holdSeconds = .5f;
        [SerializeField, Min(.5f)] private float minimumClimbSeconds = 1.4f;
        [SerializeField, Min(0f)] private float reserveDistance = 8f;
        [SerializeField, Min(1f)] private float maxClosingSpeed = 60f;
        [Header("Assisted sequence")]
        [SerializeField, Min(.5f)] private float entrySeconds = 1.65f;
        [SerializeField, Min(1f)] private float serviceSeconds = 1.5f;
        [SerializeField, Min(.5f)] private float dropSeconds = 1.15f;
        [SerializeField, Min(.5f)] private float departureSeconds = 2.2f;
        [SerializeField, Min(10f)] private float departureLead = 36f;
        private const float MouthClearance = 10f, EntrySpeed = 16f;
        private enum Phase { Approach, Climb, Enter, Service, Drop, Depart, Complete }
        private Phase phase;
        private FlightController flight;
        private Afterburner fuel;
        private PlayerWeaponTrigger weapons;
        private PlayerHitPoints health;
        private Transform rearMouth, berth, dropExit, rearLeft, rearRight, dropLeft, dropRight;
        private Vector3 atlasSpawn, previousPlayer, climbStart, climbEnd;
        private Quaternion atlasRotation, visualRest, climbRotation, climbVisual;
        private float cruiseAltitude, aligned, elapsed, climbDuration, closingAtCapture, lateralAtCapture;
        private int resetFrame = -1;
        private bool bound, ownsFlight, wasEligible;
        private string reason = "APPROACH FROM ASTERN";
        private Material guideMaterial;
        private LineRenderer[] guides;
        private float currentAft, currentHeading, currentClosing;
        private AtlasHoldingPattern holding;
        private float routeDistance;
        private int completedCycles;
        private bool missionManaged, missionCaptureEnabled, missionHalted;
        private bool missionStoryHold, missionStoryRelease;
        private float missionCruiseAltitude;
        // Mission owns story completion; Atlas owns the physical capture and release.
        internal bool MissionWaitingForStory => MissionObjectiveAvailable && missionStoryHold &&
            !missionStoryRelease && ownsFlight && phase == Phase.Service;

        internal bool AuthorizeMissionRelease()
        {
            if (!MissionWaitingForStory) return false;
            missionStoryRelease = true;
            reason = "PREPARING RELEASE";
            return true;
        }
        internal Transform MapAircraft => bound ? atlas : null;
        internal bool MissionEngineSilent => ownsFlight && phase == Phase.Service;
        internal bool MissionObjectiveAvailable => bound && missionManaged && !missionHalted && isActiveAndEnabled;
        internal bool MissionDocked => MissionObjectiveAvailable && (completedCycles > 0 ||
            phase == Phase.Service || phase == Phase.Drop || phase == Phase.Depart || phase == Phase.Complete);
        internal bool MissionReleaseStarted => MissionDocked && (completedCycles > 0 || phase == Phase.Drop ||
            phase == Phase.Depart || phase == Phase.Complete);
        internal bool MissionReleased => MissionObjectiveAvailable && completedCycles > 0;
        internal string MissionStatus => missionHalted ? "ATLAS / UNAVAILABLE" :
            !missionCaptureEnabled ? "ATLAS / HOLDING" : "ATLAS / " + reason;
        internal Vector3? MissionNavigationTarget
        {
            get
            {
                if (!bound || !missionCaptureEnabled || missionHalted || ownsFlight) return null;
                Vector3 p = RouteWindowOpen && phase == Phase.Approach
                    ? rearMouth.position - atlas.forward * (farDistance + 12f) : atlas.position;
                p.y = cruiseAltitude;
                // The visible corridor is the close-range guide; avoid layering a
                // second target symbol over it. The Tab contact remains visible.
                if (RouteWindowOpen && phase == Phase.Approach &&
                    (flight.transform.position - p).sqrMagnitude < 110f * 110f) return null;
                return p;
            }
        }
#if UNITY_EDITOR
        private ArcadeCameraFollow debugCamera;
#endif

        private float AssistedSeconds(float climb) => climb + entrySeconds + serviceSeconds + dropSeconds + departureSeconds;
        private float TurnReserve => Mathf.Max(turnReserveSeconds, Time.maximumDeltaTime + .1f);
        private float StraightSecondsLeft => holding.StraightRemaining(routeDistance) / atlasSpeed;
        private bool HasStraightTime(float climb) => StraightSecondsLeft >= AssistedSeconds(climb) + TurnReserve;
        // Hide the corridor once even the shortest admissible climb cannot fit.
        // The exact candidate duration is checked separately before capture.
        private bool RouteWindowOpen => HasStraightTime(Mathf.Max(minimumClimbSeconds,
            (nearDistance - MouthClearance) / 32f));

        public void Configure(Transform serviceAircraft) => atlas = serviceAircraft;

        // Scene authoring only: keep the original short stadium in AtlasSandbox.
        public void ConfigureMissionRoute(Transform serviceAircraft, float longLeg, float crossLeg, float radius)
        {
            atlas = serviceAircraft;
            straightLength = longLeg; crossStraightLength = crossLeg; turnRadius = radius;
        }

        internal void BindMission(JetAssembly aircraft, Camera camera, AircraftRadar radar,
            PlayerHitPoints playerHealth, float halfExtent, float altitude)
        {
            missionManaged = true;
            missionCruiseAltitude = altitude;
            Bind(aircraft, camera, radar, playerHealth, halfExtent);
        }

        internal void ResetMission(bool waitForStory = false)
        {
            if (!bound || !missionManaged) return;
            missionCaptureEnabled = false; missionHalted = false;
            missionStoryHold = waitForStory; missionStoryRelease = false;
            ResetRouteState();
            SetDoors(0f, 0f);
            UpdateGuides(false);
        }

        internal void EnableMissionCapture()
        {
            if (!bound || !missionManaged || missionHalted || missionCaptureEnabled || completedCycles > 0) return;
            missionCaptureEnabled = true;
            aligned = 0f; wasEligible = false;
            previousPlayer = flight.transform.position;
            SetDoors(1f, 0f);
            UpdateGuides(false);
        }

        internal void HaltMission()
        {
            if (!bound || !missionManaged) return;
            // Mission failure/reset owns the player, never re-enable its motor here.
            missionHalted = true; missionCaptureEnabled = false; ownsFlight = false;
            aligned = 0f; wasEligible = false;
            UpdateGuides(false);
        }

#if UNITY_EDITOR
        // A deterministic sample of the actual post-departure pose on the
        // eastbound straight. No fake time/score or persistent checkpoint.
        internal Pose DebugCompleteMissionRelease()
        {
            if (!MissionObjectiveAvailable) throw new System.InvalidOperationException("M05: Atlas not bound.");
            routeDistance = holding.Leg + holding.Arc * .5f + holding.CrossLeg * .45f;
            ApplyRoutePose();
            phase = Phase.Complete; completedCycles = 1;
            missionCaptureEnabled = false; missionStoryRelease = true; ownsFlight = false;
            elapsed = 0f; reason = "FLIGHT CONTROL RESTORED (DEBUG)";
            SetDoors(0f, 0f); UpdateGuides(false);
            Vector3 p = atlas.TransformPoint(berth.localPosition + Vector3.forward * departureLead);
            p.y = cruiseAltitude;
            previousPlayer = p; resetFrame = Time.frameCount;
            return new Pose(p, atlas.rotation);
        }

        internal Pose DebugApproachPose()
        {
            Vector3 p = rearMouth.position - atlas.forward * (farDistance + 12f);
            p.y = cruiseAltitude;
            return new Pose(p, atlas.rotation);
        }
#endif
        public string DebugStatus => $"ATLAS / {phase.ToString().ToUpperInvariant()} | {reason}";
        // M05 remains the single engine-audio context for its aircraft.
        public FlightController EngineAudioFlight => missionManaged ? null : flight;
        public PlayerEnginePhase EngineAudioPhase => !bound || !isActiveAndEnabled ? PlayerEnginePhase.Silent :
            phase == Phase.Service ? PlayerEnginePhase.Silent : PlayerEnginePhase.Flight;

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar radar, PlayerHitPoints playerHealth, float halfExtent)
        {
            flight = aircraft.GetComponent<FlightController>();
            fuel = aircraft.GetComponent<Afterburner>();
            weapons = aircraft.GetComponent<PlayerWeaponTrigger>();
            health = playerHealth;
            if (atlas)
            {
                rearMouth = atlas.Find("RearMouth"); berth = atlas.Find("Berth"); dropExit = atlas.Find("DropExit");
                rearLeft = atlas.Find("RearDoor_L"); rearRight = atlas.Find("RearDoor_R");
                dropLeft = atlas.Find("DropDoor_L"); dropRight = atlas.Find("DropDoor_R");
            }
            if (!flight || !flight.Visual || !fuel || !weapons || !atlas || !rearMouth || !berth || !dropExit ||
                !rearLeft || !rearRight || !dropLeft || !dropRight)
                throw new System.InvalidOperationException("SERVICE02: missing player, Atlas or docking sockets/doors.");
            if (Vector3.Angle(atlas.up, Vector3.up) > .1f || (atlas.lossyScale - Vector3.one).sqrMagnitude > .0001f ||
                Mathf.Abs(rearMouth.localPosition.x - berth.localPosition.x) > .01f ||
                Mathf.Abs(rearMouth.localPosition.y - berth.localPosition.y) > .01f ||
                Mathf.Abs(dropExit.localPosition.x - berth.localPosition.x) > .01f ||
                Mathf.Abs(dropExit.localPosition.z - berth.localPosition.z) > .01f)
                throw new System.InvalidOperationException("SERVICE02: expected level, unit-scale Atlas and aligned sockets.");
            atlasSpawn = atlas.position; atlasRotation = atlas.rotation;
            holding = new AtlasHoldingPattern(straightLength, turnRadius, crossStraightLength);
#if UNITY_EDITOR
            debugCamera = camera ? camera.GetComponent<ArcadeCameraFollow>() : null;
#endif
            cruiseAltitude = missionManaged ? missionCruiseAltitude : flight.transform.position.y;
            if (dropExit.position.y <= cruiseAltitude + 2.5f || berth.position.y <= cruiseAltitude)
                throw new System.InvalidOperationException("SERVICE02: Atlas must be above the ordinary flight plane.");
            visualRest = flight.Visual.localRotation;
            bound = true;
        }

        private void Start()
        {
            if (!bound) { enabled = false; return; }
            BuildGuides();
            if (missionManaged) UpdateGuides(false);
            else Restart();
        }

        private void ResetRouteState()
        {
            routeDistance = 0f; completedCycles = 0;
            ApplyRoutePose();
            phase = Phase.Approach; aligned = elapsed = 0f; wasEligible = false;
            reason = "APPROACH FROM ASTERN";
            ownsFlight = false;
            previousPlayer = flight.transform.position;
            currentAft = rearMouth.localPosition.z - atlas.InverseTransformPoint(previousPlayer).z;
            currentHeading = currentClosing = 0f;
            resetFrame = Time.frameCount;
        }

        public void Restart()
        {
            if (!bound || missionManaged) return;
            ResetRouteState();
            flight.Visual.localRotation = visualRest;
            flight.SetInputSource(null); flight.SetManualDrive(false);
            fuel.RestoreForRetry();
            health.ResetHealth();
            flight.PrepareCruiseHandover(); flight.enabled = true;
            weapons.enabled = false;
            SetDoors(1f, 0f); UpdateGuides(false);
        }
        public void SetAltitude(float altitude) { } // fixed flight plane in this lab

        private void ApplyRoutePose()
        {
            holding.Sample(routeDistance, out Vector3 offset, out float yaw, out float bank01);
            // Straight legs are exactly level; the turn bank is continuous at both ends.
            atlas.SetPositionAndRotation(atlasSpawn + atlasRotation * offset,
                atlasRotation * Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, -turnBankDegrees * bank01));
        }

#if UNITY_EDITOR
        // Explicit sandbox test jumps only. R still belongs to FlightSession.
        private bool TryDebugRouteJump()
        {
            var keys = Keyboard.current;
            if (!Application.isFocused || keys == null) return false;
            float distance, aft;
            if (keys.f6Key.wasPressedThisFrame)
            {
                distance = Mathf.Max(0f, holding.Leg - 6f * atlasSpeed); aft = 90f;
            }
            else if (keys.f7Key.wasPressedThisFrame)
            {
                distance = holding.Leg + holding.Arc * .5f; aft = 90f;
            }
            else if (keys.f8Key.wasPressedThisFrame)
            {
                distance = holding.Leg + holding.Arc; aft = 122f;
            }
            else return false;
            Restart();
            routeDistance = distance; ApplyRoutePose();
            Vector3 direction = Vector3.ProjectOnPlane(atlas.forward, Vector3.up).normalized;
            Vector3 position = rearMouth.position - direction * aft;
            position.y = cruiseAltitude;
            flight.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
            previousPlayer = position;
            currentAft = aft; currentHeading = currentClosing = 0f;
            reason = holding.IsTurning(routeDistance) ? "ATLAS TURNING / WAIT FOR STRAIGHT" :
                RouteWindowOpen ? "APPROACH FROM ASTERN" : "TURN AHEAD / DOCKING CLOSED";
            UpdateGuides(false);
            if (debugCamera) debugCamera.SnapToAircraft();
            return true;
        }
#endif

        private void LateUpdate()
        {
            if (!bound || missionHalted || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || resetFrame == Time.frameCount)
            {
                previousPlayer = flight.transform.position;
                return;
            }
#if UNITY_EDITOR
            if (!missionManaged && TryDebugRouteJump()) return;
#endif
            // Stay on the same straight during the story, including the frame
            // before pause acquisition and any failed/interrupted review.
            // This preserves the capture-time clearance for the later release.
            if (MissionWaitingForStory)
            {
                previousPlayer = flight.transform.position;
                return;
            }
            // Sample by travelled distance, not accumulated world position. The
            // loop closes exactly, even after many laps and a variable frame rate.
            routeDistance = Mathf.Repeat(routeDistance + atlasSpeed * dt, holding.Length);
            ApplyRoutePose();
            if (missionManaged && !missionCaptureEnabled)
            {
                previousPlayer = flight.transform.position;
                return; // Hold continuously, but never acquire player before FINISH.
            }
            Vector3 localVelocity = atlas.InverseTransformDirection((flight.transform.position - previousPlayer) / dt);
            localVelocity.z -= atlasSpeed;
            if (phase == Phase.Approach)
            {
                EvaluateCapture(localVelocity, dt);
                UpdateGuides(wasEligible);
            }
            else if (phase == Phase.Complete)
            {
                elapsed += dt;
                SetDoors(missionManaged ? 0f : Smooth((elapsed - .6f) / .6f), 1f - Smooth(elapsed / .6f));
                if (elapsed >= 1.2f)
                {
                    // M05 has one rendezvous per sortie. The sandbox remains repeatable.
                    if (missionManaged)
                    {
                        missionCaptureEnabled = false;
                        SetDoors(0f, 0f);
                    }
                    else
                    {
                        phase = Phase.Approach; aligned = elapsed = 0f; wasEligible = false;
                        reason = "APPROACH FROM ASTERN";
                    }
                    UpdateGuides(false);
                }
            }
            else
            {
                fuel.Tick(false, dt);
                TickAssisted(dt);
            }
            previousPlayer = flight.transform.position;
        }

        private void EvaluateCapture(Vector3 velocity, float dt)
        {
            Vector3 local = atlas.InverseTransformPoint(flight.transform.position);
            currentAft = rearMouth.localPosition.z - local.z;
            currentHeading = Vector3.Angle(atlas.forward, flight.transform.forward);
            currentClosing = velocity.z;
            // No movement authority until ALL gates and a complete trajectory
            // have passed. A fast pass under the bay remains normal free flight.
            if (holding.IsTurning(routeDistance))
                reason = "ATLAS TURNING / WAIT FOR STRAIGHT";
            else if (!RouteWindowOpen)
                reason = "TURN AHEAD / DOCKING CLOSED";
            else if (currentAft < nearDistance || currentAft > farDistance)
                reason = currentAft < nearDistance ? "TOO CLOSE / GO AROUND" : "APPROACH FROM ASTERN";
            else if (Mathf.Abs(local.x - rearMouth.localPosition.x) > lateralTolerance || currentHeading > headingTolerance)
                reason = "ALIGN WITH CORRIDOR";
            else if (Mathf.Abs(flight.transform.position.y - cruiseAltitude) > .5f || Mathf.Abs(velocity.y) > 2f)
                reason = "WRONG FLIGHT PLANE";
            else if (velocity.z < 2f)
                reason = "CLOSE ON ATLAS";
            else if (!TryPlan(local, velocity, out float duration))
                reason = "INSUFFICIENT CLIMB ROOM / SLOW DOWN";
            else if (!HasStraightTime(duration))
                reason = "TURN AHEAD / INSUFFICIENT STRAIGHT TIME";
            else
            {
                // Do not count the part of a frame before entering the corridor.
                if (wasEligible) aligned += dt;
                wasEligible = true;
                reason = "CAPTURE ALIGNMENT";
                if (aligned >= holdSeconds) BeginCapture(local, velocity, duration);
                return;
            }
            aligned = 0f; wasEligible = false;
        }

        private bool TryPlan(Vector3 local, Vector3 velocity, out float duration)
        {
            Vector3 stage = rearMouth.localPosition - Vector3.forward * MouthClearance;
            float distance = stage.z - local.z;
            // Reserve enough track to climb at the current closing speed; do
            // not rescue a late approach by abruptly braking or teleporting.
            duration = Mathf.Max(minimumClimbSeconds, distance / 32f);
            if (distance < velocity.z * minimumClimbSeconds + reserveDistance || velocity.z > maxClosingSpeed ||
                duration > 4.5f) return false;
            // Validate the entire cubic's longitudinal velocity analytically,
            // including the interior extremum, not just its end points.
            return AtlasDockingPath.SpeedWithin(distance, velocity.z, EntrySpeed, duration, maxClosingSpeed);
        }

        private void BeginCapture(Vector3 local, Vector3 velocity, float duration)
        {
            climbStart = local;
            climbEnd = rearMouth.localPosition - Vector3.forward * MouthClearance;
            climbDuration = duration; closingAtCapture = velocity.z; lateralAtCapture = velocity.x;
            climbRotation = flight.transform.rotation; climbVisual = flight.Visual.localRotation;
            ownsFlight = true;
            flight.enabled = false; weapons.enabled = false;
            fuel.Tick(false, 0f);
            phase = Phase.Climb; elapsed = 0f;
            reason = "ASSISTED APPROACH";
            UpdateGuides(false);
            Debug.Log($"SERVICE03 CAPTURE: aft={currentAft:F1}, closing={currentClosing:F1}, heading={currentHeading:F1}, climb={duration:F2}s, straight left={StraightSecondsLeft:F2}s, required={AssistedSeconds(duration) + TurnReserve:F2}s", this);
        }

        private void TickAssisted(float dt)
        {
            // Consume leftover time across phase boundaries; no extra one-frame
            // teleport or time loss at slow frame rates.
            while (dt > 0f && phase != Phase.Complete)
            {
                float duration = phase == Phase.Climb ? climbDuration : phase == Phase.Enter ? entrySeconds :
                    phase == Phase.Service ? serviceSeconds : phase == Phase.Drop ? dropSeconds : departureSeconds;
                float step = Mathf.Min(dt, Mathf.Max(0f, duration - elapsed));
                elapsed += step; dt -= step;
                float u = Mathf.Clamp01(elapsed / duration);
                float s = Smooth(u);
                Vector3 p = berth.localPosition;
                Quaternion rotation = atlas.rotation, visual = visualRest;
                switch (phase)
                {
                    case Phase.Climb:
                        p = Vector3.Lerp(climbStart, climbEnd, s);
                        p.x = AtlasDockingPath.Hermite(climbStart.x, climbEnd.x, lateralAtCapture, 0f, climbDuration, u);
                        p.z = AtlasDockingPath.Hermite(climbStart.z, climbEnd.z, closingAtCapture, EntrySpeed, climbDuration, u);
                        rotation = Quaternion.Slerp(climbRotation, atlas.rotation, Smooth(u / .6f));
                        float upSpeed = (climbEnd.y - climbStart.y) * 6f * u * (1f - u) / climbDuration;
                        float forwardSpeed = atlasSpeed + AtlasDockingPath.Speed(climbEnd.z-climbStart.z, closingAtCapture, EntrySpeed, climbDuration, u);
                        visual = Quaternion.Slerp(climbVisual, visualRest, Smooth(u / .6f)) *
                            Quaternion.Euler(-Mathf.Min(12f, Mathf.Atan2(upSpeed, forwardSpeed) * Mathf.Rad2Deg), 0f, 0f);
                        break;
                    case Phase.Enter:
                        p.z = AtlasDockingPath.Hermite(climbEnd.z, berth.localPosition.z, EntrySpeed, 0f, entrySeconds, u);
                        break;
                    case Phase.Service:
                        SetDoors(missionManaged && missionStoryHold ? 0f : 1f - Smooth(u / .32f), Smooth((u - .50f) / .50f));
                        break;
                    case Phase.Drop:
                        // Drop through the fully open belly, vertically first.
                        // The fixed flight plane is below the DropExit socket.
                        p.y = Mathf.Lerp(berth.localPosition.y, cruiseAltitude - atlas.position.y, s);
                        break;
                    case Phase.Depart:
                        p.y = cruiseAltitude - atlas.position.y;
                        p.z += AtlasDockingPath.Hermite(0f, departureLead, 0f, flight.CruiseSpeed - atlasSpeed, departureSeconds, u);
                        break;
                }
                flight.transform.SetPositionAndRotation(atlas.TransformPoint(p), rotation);
                flight.Visual.localRotation = visual;
                if (elapsed < duration) break;
                elapsed = 0f;
                switch (phase)
                {
                    case Phase.Climb: phase = Phase.Enter; reason = "ENTERING BAY"; break;
                    case Phase.Enter:
                        phase = Phase.Service;
                        if (MissionWaitingForStory)
                        {
                            reason = "DOCKED / STORY HOLD";
                            SetDoors(0f, 0f);
                            // Do not spend leftover dt on service before the story.
                            return;
                        }
                        reason = "SERVICE / PLACEHOLDER";
                        break;
                    case Phase.Service: phase = Phase.Drop; reason = "BELLY RELEASE"; SetDoors(0f, 1f); break;
                    case Phase.Drop: phase = Phase.Depart; reason = "DEPARTING"; break;
                    case Phase.Depart:
                        phase = Phase.Complete; completedCycles++; reason = "FLIGHT CONTROL RESTORED";
                        ReturnFlightControl();
                        Debug.Log("SERVICE02 COMPLETE: normal flight plane and cruise motor restored.", this);
                        break;
                }
            }
        }

        private void ReturnFlightControl()
        {
            flight.Visual.localRotation = visualRest;
            flight.PrepareCruiseHandover();
            ownsFlight = false;
            flight.enabled = true;
        }

        private static float Smooth(float u) { u = Mathf.Clamp01(u); return u*u*(3f-2f*u); }
        private void SetDoors(float rear, float belly)
        {
            rearLeft.localRotation = Quaternion.Euler(0, 100f * rear, 0);
            rearRight.localRotation = Quaternion.Euler(0, -100f * rear, 0);
            dropLeft.localRotation = Quaternion.Euler(0, 0, -90f * belly);
            dropRight.localRotation = Quaternion.Euler(0, 0, 90f * belly);
        }

        private void BuildGuides()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return;
            guideMaterial = new Material(shader) { name = "Atlas capture guide (runtime)" };
            guides = new LineRenderer[5];
            for (int i = 0; i < guides.Length; i++)
            {
                var go = new GameObject("Capture guide " + i, typeof(LineRenderer));
                go.transform.SetParent(transform, false);
                var line = guides[i] = go.GetComponent<LineRenderer>();
                line.sharedMaterial = guideMaterial; line.useWorldSpace = true;
                line.positionCount = i < 2 ? 2 : 3; line.widthMultiplier = i < 2 ? .18f : .45f;
                line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
            }
        }
        private Vector3 GuidePoint(float x, float aft)
        {
            Vector3 p = rearMouth.position + atlas.right * x - atlas.forward * aft;
            p.y = cruiseAltitude - .6f; return p;
        }
        private void UpdateGuides(bool valid)
        {
            if (guides == null) return;
            bool show = phase == Phase.Approach && RouteWindowOpen &&
                (!missionManaged || (missionCaptureEnabled && !missionHalted));
            guideMaterial.SetColor("_BaseColor", valid ? new Color(.40f, 1f, .52f) : new Color(.20f, .73f, .90f));
            foreach (var line in guides) line.enabled = show;
            if (!show) return;
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * lateralTolerance;
                guides[i].SetPosition(0, GuidePoint(x, farDistance));
                guides[i].SetPosition(1, GuidePoint(x, nearDistance));
            }
            for (int i = 2; i < 5; i++)
            {
                float aft = Mathf.Lerp(farDistance, nearDistance, (i - 1f) / 4f);
                guides[i].SetPosition(0, GuidePoint(-3f, aft + 2.5f));
                guides[i].SetPosition(1, GuidePoint(0f, aft));
                guides[i].SetPosition(2, GuidePoint(3f, aft + 2.5f));
            }
        }
        private void OnGUI()
        {
            if (!bound || missionManaged || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            GUI.Box(new Rect(12, 12, 510, 136), GUIContent.none);
            GUI.Label(new Rect(22, 16, 460, 24), "AT01 ATLAS / " + phase.ToString().ToUpperInvariant());
            GUI.Label(new Rect(22, 40, 460, 24), reason);
            string info = phase == Phase.Approach ? $"AFT {currentAft:F0} | HDG {currentHeading:F0}° | CLOSE {currentClosing:F0} | LOCK {aligned / Mathf.Max(.01f, holdSeconds):P0}" : "R retry / no weapon swap in SERVICE02";
            GUI.Label(new Rect(22, 64, 490, 24), info);
            string leg = holding.IsTurning(routeDistance) ? "TURN" : $"STRAIGHT LEFT {StraightSecondsLeft:F1}s";
            GUI.Label(new Rect(22, 88, 490, 24), $"{leg} | CYCLES {completedCycles} | LOOP {holding.Length / atlasSpeed:F1}s");
#if UNITY_EDITOR
            GUI.Label(new Rect(22, 112, 490, 24), "F6 late straight | F7 turn | F8 next straight | R reset");
#endif
        }
        private void OnDisable()
        {
            if (guides != null) foreach (var line in guides) if (line) line.enabled = false;
            if (ownsFlight && flight)
            {
                Vector3 p = flight.transform.position; p.y = cruiseAltitude;
                flight.transform.SetPositionAndRotation(p, atlasRotation);
                ReturnFlightControl();
            }
        }
        private void OnDestroy() { if (guideMaterial) Destroy(guideMaterial); }
    }

    // Distance-parameterized closed route in the authored Atlas spawn frame.
    // Stadium for crossLeg=0; four straight legs and tangent quarter turns otherwise.
    internal sealed class AtlasHoldingPattern
    {
        internal float Leg { get; }
        internal float Radius { get; }
        internal float CrossLeg { get; }
        internal float Arc => Mathf.PI * Radius;
        internal float Length => 2f * (Leg + CrossLeg + Arc);

        internal AtlasHoldingPattern(float leg, float radius, float crossLeg = 0f)
        {
            Leg = Mathf.Max(100f, leg); Radius = Mathf.Max(40f, radius);
            CrossLeg = crossLeg > 0f ? Mathf.Max(100f, crossLeg) : 0f;
        }

        internal bool IsTurning(float distance)
        {
            if (CrossLeg > 0f) return StraightRemaining(distance) <= 0f;
            float s = Mathf.Repeat(distance, Length);
            return (s >= Leg && s < Leg + Arc) || s >= 2f * Leg + Arc;
        }

        internal float StraightRemaining(float distance)
        {
            if (CrossLeg > 0f)
            {
                SampleRectangle(distance, out _, out _, out _, out float remaining);
                return remaining;
            }
            float s = Mathf.Repeat(distance, Length);
            if (s < Leg) return Leg - s;
            if (s >= Leg + Arc && s < 2f * Leg + Arc) return 2f * Leg + Arc - s;
            return 0f;
        }

        internal void Sample(float distance, out Vector3 offset, out float yaw, out float bank01)
        {
            if (CrossLeg > 0f)
            {
                SampleRectangle(distance, out offset, out yaw, out bank01, out _);
                return;
            }
            float s = Mathf.Repeat(distance, Length);
            bank01 = 0f;
            if (s < Leg)
            {
                offset = new Vector3(0f, 0f, s); yaw = 0f; return;
            }
            if (s < Leg + Arc)
            {
                float a = (s - Leg) / Radius;
                offset = new Vector3(Radius * (1f - Mathf.Cos(a)), 0f, Leg + Radius * Mathf.Sin(a));
                yaw = a * Mathf.Rad2Deg; bank01 = Mathf.Sin(a); return;
            }
            if (s < 2f * Leg + Arc)
            {
                offset = new Vector3(2f * Radius, 0f, 2f * Leg + Arc - s); yaw = 180f; return;
            }
            float b = (s - 2f * Leg - Arc) / Radius;
            offset = new Vector3(Radius * (1f + Mathf.Cos(b)), 0f, -Radius * Mathf.Sin(b));
            yaw = 180f + b * Mathf.Rad2Deg; bank01 = Mathf.Sin(b);
        }

        private void SampleRectangle(float distance, out Vector3 offset, out float yaw,
            out float bank01, out float straightRemaining)
        {
            float s = Mathf.Repeat(distance, Length);
            float quarter = Arc * .5f;
            Vector3 start = Vector3.zero;
            for (int i = 0; i < 4; i++)
            {
                float leg = (i & 1) == 0 ? Leg : CrossLeg;
                // Exact cardinal vectors avoid accumulation around the seam.
                Vector3 forward = i == 0 ? Vector3.forward : i == 1 ? Vector3.right :
                    i == 2 ? Vector3.back : Vector3.left;
                Vector3 right = new Vector3(forward.z, 0f, -forward.x);
                if (s < leg)
                {
                    offset = start + forward * s; yaw = i * 90f; bank01 = 0f;
                    straightRemaining = leg - s; return;
                }
                start += forward * leg; s -= leg;
                if (s < quarter)
                {
                    float a = s / Radius;
                    offset = start + forward * (Radius * Mathf.Sin(a)) +
                        right * (Radius * (1f - Mathf.Cos(a)));
                    yaw = i * 90f + a * Mathf.Rad2Deg;
                    bank01 = Mathf.Sin(2f * a); straightRemaining = 0f; return;
                }
                start += (forward + right) * Radius; s -= quarter;
            }
            // Floating-point remainder at the loop seam only.
            offset = Vector3.zero; yaw = bank01 = 0f; straightRemaining = Leg;
        }
    }

    internal static class AtlasDockingPath
    {
        internal static float Hermite(float a, float b, float v0, float v1, float time, float u)
        {
            float u2 = u*u, u3 = u2*u;
            return (2*u3-3*u2+1)*a + (u3-2*u2+u)*time*v0 + (-2*u3+3*u2)*b + (u3-u2)*time*v1;
        }
        internal static float Speed(float distance, float v0, float v1, float time, float u)
        {
            float a = -6f*distance/time+3f*(v0+v1), b = 6f*distance/time-4f*v0-2f*v1;
            return (a*u+b)*u+v0;
        }
        internal static bool SpeedWithin(float distance, float v0, float v1, float time, float cap)
        {
            if (time <= 0f || v0 < 0f || v1 < 0f || v0 > cap || v1 > cap) return false;
            float a = -6f*distance/time+3f*(v0+v1), b = 6f*distance/time-4f*v0-2f*v1;
            if (Mathf.Abs(a) < .0001f) return true;
            float t = -b/(2f*a);
            if (t <= 0f || t >= 1f) return true;
            float speed = Speed(distance, v0, v1, time, t);
            return speed >= 0f && speed <= cap;
        }
    }
}
