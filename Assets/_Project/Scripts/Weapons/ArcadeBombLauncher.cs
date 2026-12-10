using UnityEngine;
using UnityEngine.Rendering;

namespace AirCombat
{
    // BOMB01: an unguided fictional game animation. The cross shows the
    // nominal straight-flight surface contact, not the turn-induced scatter.
    [DisallowMultipleComponent, DefaultExecutionOrder(240)]
    internal sealed class ArcadeBombLauncher : MonoBehaviour, ITriggeredWeapon, IMagazineHudStatus
    {
        [SerializeField, Min(.1f)] private float cooldown = 5f;
        [SerializeField, Min(.1f)] private float blastRadius = 9.6f;
        [SerializeField, Min(1)] private int damage = 3;
        [Header("Game animation (Unity units, not physical ordnance)")]
        [SerializeField, Min(.1f)] private float fallSeconds = .9f;
        [SerializeField, Min(0f)] private float forwardTravelScale = .648f;
        [SerializeField, Min(0f)] private float maxSideTravel = 10f;
        [SerializeField, Min(1f)] private float fullTurnRate = 125f;
        [SerializeField] private float waterSurfaceY = -16f;
        [Header("Surface cross")]
        [SerializeField, Min(.1f)] private float armLength = 4f;
        [SerializeField, Min(.1f)] private float centreGap = 1.5f;
        [SerializeField, Min(.05f)] private float strokeWidth = .65f;

        private const float StepSeconds = 1f / 30f;
        private const float MaxAge = 3f;
        private FlightController flight;
        private PlayerWeaponTrigger trigger;
        private Collider ground;
        private BombCarrierSurface carrierSurface;
        private CombatHitFeedback feedback;
        private IBombReviewSurface reviewSurface;
        private System.Func<Vector3,Vector3,float,bool> reviewImpact;
        private Material bodyMaterial, markerMaterial;
        private readonly LineRenderer[] arms = new LineRenderer[4];
        private Transform bomb;
        private Clip clip;
        private float age, readyAt, lastYaw, turn;
        private bool heldLast = true, sampled, bound;
        private int drops, hits;

        public string HudName => "BOMB RACK";
        public string AmmoName => "FREE FALL BOMB";
        public int AmmoCapacity => 1;
        public int AmmoRemaining => Time.time >= readyAt ? 1 : 0;
        public float ReloadRemaining(float now) => Mathf.Max(0f, readyAt - now);
        public float Readiness01(float now) => Mathf.Clamp01(1f - ReloadRemaining(now) / Mathf.Max(.1f, cooldown));
        internal string Status => $"BOMB01 | {(AmmoRemaining > 0 ? "READY" : "RELOAD")} | DROPS {drops} / HITS {hits}";

        // Fixed visual offset and monotone falling arc. No seeking, target
        // memory, or correction; the marker evaluates the same clip without side offset.
        private struct Clip
        {
            internal Vector3 origin, offset;
            internal float duration;
            internal Vector3 At(float seconds)
            {
                float t = Mathf.Max(0f, seconds / duration);
                float u = Mathf.Clamp01(t);
                return origin + offset * (u * (2f - u)) - Vector3.up * (78f * (.22f*t + .78f*t*t));
            }
        }

        internal bool Bind(FlightController controller, PlayerWeaponTrigger input, Collider surface,
            CombatHitFeedback fx, Transform carrier = null, IBombReviewSurface contactReview = null,
            System.Func<Vector3,Vector3,float,bool> impactReview = null)
        {
            flight = controller; trigger = input; ground = surface; feedback = fx;
            reviewSurface = contactReview; reviewImpact = impactReview;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var effect = Shader.Find("AirCombat/SandboxEffect");
            if (!flight || !trigger || !ground || (!feedback && reviewImpact == null) || !lit || !effect) return false;
            carrierSurface = carrier ? new BombCarrierSurface(carrier) : null;
            bodyMaterial = new Material(lit) { name = "BOMB01 / olive shell" };
            bodyMaterial.SetColor("_BaseColor", new Color(.30f,.34f,.23f));
            bodyMaterial.SetFloat("_Smoothness", .10f);
            markerMaterial = new Material(effect) { name = "BOMB01 / surface cross", renderQueue = 3100 };
            for (int i = 0; i < arms.Length; i++)
            {
                var node = new GameObject("BOMB01 / cross arm " + i);
                node.transform.SetParent(transform, false);
                var line = node.AddComponent<LineRenderer>();
                line.sharedMaterial = markerMaterial;
                line.useWorldSpace = true; line.positionCount = 5;
                line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
                line.enabled = false;
                arms[i] = line;
            }
            bound = true;
            return true;
        }

        private Clip MakeClip(bool includeSide)
        {
            var root = flight.transform;
            Vector3 forward = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float speed = Mathf.Max(0f, flight.CurrentSpeed);
            float scale = speed / Mathf.Max(1f, flight.CruiseSpeed);
            return new Clip { origin = root.position - Vector3.up * 2f,
                duration = Mathf.Max(.1f, fallSeconds),
                offset = forward * (speed * Mathf.Max(0f, forwardTravelScale)) +
                    right * (includeSide ? turn * Mathf.Max(0f, maxSideTravel) * Mathf.Clamp(scale, .4f, 1.8f) : 0f) };
        }

        public void TickTrigger(bool held, float now)
        {
            if (!bound || !Application.isFocused) { CeaseFire(now); return; }
            float yaw = flight.transform.eulerAngles.y;
            turn = sampled && Time.deltaTime > .0001f ? Mathf.Clamp(
                Mathf.DeltaAngle(lastYaw, yaw) / (Time.deltaTime * Mathf.Max(1f, fullTurnRate)), -1f, 1f) : 0f;
            lastYaw = yaw; sampled = true;
            if (held && !heldLast && now >= readyAt && !bomb) Drop(now);
            heldLast = held;
        }

        private void Drop(float now)
        {
            clip = MakeClip(true); age = 0f;
            var root = new GameObject("BOMB01 / falling prop");
            root.transform.SetParent(transform, false);
            bomb = root.transform;
            bomb.SetPositionAndRotation(clip.origin, flight.transform.rotation);
            Part(PrimitiveType.Capsule, "Shell", Vector3.zero, new Vector3(1.6f,2.7f,1.6f), Quaternion.Euler(90f,0f,0f));
            Part(PrimitiveType.Cube, "Tail fins X", new Vector3(0f,0f,-1.9f), new Vector3(2.5f,.14f,1.3f), Quaternion.identity);
            Part(PrimitiveType.Cube, "Tail fins Y", new Vector3(0f,0f,-1.9f), new Vector3(.14f,2.5f,1.3f), Quaternion.identity);
            readyAt = now + Mathf.Max(.1f, cooldown); drops++;
        }

        private void Part(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name;
            go.transform.SetParent(bomb, false); go.transform.localPosition = pos;
            go.transform.localRotation = rotation; go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            go.GetComponent<Renderer>().sharedMaterial = bodyMaterial;
        }

        // Sample the authored mesh, not a fictional flat land plane. In the
        // river, use the saved M04 water surface above the submerged ground.
        private bool TrySurface(float x, float z, out Vector3 point)
        {
            Bounds b = ground.bounds;
            if (ground.Raycast(new Ray(new Vector3(x,b.max.y+1f,z), Vector3.down),
                out var hit, b.size.y+2f))
            {
                point = hit.point; point.y = Mathf.Max(point.y, waterSurfaceY);
                if (reviewSurface != null && reviewSurface.TryHeight(x,z,out float roof))
                    point.y = Mathf.Max(point.y,roof);
                return true;
            }
            point = default; return false;
        }

        private bool SurfaceContact(Vector3 from, Vector3 to, out Vector3 point, out float fraction, out bool onCarrier)
        {
            point = default; fraction = float.PositiveInfinity; onCarrier = false;
            Vector3 delta = to - from; float length = delta.magnitude;
            if (length <= .00001f) return false;
            if (ground.Raycast(new Ray(from,delta/length), out var hit, length))
            { point = hit.point; fraction = hit.distance / length; }
            if (from.y >= waterSurfaceY && to.y <= waterSurfaceY && from.y > to.y)
            {
                float t = (from.y-waterSurfaceY)/(from.y-to.y);
                Vector3 p = Vector3.Lerp(from,to,t);
                if (t < fraction && TrySurface(p.x,p.z,out var surface) && surface.y <= waterSurfaceY+.01f)
                { point = p; fraction = t; }
            }
            // Also handle a segment already overlapping the authored surface.
            if (float.IsPositiveInfinity(fraction) && to.y <= ground.bounds.max.y &&
                TrySurface(to.x,to.z,out var below) && to.y <= below.y)
            { point = below; fraction = 1f; }
            if (carrierSurface != null && carrierSurface.TryHit(from, to, out var shipHit, out float shipFraction)
                && shipFraction <= fraction)
            { point = shipHit; fraction = shipFraction; onCarrier = true; }
            if (reviewSurface != null && reviewSurface.TryContact(from,to,out var propHit,out float propFraction)
                && propFraction < fraction)
            { point = propHit; fraction = propFraction; onCarrier = false; }
            return !float.IsPositiveInfinity(fraction);
        }

        private bool Predict(Clip sample, out Vector3 point, out bool onCarrier)
        {
            Vector3 from = sample.origin;
            for (int i = 1; i <= 90; i++)
            {
                Vector3 to = sample.At(i*StepSeconds);
                if (SurfaceContact(from,to,out point,out _,out onCarrier)) return true;
                from = to;
            }
            point = default; onCarrier = false; return false;
        }

        private bool TryMarkerSurface(Vector3 sample, bool onCarrier, out Vector3 point, bool keepRoofHeight = true)
        {
            if (!onCarrier || carrierSurface == null)
            {
                bool valid = TrySurface(sample.x, sample.z, out point);
                // On an intact roof, keep the cross readable across its edges.
                if (valid && reviewSurface != null && keepRoofHeight) point.y = Mathf.Max(point.y,sample.y);
                return valid;
            }
            // Stay at least at impact height so an arm crossing the deck edge
            // never plunges into the water or disappears underneath the ship.
            point = sample;
            Vector3 top = new Vector3(sample.x, Mathf.Max(flight.transform.position.y, sample.y) + 1f, sample.z);
            Vector3 bottom = new Vector3(sample.x, sample.y - .01f, sample.z);
            if (carrierSurface.TryHit(top, bottom, out var hit, out _))
                point.y = Mathf.Max(sample.y, hit.y);
            return true;
        }

        // Uses the same game collision primitives as JDAM, but a blast rather
        // than a designation. No lock or target-specific motion.
        private bool FirstContact(Vector3 from, Vector3 to, out Vector3 point)
        {
            bool found = SurfaceContact(from,to,out point,out float best,out _);
            Vector3 delta = to-from; float length = delta.magnitude;
            if (length <= .00001f) return found;
            if (RadarTerrainObstacle.TryProjectileHit(gameObject.scene,from,to,out float at,out Vector3 rock) && at < best)
            { best = at; point = rock; found = true; }
            foreach (var hit in Physics.RaycastAll(from,delta/length,length,~0,QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider || hit.collider.gameObject.scene != gameObject.scene || hit.distance/length >= best) continue;
                var target = hit.collider.GetComponentInParent<DamageableTarget>();
                if (!target || target.Domain != CombatTargetDomain.Ground || !target.isActiveAndEnabled) continue;
                best = hit.distance/length; point = hit.point; found = true;
            }
            return found;
        }

        internal void TickProjectiles(float dt)
        {
            if (!bomb || dt <= 0f) return;
            float end = Mathf.Min(MaxAge, age+dt);
            while (age < end)
            {
                float nextAge = Mathf.Min(end, age+StepSeconds);
                if (nextAge <= age) break;
                Vector3 from = bomb.position, to = clip.At(nextAge);
                if (FirstContact(from,to,out Vector3 impact))
                {
                    bomb.position = impact;
                    float radius = Mathf.Max(.1f,blastRadius);
                    bool hit = GroundBlastDamage.Apply(impact,radius,Mathf.Max(1,damage)) > 0;
                    if (reviewImpact != null) hit |= reviewImpact(impact,(to-from)/(nextAge-age),radius);
                    else feedback.EmitTerrainCrash(impact);
                    if (hit) hits++;
                    CancelProjectiles(); return;
                }
                Vector3 tangent = to-from;
                if (tangent.sqrMagnitude > .000001f)
                {
                    Vector3 direction = tangent.normalized;
                    bomb.rotation = Quaternion.LookRotation(direction, Mathf.Abs(Vector3.Dot(direction,Vector3.up)) > .98f ? Vector3.forward : Vector3.up);
                }
                bomb.position = to; age = nextAge;
            }
            if (age >= MaxAge) CancelProjectiles(); // Outside the authored world: no airburst.
        }

        private void LateUpdate()
        {
            HideCross();
            if (!bound || !trigger.isActiveAndEnabled || !flight.isActiveAndEnabled ||
                !ReferenceEquals(trigger.SecondaryHudStatus,this) || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (!Predict(MakeClip(false),out Vector3 centre,out bool onCarrier)) return;
            bool keepRoofHeight = !(reviewSurface is CombinedBombReviewSurface combined) || combined.HasRoofAt(centre);
            Vector3 forward = Vector3.ProjectOnPlane(flight.transform.forward,Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up,forward);
            Color color = new Color(1f,.77f,.27f,AmmoRemaining > 0 ? .9f : .32f);
            for (int i = 0; i < arms.Length; i++)
            {
                Vector3 axis = i == 0 ? forward : i == 1 ? -forward : i == 2 ? right : -right;
                var line = arms[i]; bool valid = true;
                for (int j = 0; j < line.positionCount; j++)
                {
                    Vector3 p = centre + axis*(centreGap+armLength*j/(line.positionCount-1f));
                    if (!TryMarkerSurface(p,onCarrier,out var surface,keepRoofHeight)) { valid = false; break; }
                    line.SetPosition(j,surface+Vector3.up*.22f);
                }
                line.startWidth = line.endWidth = strokeWidth;
                line.startColor = line.endColor = color;
                line.enabled = valid;
            }
        }

        private void HideCross() { foreach (var line in arms) if (line) line.enabled = false; }
        public void CeaseFire(float now) { heldLast = true; sampled = false; turn = 0f; HideCross(); }
        internal void CancelProjectiles()
        {
            if (bomb) { bomb.gameObject.SetActive(false); Destroy(bomb.gameObject); }
            bomb = null;
        }
        internal void ResetTrial() { CeaseFire(Time.time); CancelProjectiles(); readyAt = 0f; drops = hits = 0; }
        private void OnDisable() { CeaseFire(Time.time); CancelProjectiles(); }
        private void OnDestroy()
        {
            foreach (var line in arms) if (line) Destroy(line.gameObject);
            if (bodyMaterial) Destroy(bodyMaterial);
            if (markerMaterial) Destroy(markerMaterial);
        }
    }
}
