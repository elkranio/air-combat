using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // M04 launch/recovery lifecycle. M04ShipTrial remains the sole encounter/retry owner.
    [DisallowMultipleComponent]
    public sealed class M04AirfieldLaunch : MonoBehaviour, IPlayerEngineAudioContext
    {
        [SerializeField] private Transform runway, bridge;
        [SerializeField, Min(1f)] private float cruiseAltitude = 78f;
        private const float Roll = 2.2f, Climb = 2.5f, MaxPitch = 18f;
        private enum Phase { Ready, Takeoff, Flight, Landing, Landed, Failed }
        private Phase phase;
        private FlightController flight;
        private PlayerWeaponTrigger trigger;
        private TargetingCursor cursor;
        private AfterburnerVfx flames;
        private ArcadeCameraFollow cameraFollow;
        private Transform aircraft, visual;
        private Vector3 spawn;
        private Quaternion spawnRotation, visualRest;
        private ScriptedTakeoff takeoff;
        private ScriptedLanding landing;
        private bool recoveryAvailable;
        private MissionCheats cheats;
        private bool bound;
        private float elapsed, arrivedAt = -1f;
        private GUIStyle label;

        public Transform MapRunway => runway;
        public Transform MapBridge => bridge;
        public float CruiseAltitude => cruiseAltitude;
        internal float FlightElapsed => elapsed;
        internal int SortieRevision { get; private set; }
        internal bool FlightActive => bound && phase == Phase.Flight;
        // The story timeline is independent of the pilot's recovery animation.
        internal bool SortieActive => bound && (phase == Phase.Flight || phase == Phase.Landing || phase == Phase.Landed);
        internal bool PatrolActive => bound && (phase == Phase.Takeoff || phase == Phase.Flight);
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
        public void ConfigureForAuthoring(Transform runwayCenter, Transform bridgeRoot)
        { runway = runwayCenter; bridge = bridgeRoot; }
#endif
        internal bool Bind(FlightController controller, PlayerWeaponTrigger weapons, TargetingCursor pointer, Camera view)
        {
            flight = controller; trigger = weapons; cursor = pointer;
            if (!flight || !trigger || !cursor || !view || !runway || !bridge || !flight.Visual) return false;
            aircraft = flight.transform; visual = flight.Visual;
            flames = visual.GetComponent<AfterburnerVfx>();
            cheats = aircraft.GetComponent<MissionCheats>();
            cameraFollow = view.GetComponent<ArcadeCameraFollow>();
            spawn = aircraft.position; spawnRotation = aircraft.rotation; visualRest = visual.localRotation;
            takeoff = new ScriptedTakeoff(aircraft, visual, spawn, spawnRotation, visualRest);
            // M04 has two copies of the C6 airfield. Use the explicitly bound
            // friendly runway centre, never search the scene for the first mesh.
            Vector3 axis = Vector3.ProjectOnPlane(runway.forward, Vector3.up).normalized;
            if (axis.sqrMagnitude < .01f || Vector3.Dot(axis, aircraft.forward) < .95f) return false;
            Vector3 origin = runway.position + axis * Vector3.Dot(spawn - runway.position, axis);
            origin.y = spawn.y;
            Vector3 entry = runway.position + axis * 120f;
            var geometry = new LandingRunway(origin, axis, 24f,
                Vector3.Dot(entry - origin, axis), runway.position.y + .2f);
            landing = new ScriptedLanding(transform, geometry, visualRest,
                new Rect(-2000f, -1400f, 4000f, 2800f), 150f, 350f, 1f, 550f, 15f, 1f, 65f, 65f);
            bound = true;
            return true;
        }

        internal void RestartLaunch()
        {
            if (!bound) return;
            SortieRevision++;
            phase = Phase.Ready; elapsed = 0f; arrivedAt = -1f;
            recoveryAvailable = false; landing?.Clear();
            flight.enabled = false; trigger.enabled = false; cursor.enabled = false;
            if (flames) flames.SetManeuverFlames(false);
            visual.gameObject.SetActive(true); visual.localRotation = visualRest;
            aircraft.SetPositionAndRotation(spawn, spawnRotation);
            takeoff.ResetTimer();
#if UNITY_EDITOR
            if (cheats && cheats.SkipTakeoff)
            {
                takeoff.PlaceAtEnd(flight.CruiseSpeed, Roll, Climb, cruiseAltitude);
                EnterFlight();
            }
#endif
            if (cameraFollow) cameraFollow.SnapToAircraft();
        }

        // Called from the encounter's LateUpdate, after the normal flight motor
        // Update. Handover cannot add an extra motor displacement in this frame.
        internal void TickLaunch(float dt)
        {
            if (!bound || dt <= 0f) return;
            if (phase == Phase.Ready)
            {
                var keys = Keyboard.current;
                if (Application.isFocused && keys != null && keys.wKey.wasPressedThisFrame)
                {
                    phase = Phase.Takeoff;
                    if (flames) flames.SetManeuverFlames(true);
                }
                return;
            }
            if (phase == Phase.Takeoff && takeoff.Tick(dt, flight.CruiseSpeed, Roll, Climb, cruiseAltitude, MaxPitch))
                EnterFlight();
            else if (phase == Phase.Landing && landing.TickLanding(aircraft, visual, dt))
                phase = Phase.Landed;
        }

        // Called after the normal motor and before encounter fire. The return
        // corridor opens on boat clearance, not on optional or fighter kills.
        internal bool TryLanding(bool available, float dt)
        {
            recoveryAvailable = available;
            if (!FlightActive || !Application.isFocused || !flight.enabled)
            { landing.Clear(); return false; }
            if (!landing.TickApproach(aircraft, visual, flight.CurrentSpeed, available, dt)) return false;
            phase = Phase.Landing;
            flight.enabled = false; trigger.enabled = false; cursor.enabled = false;
            if (flames) flames.SetManeuverFlames(false);
            return true;
        }

        internal void TickFlightClock(float dt)
        {
            if (!SortieActive || dt <= 0f) return;
            elapsed += dt;
            if (FlightActive && arrivedAt < 0f && BridgeDistance <= 100f) arrivedAt = elapsed;
        }

        internal void Fail()
        {
            phase = Phase.Failed;
            recoveryAvailable = false; landing?.Clear();
            if (flames) flames.SetManeuverFlames(false);
            if (cursor) cursor.enabled = false;
        }

        private void EnterFlight()
        {
            visual.localRotation = visualRest;
            if (flames) flames.SetManeuverFlames(false);
            flight.PrepareCruiseHandover();
            phase = Phase.Flight;
            flight.enabled = true; trigger.enabled = true; cursor.enabled = true;
        }

        private float BridgeDistance
        {
            get { Vector3 d = bridge.position - aircraft.position; d.y = 0f; return d.magnitude; }
        }

        private void OnDisable() => landing?.Clear();
        private void OnDestroy() => landing?.Dispose();

        private void OnGUI()
        {
            if (!bound || !bridge || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (phase == Phase.Flight && !recoveryAvailable) return; // Normal objectives are in the shared panel.
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            string status = phase switch
            {
                Phase.Ready => "PRESS W TO TAKE OFF",
                Phase.Takeoff => "TAKEOFF",
                Phase.Failed => "AIRCRAFT LOST / R TO RETRY",
                Phase.Landing => "AUTOPILOT / LANDING",
                Phase.Landed => "LANDED / SEE PRIMARY STATUS / R TO RETRY",
                _ => recoveryAvailable ? (landing.ApproachVisible ?
                    (landing.ApproachAligned ? "HOLD COURSE / LANDING CAPTURE" : "ALIGN WITH LANDING CORRIDOR") :
                    "SHIPS CLEARED / RETURN TO BASE") : $"FLIGHT {elapsed:F1}s / BRIDGE {BridgeDistance:F0}u"
            };
            float width = Mathf.Min(Screen.width - 24f, 460f);
            var rect = new Rect((Screen.width - width) * .5f, Screen.height * .76f, width, 30f);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(rect, status, label);
        }
    }
}
