using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // M04-only launch lifecycle. M04ShipTrial remains the sole encounter/retry owner.
    [DisallowMultipleComponent]
    public sealed class M04AirfieldLaunch : MonoBehaviour, IPlayerEngineAudioContext
    {
        [SerializeField] private Transform runway, bridge;
        [SerializeField, Min(1f)] private float cruiseAltitude = 78f;
        private const float Roll = 2.2f, Climb = 2.5f, MaxPitch = 18f;
        private enum Phase { Ready, Takeoff, Flight, Failed }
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
        internal bool PatrolActive => bound && (phase == Phase.Takeoff || phase == Phase.Flight);
        FlightController IPlayerEngineAudioContext.EngineAudioFlight => flight;
        PlayerEnginePhase IPlayerEngineAudioContext.EngineAudioPhase => !bound || !isActiveAndEnabled
            ? PlayerEnginePhase.Silent : phase switch
            {
                Phase.Ready => PlayerEnginePhase.Ready,
                Phase.Takeoff => PlayerEnginePhase.Takeoff,
                Phase.Flight => PlayerEnginePhase.Flight,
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
            bound = true;
            return true;
        }

        internal void RestartLaunch()
        {
            if (!bound) return;
            SortieRevision++;
            phase = Phase.Ready; elapsed = 0f; arrivedAt = -1f;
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
        }

        internal void TickFlightClock(float dt)
        {
            if (!FlightActive || dt <= 0f) return;
            elapsed += dt;
            if (arrivedAt < 0f && BridgeDistance <= 100f) arrivedAt = elapsed;
        }

        internal void Fail()
        {
            phase = Phase.Failed;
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

        private void OnGUI()
        {
            if (!bound || !bridge || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
            string status = phase switch
            {
                Phase.Ready => "PRESS W TO TAKE OFF",
                Phase.Takeoff => "TAKEOFF",
                Phase.Failed => "AIRCRAFT LOST / R TO RETRY",
                _ => $"FLIGHT {elapsed:F1}s / BRIDGE {BridgeDistance:F0}u"
            };
            if (arrivedAt >= 0f) status += $" / ARRIVAL {arrivedAt:F1}s";
            GUI.Box(new Rect(12f, 126f, 420f, 30f), GUIContent.none);
            GUI.Label(new Rect(20f, 129f, 410f, 24f), status, label);
        }
    }
}
