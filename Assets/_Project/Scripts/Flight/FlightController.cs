using UnityEngine;

namespace AirCombat
{
    [DisallowMultipleComponent]
    public sealed class FlightController : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Afterburner afterburner;

        [Header("Speed (units per second)")]
        [SerializeField, Min(0.1f)] private float minSpeed = 25f;
        [SerializeField, Min(0.1f)] private float cruiseSpeed = 45f;
        [SerializeField, Min(0.1f)] private float maxSpeed = 70f;

        [Header("Steering")]
        [SerializeField, Min(1f)] private float turnRate = 85f;
        [SerializeField, Range(.1f, 1f)] private float precisionTurnMultiplier = .4f;
        [SerializeField, Range(0f, 80f)] private float maxBank = 40f;
        [SerializeField, Min(1f)] private float bankRate = 160f;

        public float CurrentSpeed => motor != null ? motor.CurrentSpeed : cruiseSpeed;
        public float CruiseSpeed => Mathf.Clamp(cruiseSpeed, minSpeed, maxSpeed);
        public Transform Visual => visual; // Shared with optional flight maneuvers.
        private MissionCheats cheats;
        private AircraftMotor motor;
        private bool manualDrive;
        internal event System.Action<FlightInput, float> FlightStepped;

        // The lab may own the clock, but never a second movement implementation.
        internal void SetManualDrive(bool value) => manualDrive = value;
        internal void StepManual(FlightInput input, float dt)
        {
            if (!manualDrive || !isActiveAndEnabled || dt <= 0f)
                throw new System.InvalidOperationException("Manual flight step requires an enabled, externally clocked controller.");
            TickVariableFlight(input, dt);
        }

        // Null uses the ordinary keyboard source. This is runtime-only; no
        // prefab migration or scene wiring is required for existing missions.
        public IFlightInputSource InputSource { get; private set; }
        public void SetInputSource(IFlightInputSource source) => InputSource = source;

        [Header("Powered maneuverability")]
        [SerializeField, Min(.1f)] private float tightSpeed = 35f;
        [SerializeField, Range(.1f, 1f)] private float boostTurnMultiplier = .6f;
        [SerializeField, Min(1f)] private float tightTurnMultiplier = 2f;
        [SerializeField, Min(.1f)] private float maneuverResponse = 140f;

        private void OnValidate()
        {
            cruiseSpeed = Mathf.Max(minSpeed, cruiseSpeed);
            maxSpeed = Mathf.Max(cruiseSpeed, maxSpeed);
            tightSpeed = Mathf.Clamp(tightSpeed, minSpeed, cruiseSpeed);
        }

        private void Awake()
        {
            cheats = GetComponent<MissionCheats>();
            motor = new AircraftMotor(transform, visual, Mathf.Clamp(cruiseSpeed, minSpeed, maxSpeed));
        }

        // Called after a scripted launch, with the visual already back at rest.
        // Re-seed the motor even on a repeated sortie; keep all flight tuning.
        public void PrepareCruiseHandover()
        {
            motor = new AircraftMotor(transform, visual, CruiseSpeed);
        }

        private void Update()
        {
            if (manualDrive || MissionPause.IsTacticalMapPausedFor(gameObject.scene) ||
                MissionPause.IsVisualReviewPausedFor(gameObject.scene)) return;
            float dt = Time.deltaTime;
            FlightInput input = (InputSource ?? KeyboardFlightInputSource.Instance).Read(dt);
            TickVariableFlight(input, dt);
        }

        private void TickVariableFlight(FlightInput input, float dt)
        {
            // Maneuver takes priority over boost, regardless of input source.
            bool tightHeld = input.Maneuver;
            bool boostHeld = !tightHeld && input.Boost;
            float steer = input.Steer;

            bool powered = afterburner != null && afterburner.TickResource(
                tightHeld || boostHeld, boostHeld, dt);
            float target = cruiseSpeed;
            float yaw = turnRate;
            float accel = maneuverResponse;
            if (powered && tightHeld)
            {
                target = Mathf.Clamp(tightSpeed, minSpeed, cruiseSpeed);
                yaw *= tightTurnMultiplier;
            }
            else if (powered && boostHeld)
            {
                target = afterburner.BoostSpeed;
                yaw *= boostTurnMultiplier;
                accel = Mathf.Max(accel, afterburner.BoostAcceleration);
            }
            // Shift modifies only the resolved yaw rate, including W/S flight modes.
            if (input.Precision)
                yaw *= Mathf.Clamp(precisionTurnMultiplier, .1f, 1f);

            // The motor still owns smooth speed and bank. Steering is never
            // committed to an angle or locked for a maneuver duration.
            motor.Tick(target, steer, accel, maneuverResponse, yaw, maxBank, bankRate, dt);
#if UNITY_EDITOR
            // Two additional displacements = x3 travel, without accelerating simulation.
            if (cheats != null && cheats.TripleSpeed && input.DebugTripleSpeed)
                transform.position += transform.forward * (2f * motor.CurrentSpeed * dt);
#endif
            FlightStepped?.Invoke(input, dt);
        }
    }
}
