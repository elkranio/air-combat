using UnityEngine;

namespace AirCombat
{
    // Independent fictional arcade effect: a pre-authored three-stage spline.
    // Static sandbox targets only; no physical guidance, seeker or flight simulation.
    internal sealed class JdamProjectile : MonoBehaviour
    {
        private Vector3 start, mid, apex, end, forward, along;
        private float duration, elapsed, kick;
        private int damage;
        private DamageableTarget target;
        private CombatHitFeedback feedback;
        internal bool AcceptedHit { get; private set; }

        internal static JdamProjectile Create(Transform owner, Vector3 start, Vector3 forward,
            DamageableTarget target, Vector3 point, JdamSettings settings,
            Material bodyMaterial, Material trailMaterial, CombatHitFeedback feedback)
        {
            var root = new GameObject("JDAM01 / arcade projectile");
            root.transform.SetParent(owner, false);
            root.transform.SetPositionAndRotation(start, Quaternion.LookRotation(forward, Vector3.up));
            var shot = root.AddComponent<JdamProjectile>();
            shot.start = start; shot.forward = forward; shot.target = target; shot.end = point;
            shot.feedback = feedback; shot.damage = Mathf.Max(1, settings.damage);
            shot.duration = Mathf.Max(.3f, settings.flightSeconds);
            Vector3 flat = Vector3.ProjectOnPlane(point - start, Vector3.up);
            shot.along = flat.sqrMagnitude > .001f ? flat.normalized : forward;
            shot.kick = Mathf.Min(12f, flat.magnitude * .20f);
            shot.mid = start + flat * .55f + Vector3.down * 10f;
            shot.apex = start + flat * .92f + Vector3.up * Mathf.Max(0f, settings.popUpHeight);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Temporary body";
            body.transform.SetParent(root.transform, false);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(.9f, 1.9f, .9f);
            var collider = body.GetComponent<Collider>();
            collider.enabled = false; Destroy(collider);
            body.GetComponent<Renderer>().sharedMaterial = bodyMaterial;
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = .28f; trail.minVertexDistance = .35f;
            trail.startWidth = .65f; trail.endWidth = .12f;
            trail.startColor = new Color(.86f, .91f, .94f, .85f);
            trail.endColor = new Color(.68f, .73f, .77f, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            return shot;
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u*u*u*a + 3f*u*u*t*b + 3f*u*t*t*c + t*t*t*d;
        }

        private Vector3 Evaluate(float t)
        {
            if (t <= .52f)
                return Curve(start, start + forward * kick + Vector3.down * 4f,
                    mid - along * kick, mid, t / .52f);
            if (t <= .78f)
                return Curve(mid, mid + along * kick,
                    apex - along * kick * .55f, apex, (t - .52f) / .26f);
            return Curve(apex, apex + along * kick * .25f,
                end + Vector3.up * Mathf.Max(8f, (apex.y - end.y) * .32f), end, (t - .78f) / .22f);
        }

        // Launcher owns lifetime, pause and reset. The projectile cannot retarget.
        internal bool Step(float dt)
        {
            elapsed = Mathf.Min(duration, elapsed + Mathf.Max(0f, dt));
            Vector3 from = transform.position;
            Vector3 next = Evaluate(Mathf.Clamp01(elapsed / duration));
            Vector3 tangent = next - from;
            if (tangent.sqrMagnitude > .000001f)
            {
                // Avoid a degenerate up vector during the steep visual dive.
                Vector3 heading = tangent.normalized;
                Vector3 up = Mathf.Abs(Vector3.Dot(heading, Vector3.up)) > .98f ? Vector3.forward : Vector3.up;
                transform.rotation = Quaternion.LookRotation(heading, up);
            }
            if (RadarTerrainObstacle.TryProjectileHit(gameObject.scene, from, next, out _, out Vector3 rock))
            {
                transform.position = rock;
                feedback?.EmitInterceptionBurst(rock, transform.forward);
                return false;
            }
            transform.position = next;
            if (elapsed < duration) return true;
            // Exactly one receiver, even when several sandbox targets overlap.
            if (JdamLauncher.Alive(target)) AcceptedHit = target.ApplyDamage(end, damage);
            if (!AcceptedHit) feedback?.EmitInterceptionBurst(end, transform.forward);
            return false;
        }
    }
}
