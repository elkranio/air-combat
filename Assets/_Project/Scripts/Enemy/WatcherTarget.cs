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
        // Production data is authored once on the combat prefab. The encounter
        // supplies scene-owned services; standalone comparisons keep their explicit bindings.
        [SerializeField] private ImpactSurfaceProfile productionImpactProfile;
        [SerializeField] private AircraftBreakupSet productionBreakupSet;
        private BoxCollider[] hitboxes;
        private Transform rotor;
        private System.Func<bool> canRun;
        private IAirTargetEffects effects;
        private LocalizedDamageTrail damageTrail;
        private DamageTrailPool crashFx;
        private AircraftBreakupRig breakup;
        private CrashTerrainQuery crashTerrain;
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
            crashFx = pool;
        }
        internal void ConfigureBreakup(AircraftBreakupSet set, Transform owner, IGroundImpactResponse groundResponse = null, CrashTerrainQuery terrain = null)
        {
            crashTerrain = terrain;
            breakup?.Dispose();
            breakup = set ? new AircraftBreakupRig(visual, owner, set, crashFx, groundResponse, terrain) : null;
            if (set && !breakup.IsReady) Debug.LogError("DEATH01: breakup bindings do not match " + name, this);
        }

        internal bool BindProductionDestruction(DamageTrailPool pool, Transform owner,
            IGroundImpactResponse response, CrashTerrainQuery terrain)
        {
            if (!initialized || pool == null || !pool.IsActive || !productionImpactProfile ||
                !productionBreakupSet || terrain == null) return false;
            // A single profile component is shared by the existing Watcher hitboxes.
            // Bind at startup, not per hit, and leave the sandbox's own overrides untouched.
            var surface = GetComponent<ImpactSurface>();
            if (surface && surface.Resolve(ImpactWeaponKind.Autocannon) != productionImpactProfile)
                return false;
            ConfigureDamageTrail(pool);
            ConfigureBreakup(productionBreakupSet, owner, response, terrain);
            if (breakup == null || !breakup.IsReady) return false;
            if (!surface)
            {
                surface = gameObject.AddComponent<ImpactSurface>();
                surface.Configure(productionImpactProfile);
            }
            return true;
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
        private Vector3 deathPlanarVelocity;
        private float deathSinkSpeed, deathSpinAngle;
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
            deathPlanarVelocity = Vector3.zero;
            deathSinkSpeed = deathSpinAngle = 0f;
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
                    deathPlanarVelocity = fallForward * speed;
                    deathSinkSpeed = deathSpinAngle = 0f;
                    var section = SelectBreakup(visual.InverseTransformPoint(point));
                    var part = breakup.Detach(section, ImpactVelocity);
                    if (part && damageTrail != null) damageTrail.Transfer(section, part);
                }
                effects.AirBurst(point, fallForward);
            }
            return true;
        }

        // F10 review only: real lethal hit and fall, at a controllable location.
        internal bool DropForTerrainReview(Vector3 point, Vector3 heading, bool wing)
        {
            if (!IsAlive || !canRun() || crashTerrain == null || breakup == null || !breakup.IsReady) return false;
            heading.y=0f; heading=heading.normalized;
            if (heading.sqrMagnitude < .01f) heading=Vector3.forward;
            point -= heading*10f;
            point.y = crashTerrain.Height(point,groundY)+24f;
            transform.SetPositionAndRotation(point,Quaternion.LookRotation(heading,Vector3.up));
            visual.localRotation=visualRest;
            if (!ApplyDamage(visual.TransformPoint(wing ? new Vector3(-6f,.3f,0f) : Vector3.zero),hp)) return false;
            deathPlanarVelocity=heading*5f;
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
            // Ground fragments and wreck fire have their own lifetime after impact.
            if (reviewedDeath) breakup.TickGround(dt);
            // The detached part has an independent flight lifetime, even after the body lands.
            if (reviewedDeath && breakup.IsFlying)
            {
                if (crashTerrain == null) breakup.Tick(dt, groundY);
                else
                {
                    float left=dt;
                    while (left>0f && breakup.IsFlying)
                    { float step=Mathf.Min(left,1f/30f); breakup.Tick(step,groundY); left-=step; }
                }
                if (breakup.IsFlying && damageTrail != null && damageTrail.OnDetachedPart)
                    damageTrail.Tick(dt, breakup.DetachedVelocity, breakup.DetachedTransform.forward);
            }
            if (!falling) return;
            fallTime += dt;
            if (rotor != null) rotor.Rotate(0f, 0f, Mathf.Lerp(780f, 0f, Mathf.Clamp01(fallTime / 2f)) * dt, Space.Self);
            if (reviewedDeath)
            {
                if (crashTerrain == null) TickReviewedFall(dt);
                else
                {
                    fallTime-=dt;
                    float left=dt;
                    while (left>0f && falling)
                    { float step=Mathf.Min(left,1f/30f); fallTime+=step; TickReviewedFall(step); left-=step; }
                }
                return;
            }
            // Legacy mission fall is intentionally unchanged.
            const float glide = .65f, descent = 3.15f;
            float u = Mathf.Clamp01((fallTime - glide) / descent);
            float sink = u * u;
            Vector3 next = fallStart + fallForward * (speed * (fallTime + .12f * fallTime * fallTime));
            next.y = Mathf.Lerp(fallStart.y, groundY + 8f, sink);
            transform.position = next;
            // Blend from the actual hit-frame pose, continuing the patrol bank.
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fallTime / .65f));
            float roll = (clockwise ? 1f : -1f) * Mathf.Lerp(14f, 65f, u);
            float pitch = Mathf.Lerp(0f, 58f, u);
            Quaternion deathPose = visualRest * Quaternion.Euler(pitch, 0f, roll);
            visual.localRotation = Quaternion.Slerp(fallStartRotation, deathPose, blend);
            Trail(dt, 23f, true);
            if (!detonated && fallTime >= 1.05f)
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

        // Installed review only: accelerating fall, continuous roll and CRASH01
        // transition from airborne geometry to compact grounded wreckage.
        private void TickReviewedFall(float dt)
        {
            AircraftSection lost = breakup.LostSection;
            bool wing = lost == AircraftSection.LeftWing || lost == AircraftSection.RightWing;
            bool tail = lost == AircraftSection.Tail;
            float sign = wing ? (lost == AircraftSection.LeftWing ? 1f : -1f) : (clockwise ? 1f : -1f);
            float glide = wing ? .25f : tail ? .12f : .55f;
            float loss = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fallTime / glide));
            // Arcadey loss of lift, followed by sustained gravity. Speed is
            // never interpolated against a prescribed end time or altitude.
            float gravity = Mathf.Lerp(3f, tail ? 34f : wing ? 29f : 26f, loss);
            float yawRate = wing ? -sign * Mathf.Lerp(5f, 24f, Mathf.Clamp01(fallTime / 1.5f)) :
                tail ? -sign * Mathf.Lerp(4f, 13f, Mathf.Clamp01(fallTime / 1.3f)) : -sign * 4f;
            Vector3 heading = Quaternion.AngleAxis(yawRate * dt, Vector3.up) * deathPlanarVelocity.normalized;
            float planarSpeed = deathPlanarVelocity.magnitude;
            float forwardAccel = Mathf.Lerp(0f, tail ? 10f : 8f, loss);
            Vector3 next = transform.position + heading * ((planarSpeed + .5f * forwardAccel * dt) * dt)
                + Vector3.down * ((deathSinkSpeed + .5f * gravity * dt) * dt);
            deathPlanarVelocity = heading * (planarSpeed + forwardAccel * dt);
            deathSinkSpeed += gravity * dt;
            Vector3 fallVelocity = deathPlanarVelocity + Vector3.down * deathSinkSpeed;
            transform.position = next;
            // Aim the glide along the actual curved trajectory, then apply
            // continuous local-axis spin. No capped pose or shortest-path
            // quaternion interpolation after the initial transition.
            float yaw = Vector3.SignedAngle(fallForward, heading, Vector3.up);
            float dive = Mathf.Atan2(deathSinkSpeed, Mathf.Max(1f, planarSpeed)) * Mathf.Rad2Deg;
            if (wing)
            {
                deathSpinAngle += sign * Mathf.Lerp(48f, 255f, Mathf.Clamp01(fallTime / 1.8f)) * dt;
                visual.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(dive, 0f, 0f)
                    * fallStartRotation * Quaternion.AngleAxis(deathSpinAngle, Vector3.forward);
            }
            else if (tail)
            {
                // Tail loss causes a steep unstable dive, not end-over-end flips.
                // Slower axial spin than a missing wing, with gentle yaw oscillation.
                deathSpinAngle += sign * Mathf.Lerp(28f, 112f, Mathf.Clamp01(fallTime / 1.65f)) * dt;
                float wobble = 6f * Mathf.Sin(fallTime * 4.1f) * loss;
                visual.localRotation = Quaternion.Euler(0f, yaw + wobble, 0f)
                    * Quaternion.Euler(dive, 0f, 0f) * fallStartRotation
                    * Quaternion.AngleAxis(deathSpinAngle, Vector3.forward);
            }
            else
            {
                float bank = sign * Mathf.Lerp(0f, 35f, Mathf.Clamp01(fallTime / 1.4f));
                visual.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(dive, 0f, 0f)
                    * fallStartRotation * Quaternion.AngleAxis(bank, Vector3.forward);
            }
            // Sample the retained model's extremities, not a fixed +8 altitude.
            // A missing wing/fin is excluded, so invisible geometry cannot trigger contact.
            Vector3 touch = LowestContact(lost, out float gap);
            bool contact = gap <= 0f;
            if (!contact && damageTrail != null && !damageTrail.OnDetachedPart)
                damageTrail.Tick(dt, fallVelocity, visual.forward);
            if (contact)
            {
                transform.position -= Vector3.up * gap;
                touch.y -= gap;
                // Wreck appears near the body's projected center, biased toward
                // the first contact point; the burst masks the change in scale.
                Vector3 crash = Vector3.Lerp(transform.position, touch, .30f);
                crash.y = crashTerrain != null ? crashTerrain.Height(crash,groundY) : groundY;
                falling = false;
                visual.gameObject.SetActive(false);
                if (!breakup.LandBody(crash, heading, fallVelocity, groundY))
                    effects.GroundBurst(crash + Vector3.up, heading);
            }
        }

        private Vector3 LowestContact(AircraftSection lost, out float gap)
        {
            Vector3 lowest = visual.TransformPoint(new Vector3(0f,-1.3f,0f));
            gap = ContactGap(lowest);
            ConsiderContact(ref lowest, ref gap, new Vector3(0f,-2.33f,5.8f)); // camera pod
            ConsiderContact(ref lowest, ref gap, new Vector3(0f,.16f,9f));
            ConsiderContact(ref lowest, ref gap, new Vector3(0f,.15f,-8.7f));
            if (lost != AircraftSection.LeftWing)
            {
                ConsiderContact(ref lowest, ref gap, new Vector3(-12.5f,-.22f,-1.38f));
                ConsiderContact(ref lowest, ref gap, new Vector3(-12.5f,-.22f,.73f));
            }
            else ConsiderContact(ref lowest, ref gap, new Vector3(-2.5f,-.22f,-1.9f));
            if (lost != AircraftSection.RightWing)
            {
                ConsiderContact(ref lowest, ref gap, new Vector3(12.5f,-.22f,-1.38f));
                ConsiderContact(ref lowest, ref gap, new Vector3(12.5f,-.22f,.73f));
            }
            else ConsiderContact(ref lowest, ref gap, new Vector3(2.5f,-.22f,-1.9f));
            if (lost != AircraftSection.Tail)
            {
                ConsiderContact(ref lowest, ref gap, new Vector3(-3.7f,-1.86f,-8.15f));
                ConsiderContact(ref lowest, ref gap, new Vector3(3.7f,-1.86f,-8.15f));
            }
            return lowest;
        }
        private float ContactGap(Vector3 p) => p.y-(crashTerrain != null ? crashTerrain.Height(p,groundY) : groundY);
        private void ConsiderContact(ref Vector3 lowest, ref float gap, Vector3 local)
        {
            Vector3 p = visual.TransformPoint(local);
            float d = ContactGap(p);
            if (d < gap) { gap=d; lowest=p; }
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
