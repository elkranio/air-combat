using UnityEngine;

namespace AirCombat
{
    // Reusable escape aircraft. Terminal escape is not a kill.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    [DefaultExecutionOrder(-20)]
    public sealed class OverlordTarget : AirDamageableTarget, IRadarAirContact, IObjectiveTarget
    {
        public enum Phase { Patrol, Preparing, Boost, Destroyed, Escaped }
        // Keep the existing serialized PPtr field names for scene overrides.
        [SerializeField] private MonoBehaviour launch; // IAirTargetFlightContext
        [SerializeField] private MonoBehaviour effects; // IAirTargetEffects
        private IAirTargetFlightContext flightContext;
        private IAirTargetEffects airEffects;
        [SerializeField] private FlightController player;
        [SerializeField] private Transform visual;
        [SerializeField] private float groundY;
        [SerializeField, Min(1)] private int maxHp = 18;
        [SerializeField, Min(10f)] private float patrolRadius = 65f;
        // New field names intentionally replace the older serialized defaults.
        [SerializeField, Min(10f)] private float patrolLegHalfLength = 55f;
        [SerializeField] private Vector2 patrolCenterOffset = new Vector2(-70f, 300f);
        [SerializeField, Min(1f)] private float visualDetectionRadius = 220f;
        [SerializeField, Range(.1f, .9f)] private float southeastTurnFraction = .65f;
        [SerializeField, Min(.1f)] private float preparationSeconds = 22f;
        [SerializeField, Min(.1f)] private float boostSeconds = 2.5f;
        [SerializeField, Min(.1f)] private float boostAccelerationSeconds = 1.6f;
        [SerializeField, Range(.1f, 1f)] private float patrolSpeedRatio = .35f;
        [SerializeField, Range(.1f, 1f)] private float escapeSpeedRatio = .5f;
        [SerializeField, Min(1f)] private float boostSpeedRatio = 4f;
        [SerializeField, Min(1f)] private float turnRate = 65f;
        [SerializeField, Min(0f)] private float edgeReserve = 310f;
#if UNITY_EDITOR
        [Header("Editor only: test near debug takeoff")]
        [SerializeField] private bool debugNearPlayer;
#endif
        private BoxCollider[] hitboxes;
        private AircraftRadar radar;
        private Afterburner playerBoost;
        private Camera viewCamera;
        private bool useSoutheastEscapeRoute;
        private bool transit;
        private Vector3 transitDestination;
        private GroundSurface transitSurface;
        internal bool WasAttacked { get; private set; }
        internal int HitPoints => hp;
        private Vector3 escapeDestination;
        private Renderer[] glow = new Renderer[2];
        private MaterialPropertyBlock properties;
        private OverlordEscapeVfx escapeVfx;
        private Vector3 authoredCenter, center, escapeHeading, deathStart, deathForward;
        private Quaternion rest, deathPose;
        private float patrolDistance, speed, timer, smokeDebt, deathSpeed;
        private float chargeDuration, chargeProgress, boostStartSpeed, boostTargetSpeed, boostRampSeconds;
        private int hp;
        private bool ready, falling, burst;
        public Phase State { get; private set; } = Phase.Patrol;
        public override bool IsAlive => ready && hp > 0 && State != Phase.Escaped;
        public override CombatTargetDomain Domain => CombatTargetDomain.Air;
        public Vector3 RadarPosition => transform.position;
        public Vector3 RadarForward => transform.forward;
        public float RadarThreatRadius => 0f;
        public bool IsRadarVisible => IsAlive && isActiveAndEnabled;
        public RadarContactType RadarKind => RadarContactType.Aircraft;
        public ObjectiveTargetState ObjectiveState => !ready ? ObjectiveTargetState.Pending :
            State == Phase.Destroyed ? ObjectiveTargetState.Destroyed :
            State == Phase.Escaped ? ObjectiveTargetState.Escaped :
            State == Phase.Boost ? ObjectiveTargetState.Escaping :
            State == Phase.Preparing ? ObjectiveTargetState.Charging : ObjectiveTargetState.Patrolling;
        public string ObjectiveStatus => ObjectiveStatusText.For(ObjectiveState);

#if UNITY_EDITOR
        public void ConfigureForAuthoring(MonoBehaviour sequence, MonoBehaviour fx,
            FlightController controller, Transform model, float floor)
        { launch = sequence; effects = fx; player = controller; visual = model; groundY = floor; }
#endif

        private void Start()
        {
            if (ready) return; // Runtime transit is initialized before Start.
            flightContext = launch as IAirTargetFlightContext;
            airEffects = effects as IAirTargetEffects;
            // Resolve the same fixed-world flight camera used by the combat HUD.
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var follow = root.GetComponentInChildren<ArcadeCameraFollow>(true);
                if (follow == null) continue;
                viewCamera = follow.GetComponent<Camera>();
                if (viewCamera != null) break;
            }
            Initialize();
        }

        // A mission may spawn the same combat prefab as a transit aircraft.
        // M01 keeps its serialized racetrack and escape tuning.
        internal bool BindTransit(IAirTargetFlightContext context, IAirTargetEffects fx,
            FlightController controller, Camera camera, Vector3 destination,
            GroundSurface surface, float chargeSeconds)
        {
            if (ready) return false;
            transit = true;
            flightContext = context;
            airEffects = fx;
            player = controller;
            viewCamera = camera;
            transitDestination = destination;
            transitSurface = surface;
            preparationSeconds = Mathf.Max(.1f, chargeSeconds);
            edgeReserve = 100f;
            return Initialize();
        }

        private bool Initialize()
        {
            hitboxes = GetComponents<BoxCollider>();
            if (flightContext == null || airEffects == null || player == null ||
                visual == null || hitboxes.Length == 0)
            { Debug.LogError("Overlord: missing or incompatible flight context/effects/player/visual references.", this); enabled = false; return false; }
            authoredCenter = transform.position;
            rest = visual.localRotation;
            radar = player.GetComponent<AircraftRadar>();
            playerBoost = player.GetComponent<Afterburner>();
            if (viewCamera == null)
                Debug.LogWarning("AE01D: flight camera missing; damage can still trigger escape.", this);
            var l = visual.Find("GlowL"); var r = visual.Find("GlowR");
            glow[0] = l != null ? l.GetComponent<Renderer>() : null;
            glow[1] = r != null ? r.GetComponent<Renderer>() : null;
            properties = new MaterialPropertyBlock();
            escapeVfx = new OverlordEscapeVfx(visual);
            ready = true;
            ResetTarget();
            radar?.Register(this);
            return true;
        }

        internal bool FlightActive => (transit || launch != null) && flightContext != null && flightContext.FlightActive;

        private void ResetTarget()
        {
            // Move the existing marker's runtime patrol north/west to leave
            // enough room for the full charge and the diagonal boost.
            center = authoredCenter + new Vector3(patrolCenterOffset.x, 0f, patrolCenterOffset.y);
            useSoutheastEscapeRoute = true;
            escapeHeading = Vector3.back;
            Rect operation = flightContext.OperationBounds;
            float inset = Mathf.Max(0f, edgeReserve) + 30f;
            escapeDestination = new Vector3(operation.xMax - inset, center.y, operation.yMin + inset);
#if UNITY_EDITOR
            if (debugNearPlayer)
            {
                // In-place combat trial independent of the distant objective sector.
                Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
                center = player.transform.position + forward * 165f;
                center.y = authoredCenter.y;
                escapeHeading = forward;
                useSoutheastEscapeRoute = false;
            }
#endif
            hp = Mathf.Max(1, maxHp);
            WasAttacked = false;
            State = Phase.Patrol;
            patrolDistance = Mathf.Max(10f, patrolLegHalfLength);
            timer = smokeDebt = 0f;
            falling = burst = false;
            speed = Mathf.Max(1f, player.CruiseSpeed * patrolSpeedRatio);
            visual.gameObject.SetActive(true);
            visual.localRotation = rest;
            var pivot = visual.Find("RadarPivot");
            if (pivot != null) pivot.localRotation = Quaternion.identity;
            foreach (var box in hitboxes) box.enabled = true;
            SetGlow(0f);
            escapeVfx?.Clear();
            if (transit) transform.position = authoredCenter;
            PlaceOnPatrol(0f);
        }

        // Equal-speed racetrack: long east/west straights joined by tangent
        // semicircles. No teleport or heading reversal at either endpoint.
        private void PlaceOnPatrol(float dt)
        {
            if (transit)
            {
                Vector3 delta = transitDestination - transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude < .01f) { Escape(); return; }
                transform.rotation = Quaternion.LookRotation(delta, Vector3.up);
                float travel = Mathf.Min(delta.magnitude, speed * dt);
                MoveForward(travel);
                if (travel >= delta.magnitude) Escape();
                return;
            }
            float h = Mathf.Max(10f, patrolLegHalfLength);
            float r = Mathf.Max(10f, patrolRadius);
            float straight = 2f * h, arc = Mathf.PI * r;
            patrolDistance = Mathf.Repeat(patrolDistance + speed * dt, 2f * (straight + arc));
            float d = patrolDistance;
            Vector3 offset, tangent;
            bool turning = false;
            if (d < straight)
            {
                offset = new Vector3(-h + d, 0f, r);
                tangent = Vector3.right;
            }
            else if ((d -= straight) < arc)
            {
                float a = d / r;
                offset = new Vector3(h + r * Mathf.Sin(a), 0f, r * Mathf.Cos(a));
                tangent = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
                turning = true;
            }
            else if ((d -= arc) < straight)
            {
                offset = new Vector3(h - d, 0f, -r);
                tangent = Vector3.left;
            }
            else
            {
                float a = (d - straight) / r;
                offset = new Vector3(-h - r * Mathf.Sin(a), 0f, -r * Mathf.Cos(a));
                tangent = new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a));
                turning = true;
            }
            transform.SetPositionAndRotation(center + offset, Quaternion.LookRotation(tangent, Vector3.up));
            visual.localRotation = Quaternion.RotateTowards(visual.localRotation,
                rest * Quaternion.Euler(0f, 0f, turning ? -8f : 0f), 35f * dt);
        }

        private float EscapeSpeed => Mathf.Max(1f, player.CruiseSpeed * escapeSpeedRatio);
        private float BoostTargetSpeed => Mathf.Max(player.CruiseSpeed * boostSpeedRatio,
            (playerBoost != null ? playerBoost.BoostSpeed : player.CruiseSpeed) * 2.5f);
        private float BoostDuration => Mathf.Max(.1f, boostSeconds);
        private float BoostRamp => Mathf.Clamp(boostAccelerationSeconds, .05f, BoostDuration * .8f);

        // Integral of v0 + (v1-v0) * smoothstep(t/ramp). Continuous speed
        // and acceleration at ignition and end of ramp, independent of FPS.
        private static float BoostDistance(float t, float initial, float target, float ramp)
        {
            float u = Mathf.Clamp01(t / ramp);
            return initial * t + (target - initial) *
                (ramp * (u * u * u - .5f * u * u * u * u) + Mathf.Max(0f, t - ramp));
        }

        private float RequiredBoostRoom => BoostDistance(BoostDuration, EscapeSpeed, BoostTargetSpeed, BoostRamp) + 12f;

        private bool VisibleToPlayer()
        {
            if (viewCamera == null || !viewCamera.isActiveAndEnabled) return false;
            Vector3 p = viewCamera.WorldToViewportPoint(transform.position);
            return p.z >= viewCamera.nearClipPlane && p.z <= viewCamera.farClipPlane &&
                p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f;
        }

        private void BeginPreparation()
        {
            State = Phase.Preparing;
            timer = chargeProgress = 0f;
            if (transit)
            {
                // Pick the nearest map edge once, on detection or first damage.
                useSoutheastEscapeRoute = false;
                Vector3 p = transform.position;
                escapeHeading = Vector3.right;
                float nearest = DistanceToEdge(p, escapeHeading);
                foreach (var direction in new[] { Vector3.left, Vector3.forward, Vector3.back })
                {
                    float distance = DistanceToEdge(p, direction);
                    if (distance < nearest) { nearest = distance; escapeHeading = direction; }
                }
                // A fixed test charge gives the player a readable attack window.
                chargeDuration = preparationSeconds;
                return;
            }
            // Budget charge time before the chase, so the glow reaches full
            // intensity even when the authored outbound reserve is tight.
            float room = DistanceToEdge(transform.position, escapeHeading) - edgeReserve;
            chargeDuration = Mathf.Clamp((room - RequiredBoostRoom) / EscapeSpeed,
                .1f, Mathf.Max(.1f, preparationSeconds));
        }

        private void BeginBoost()
        {
            State = Phase.Boost;
            timer = 0f;
            boostStartSpeed = speed;
            boostTargetSpeed = Mathf.Max(speed, BoostTargetSpeed);
            boostRampSeconds = BoostRamp;
        }

        private void Update()
        {
            if (!ready || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (MissionRetry.WasRequestedThisFrame(gameObject.scene))
            { ResetTarget(); return; }
            if (!FlightActive || Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;
            if (State == Phase.Destroyed) { if (falling) TickWreck(dt); return; }
            if (!IsAlive) return;
            Vector3 toPlayer = player.transform.position - transform.position; toPlayer.y = 0f;
            if (State == Phase.Patrol && (transit || toPlayer.sqrMagnitude <= visualDetectionRadius * visualDetectionRadius) &&
                VisibleToPlayer()) BeginPreparation();
            if (State == Phase.Patrol) PlaceOnPatrol(dt);
            else if (State == Phase.Preparing)
            {
                timer += dt;
                // First break south, then bank onto the safe southeast bearing.
                // Freeze this bearing on ignition; the boost stays a straight run.
                if (useSoutheastEscapeRoute && timer >= chargeDuration * southeastTurnFraction)
                {
                    Vector3 outbound = escapeDestination - transform.position;
                    outbound.y = 0f;
                    if (outbound.sqrMagnitude > 1f && outbound.z < 0f)
                        escapeHeading = outbound.normalized;
                }
                float turn = Vector3.SignedAngle(transform.forward, escapeHeading, Vector3.up);
                float yaw = Mathf.Clamp(turn, -turnRate * dt, turnRate * dt);
                transform.Rotate(Vector3.up, yaw, Space.World);
                speed = Mathf.MoveTowards(speed, EscapeSpeed, player.CruiseSpeed * dt);
                visual.localRotation = Quaternion.RotateTowards(visual.localRotation,
                    rest * Quaternion.Euler(0f, 0f, -Mathf.Clamp(turn, -15f, 15f)), 70f * dt);
                float room = DistanceToEdge(transform.position, escapeHeading) - edgeReserve;
                float charge = Mathf.Clamp01(timer / chargeDuration);
                // Approach the end of the charge if clearance shrinks earlier
                // than predicted. Keep the reserve; never force a boundary chase.
                float remaining = Mathf.Max(0f, room - RequiredBoostRoom);
                chargeProgress = transit ? charge : Mathf.Max(chargeProgress, Mathf.Max(charge,
                    1f - remaining / Mathf.Max(1f, EscapeSpeed * chargeDuration)));
                charge = chargeProgress;
                float pulse = .82f + .18f * Mathf.Sin(2f * Mathf.PI * timer * (1f + 1.5f * charge));
                SetGlow(charge * pulse * 1.8f);
                escapeVfx?.Charge(charge, pulse);
                // This frame belongs to preparation; move once at the current
                // speed, then start the boost clock on the next frame.
                float travelRoom = DistanceToEdge(transform.position, transform.forward) - edgeReserve;
                MoveForward(Mathf.Min(speed * dt, Mathf.Max(0f, travelRoom)));
                if (timer >= chargeDuration || (!transit && room <= RequiredBoostRoom + speed * dt))
                    BeginBoost();
            }
            else if (State == Phase.Boost)
            {
                float previous = timer;
                timer = Mathf.Min(BoostDuration, timer + dt);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(escapeHeading, Vector3.up), turnRate * 2f * dt);
                float thrust = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timer / boostRampSeconds));
                speed = Mathf.Lerp(boostStartSpeed, boostTargetSpeed, thrust);
                visual.localRotation = Quaternion.RotateTowards(visual.localRotation, rest, 100f * dt);
                SetGlow(Mathf.Lerp(1.8f, 3.1f, thrust));
                escapeVfx?.Boost(thrust, timer);
                float distance = BoostDistance(timer, boostStartSpeed, boostTargetSpeed, boostRampSeconds)
                    - BoostDistance(previous, boostStartSpeed, boostTargetSpeed, boostRampSeconds);
                // Terminal state is still a successful escape, not a kill.
                float room = DistanceToEdge(transform.position, transform.forward) - edgeReserve;
                MoveForward(Mathf.Min(distance, Mathf.Max(0f, room)));
                if (timer >= BoostDuration || room <= distance) Escape();
            }
            if (IsAlive && hp <= maxHp * .6f) Trail(dt, 7f, false);
        }

        private float DistanceToEdge(Vector3 p, Vector3 direction)
        {
            Rect b = flightContext.OperationBounds;
            float tx = direction.x > .0001f ? (b.xMax - p.x) / direction.x :
                direction.x < -.0001f ? (b.xMin - p.x) / direction.x : float.PositiveInfinity;
            float tz = direction.z > .0001f ? (b.yMax - p.z) / direction.z :
                direction.z < -.0001f ? (b.yMin - p.z) / direction.z : float.PositiveInfinity;
            return Mathf.Max(0f, Mathf.Min(tx, tz));
        }

        private void MoveForward(float distance) { transform.position += transform.forward * distance; }

        private void Escape()
        {
            State = Phase.Escaped;
            SetGlow(0f);
            escapeVfx?.Clear();
            foreach (var box in hitboxes) box.enabled = false;
            visual.gameObject.SetActive(false);
        }

        private void SetGlow(float strength)
        {
            foreach (var renderer in glow)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(properties);
                properties.SetColor("_EmissionColor", new Color(.035f, .12f, .16f) + new Color(.1f, .8f, 1f) * strength);
                renderer.SetPropertyBlock(properties);
            }
        }

        public override bool ApplyDamage(Vector3 point, int damage)
        {
            if (!IsAlive || damage <= 0 || !FlightActive) return false;
            WasAttacked = true;
            hp = Mathf.Max(0, hp - damage);
            if (State == Phase.Patrol && hp > 0) BeginPreparation();
            if (hp == 0)
            {
                State = Phase.Destroyed; falling = true; timer = smokeDebt = 0f;
                deathStart = transform.position; deathForward = transform.forward; deathPose = visual.localRotation;
                deathSpeed = Mathf.Min(speed, player.CruiseSpeed * 1.2f);
                foreach (var box in hitboxes) box.enabled = false;
                SetGlow(0f);
                escapeVfx?.Clear();
                airEffects.AirBurst(point, deathForward);
            }
            return true;
        }

        private void TickWreck(float dt)
        {
            timer += dt;
            float u = Mathf.Clamp01((timer - .5f) / 3.3f);
            Vector3 p = deathStart + deathForward * (deathSpeed * (timer + .08f * timer * timer));
            float floor = transitSurface != null ? transitSurface.HeightOr(p, groundY) : groundY;
            p.y = Mathf.Lerp(deathStart.y, floor + 8f, u * u);
            transform.position = p;
            var pose = rest * Quaternion.Euler(Mathf.Lerp(0f, 52f, u), 0f, Mathf.Lerp(-12f, -62f, u));
            visual.localRotation = Quaternion.Slerp(deathPose, pose, Mathf.SmoothStep(0f, 1f, timer / .55f));
            Trail(dt, 26f, true);
            if (!burst && timer >= 1f)
            {
                burst = true;
                airEffects.AirBurst(visual.TransformPoint(new Vector3(-5f, .2f, -6f)), deathForward);
                airEffects.AirBurst(visual.TransformPoint(new Vector3(5f, .2f, -6f)), deathForward);
            }
            if (u >= 1f)
            { falling = false; visual.gameObject.SetActive(false); airEffects.GroundBurst(new Vector3(p.x, floor + 1f, p.z), deathForward); }
        }

        private void Trail(float dt, float rate, bool burning)
        {
            smokeDebt = Mathf.Min(8f, smokeDebt + dt * rate);
            while (smokeDebt >= 1f)
            {
                smokeDebt -= 1f;
                float x = Random.value < .5f ? -5.15f : 5.15f;
                airEffects.EmitSmoke(visual.TransformPoint(new Vector3(x, .28f, -10.5f)), burning);
            }
        }

        private void OnDisable() { escapeVfx?.Clear(); }

        private void OnDestroy()
        {
            escapeVfx?.Dispose();
            if (radar != null) radar.Unregister(this);
        }
    }
}
