using UnityEngine;

namespace AirCombat
{
    // Passive arcade recon craft. The composition supplies flight availability and effects.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    [DefaultExecutionOrder(-25)] // After shared retry/FX (-30), before Overlord (-20).
    public sealed class WatcherTarget : AirDamageableTarget, IRadarAirContact, IObjectiveTarget
    {
        [SerializeField] private Transform visual;
        [SerializeField, Min(1)] private int maxHp = 10;
        [SerializeField, Min(10f)] private float patrolRadius = 45f;
        [SerializeField] private float initialAngle;
        [SerializeField] private bool clockwise;
        private BoxCollider[] hitboxes;
        private Transform rotor;
        private System.Func<bool> canRun;
        private IAirTargetEffects effects;
        private LocalizedDamageTrail damageTrail;
        private AircraftBreakupRig breakup;
        private bool reviewedDeath;
        // RE01 permitted damage regions: original OBJ dorsal strips, wing root,
        // main wing, neutralized band and V-tail. Exclude ivory endcaps and rotor.
        // +Z is nose; local positions interpolate on the selected triangle.
        private static readonly DamageTrailRegion[] DamageRegions = BuildDamageRegions();
        private static DamageTrailRegion[] BuildDamageRegions()
        {
            var result = new System.Collections.Generic.List<DamageTrailRegion>(52);
            var spine = new[] {
                new Vector3(0f,.83f,-8f), new Vector3(0f,1f,-6.7f),
                new Vector3(0f,1f,-3f), new Vector3(0f,1.12f,1.8f),
                new Vector3(0f,1.66f,4.9f), new Vector3(0f,1.6f,7.2f)
            };
            var shoulder = new[] {
                new Vector3(.31f,.738897f,-8f), new Vector3(.475f,.882102f,-6.7f),
                new Vector3(.525f,.866025f,-3f), new Vector3(.65f,.969948f,1.8f),
                new Vector3(.76f,1.461718f,4.9f), new Vector3(.65f,1.428513f,7.2f)
            };
            for (int i = 0; i < spine.Length - 1; i++)
            {
                // Exact diagonals of RE01_Upper.obj, including mirrored side.
                AddDamageQuad(result, shoulder[i], spine[i], spine[i+1], shoulder[i+1]);
                AddDamageQuad(result, spine[i], MirrorDamage(shoulder[i]),
                    MirrorDamage(shoulder[i+1]), spine[i+1]);
            }
            // Equipment cover is part of the visible top skin over the spine.
            AddDamageQuad(result, new Vector3(-.36f,1.41f,-.25f), new Vector3(.36f,1.41f,-.25f),
                new Vector3(.36f,1.41f,2.25f), new Vector3(-.36f,1.41f,2.25f));
            for (int side = -1; side <= 1; side += 2)
            {
                AddDamageQuad(result, new Vector3(side*.65f,.3f,2.1f), new Vector3(side*2.5f,.3f,1.7f),
                    new Vector3(side*2.5f,.3f,-1.9f), new Vector3(side*.65f,.3f,-2.3f));
                AircraftSection wing = side < 0 ? AircraftSection.LeftWing : AircraftSection.RightWing;
                AddDamageQuad(result, new Vector3(side*2.5f,.3f,1.7f), new Vector3(side*9.8f,.3f,.85f),
                    new Vector3(side*9.8f,.3f,-1.45f), new Vector3(side*2.5f,.3f,-1.9f), wing);
                AddDamageQuad(result, new Vector3(side*9.8f,.3f,.85f), new Vector3(side*10.85f,.3f,.73f),
                    new Vector3(side*10.85f,.3f,-1.38f), new Vector3(side*9.8f,.3f,-1.45f), wing);
                // Outer wing panel, stopping before the accepted I1 ivory tip (X=11.7).
                AddDamageQuad(result, new Vector3(side*10.85f,.3f,.73f), new Vector3(side*11.6f,.3f,.61636f),
                    new Vector3(side*11.6f,.3f,-1.25273f), new Vector3(side*10.85f,.3f,-1.38f), wing);
                // Upper faces of the actual RE01 Equipment V-tail, exact diagonal.
                AddDamageQuad(result, new Vector3(side*.42f,.34f,-7.55f), new Vector3(side*3.7f,-1.44f,-8.15f),
                    new Vector3(side*3.7f,-1.44f,-6.8f), new Vector3(side*.42f,.34f,-4.9f), AircraftSection.Tail);
            }
            return result.ToArray();
        }
        private static Vector3 MirrorDamage(Vector3 p) => new Vector3(-p.x,p.y,p.z);
        private static void AddDamageQuad(System.Collections.Generic.List<DamageTrailRegion> result,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, AircraftSection section = AircraftSection.Body)
        {
            result.Add(new DamageTrailRegion(a,b,c,section));
            result.Add(new DamageTrailRegion(a,c,d,section));
        }
        internal void ConfigureDamageTrail(DamageTrailPool pool)
        {
            damageTrail = new LocalizedDamageTrail(visual, DamageRegions, pool);
        }
        internal void ConfigureBreakup(AircraftBreakupSet set, Transform owner)
        {
            breakup?.Dispose();
            breakup = set ? new AircraftBreakupRig(visual, owner, set) : null;
            if (set && !breakup.IsReady) Debug.LogError("DEATH01: breakup bindings do not match " + name, this);
        }

        private static AircraftSection SelectBreakup(Vector3 p)
        {
            // Deliberate model-local kill zones, not a random dismemberment roll.
            float x = Mathf.Abs(p.x);
            if (x >= 2.5f && x <= 13f && p.z >= -2.35f && p.z <= 2.15f)
                return p.x < 0f ? AircraftSection.LeftWing : AircraftSection.RightWing;
            if (x >= 1.15f && x <= 4.1f && p.z >= -8.45f && p.z <= -4.7f)
                return AircraftSection.Tail;
            return AircraftSection.Body;
        }

        private Vector3 center, fallStart, fallForward;
        private Quaternion visualRest, fallStartRotation;
        private float angle, speed, fallTime, smokeDebt, groundY;
        private int hp;
        private bool initialized, falling, detonated;
        public override bool IsAlive => initialized && hp > 0;
        public ObjectiveTargetState ObjectiveState => !initialized ? ObjectiveTargetState.Pending :
            hp <= 0 ? ObjectiveTargetState.Destroyed : ObjectiveTargetState.Patrolling;
        public override CombatTargetDomain Domain => CombatTargetDomain.Air;
        public override Vector3 ImpactVelocity => initialized ? transform.forward * speed : Vector3.zero;
        public Vector3 RadarPosition => transform.position;
        public Vector3 RadarForward => transform.forward;
        public float RadarThreatRadius => 0f;
        public bool IsRadarVisible => IsAlive && isActiveAndEnabled;
        public RadarContactType RadarKind => RadarContactType.Aircraft;

#if UNITY_EDITOR
        public void ConfigureForAuthoring(Transform model, float radius, float phase, bool reverse)
        { visual = model; patrolRadius = radius; initialAngle = phase; clockwise = reverse; }
#endif
        internal bool Initialize(System.Func<bool> canRun, IAirTargetEffects effects, float patrolSpeed, float floor)
        {
            hitboxes = GetComponents<BoxCollider>();
            if (visual == null || hitboxes.Length == 0 || canRun == null || effects == null) return false;
            rotor = visual.Find("PusherRotor");
            if (!initialized)
            {
                center = transform.position;
                visualRest = visual.localRotation;
            }
            this.canRun = canRun;
            this.effects = effects;
            speed = Mathf.Max(1f, patrolSpeed);
            groundY = floor;
            initialized = true;
            ResetTarget();
            return true;
        }

        private void Update()
        {
            if (!initialized || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (MissionRetry.WasRequestedThisFrame(gameObject.scene))
            {
                ResetTarget();
                return;
            }
            if (canRun()) Tick(Time.deltaTime);
        }

        private void ResetTarget()
        {
            if (!initialized) return;
            hp = Mathf.Max(1, maxHp);
            breakup?.Reset();
            reviewedDeath = false;
            damageTrail?.Reset();
            angle = initialAngle * Mathf.Deg2Rad;
            fallTime = smokeDebt = 0f;
            falling = detonated = false;
            visual.gameObject.SetActive(true);
            visual.localRotation = visualRest;
            foreach (var box in hitboxes) box.enabled = true;
            if (rotor != null) rotor.localRotation = Quaternion.identity;
            PlaceOnPatrol();
        }

        private void PlaceOnPatrol()
        {
            float sign = clockwise ? -1f : 1f;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * sign;
            transform.SetPositionAndRotation(center + offset * patrolRadius, Quaternion.LookRotation(tangent, Vector3.up));
        }

        public override bool ApplyDamage(Vector3 point, int damage)
        {
            if (!IsAlive || damage <= 0 || !canRun()) return false;
            int previousHp = hp;
            hp = Mathf.Max(0, hp - damage);
            damageTrail?.OnDamage(previousHp, hp, maxHp, point, ImpactVelocity);
            if (hp == 0)
            {
                // Count this kill immediately; the wreck is no longer a target.
                foreach (var box in hitboxes) box.enabled = false;
                falling = true;
                fallTime = smokeDebt = 0f;
                fallStart = transform.position;
                fallForward = transform.forward;
                fallStartRotation = visual.localRotation;
                reviewedDeath = breakup != null && breakup.IsReady;
                if (reviewedDeath)
                {
                    var section = SelectBreakup(visual.InverseTransformPoint(point));
                    var part = breakup.Detach(section, ImpactVelocity);
                    if (part && damageTrail != null) damageTrail.Transfer(section, part);
                }
                effects.AirBurst(point, fallForward);
            }
            return true;
        }

        private void Tick(float dt)
        {
            if (!initialized || dt <= 0f) return;
            if (IsAlive)
            {
                if (rotor != null) rotor.Rotate(0f, 0f, 780f * dt, Space.Self);
                angle = Mathf.Repeat(angle + (clockwise ? -1f : 1f) * speed / Mathf.Max(10f, patrolRadius) * dt, 2f * Mathf.PI);
                PlaceOnPatrol();
                float damage = 1f - (float)hp / Mathf.Max(1, maxHp);
                visual.localRotation = visualRest * Quaternion.Euler(0f, 0f, (clockwise ? 1f : -1f) * (4f + damage * 7f));
                bool handled = damageTrail != null && damageTrail.Tick(dt, ImpactVelocity, transform.forward);
                if (!handled && damage >= .4f) Trail(dt, 5f + damage * 7f, false);
                return;
            }
            // The detached part has an independent flight lifetime, even after the body lands.
            if (reviewedDeath && breakup.IsFlying)
            {
                breakup.Tick(dt, groundY);
                if (breakup.IsFlying && damageTrail != null && damageTrail.OnDetachedPart)
                    damageTrail.Tick(dt, breakup.DetachedVelocity, breakup.DetachedTransform.forward);
            }
            if (!falling) return;
            fallTime += dt;
            if (rotor != null) rotor.Rotate(0f, 0f, Mathf.Lerp(780f, 0f, Mathf.Clamp01(fallTime / 2f)) * dt, Space.Self);
            // Short burning glide followed by an accelerating nose-down descent.
            AircraftSection lost = reviewedDeath ? breakup.LostSection : AircraftSection.Body;
            float glide = lost == AircraftSection.Tail ? .15f : .65f;
            float descent = lost == AircraftSection.Tail ? 2.65f : 3.15f;
            float u = Mathf.Clamp01((fallTime - glide) / descent);
            float sink = u * u;
            Vector3 next = fallStart + fallForward * (speed * (fallTime + .12f * fallTime * fallTime));
            next.y = Mathf.Lerp(fallStart.y, groundY + 8f, sink);
            Vector3 fallVelocity = (next - transform.position) / dt;
            transform.position = next;
            // Blend from the actual hit-frame pose, continuing the patrol bank.
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fallTime / .65f));
            float roll = (clockwise ? 1f : -1f) * Mathf.Lerp(14f, 65f, u);
            float pitch = Mathf.Lerp(0f, 58f, u);
            if (lost == AircraftSection.LeftWing || lost == AircraftSection.RightWing)
            {
                // +Z forward; positive Z roll lowers the left wing.
                float sign = lost == AircraftSection.LeftWing ? 1f : -1f;
                roll = sign * Mathf.Lerp(28f, 145f, Mathf.SmoothStep(0f,1f,Mathf.Clamp01(fallTime / 1.7f)));
            }
            else if (lost == AircraftSection.Tail) pitch = Mathf.Lerp(12f, 82f, Mathf.Clamp01(fallTime / .95f));
            Quaternion deathPose = visualRest * Quaternion.Euler(pitch, 0f, roll);
            visual.localRotation = Quaternion.Slerp(fallStartRotation, deathPose, blend);
            if (reviewedDeath)
            {
                // No newly invented tail flame or delayed air explosions. Only
                // the critical source, on whichever section still owns it.
                if (damageTrail != null && !damageTrail.OnDetachedPart)
                    damageTrail.Tick(dt, fallVelocity, visual.forward);
            }
            else Trail(dt, 23f, true);
            if (!reviewedDeath && !detonated && fallTime >= 1.05f)
            {
                detonated = true;
                effects.AirBurst(visual.TransformPoint(new Vector3(-2f, .2f, -.8f)), fallForward);
                effects.AirBurst(visual.TransformPoint(new Vector3(.3f, .1f, -5.5f)), fallForward);
            }
            if (u >= 1f)
            {
                falling = false;
                visual.gameObject.SetActive(false);
                Vector3 nose = visual.TransformPoint(new Vector3(0f, .25f, 9f));
                effects.GroundBurst(new Vector3(nose.x, groundY + 1f, nose.z), fallForward);
            }
        }

        private void OnDestroy() { breakup?.Dispose(); }

        private void Trail(float dt, float rate, bool fire)
        {
            smokeDebt = Mathf.Min(8f, smokeDebt + dt * rate);
            while (smokeDebt >= 1f)
            {
                smokeDebt -= 1f;
                Vector3 p = visual.TransformPoint(new Vector3(Random.Range(-.65f, .65f), Random.Range(-.45f, .65f), Random.Range(-7f, -4f)));
                effects.EmitSmoke(p, fire);
            }
        }
    }
}
