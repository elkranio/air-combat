using UnityEngine;

namespace AirCombat
{
    // Fictional arcade animation: short release, bounded horizontal glide and
    // terminal dive toward the locked game actor; not a physical weapon simulation.
    internal sealed class JdamProjectile : MonoBehaviour
    {
        private ArcadeFlight flight;
        private int damage;
        private Terrain terrain;
        private Collider trialGroundMesh;
        private DamageableTarget lockedTarget;
        private BoxCollider lockedBox;
        private CombatHitFeedback feedback;
        private TrailRenderer trail;
        private LineRenderer exhaust;
        internal bool AcceptedHit { get; private set; }

        internal static JdamProjectile Create(Transform owner, Vector3 start, Vector3 forward,
            float releaseSpeed, Vector3 point, Terrain terrain, JdamSettings settings,
            Material bodyMaterial, Material trailMaterial, CombatHitFeedback feedback, Collider trialGroundMesh = null,
            DamageableTarget lockedTarget = null, BoxCollider lockedBox = null)
        {
            var root = new GameObject("JDAM02 / arcade projectile");
            root.transform.SetParent(owner, false);
            root.transform.SetPositionAndRotation(start, Quaternion.LookRotation(forward, Vector3.up));
            var shot = root.AddComponent<JdamProjectile>();
            shot.flight = new ArcadeFlight(start, forward, releaseSpeed, point, settings);
            shot.terrain = terrain; shot.trialGroundMesh = trialGroundMesh;
            shot.lockedTarget = lockedTarget; shot.lockedBox = lockedBox;
            shot.feedback = feedback; shot.damage = Mathf.Max(1, settings.damage);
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
            trail.receiveShadows = false; trail.emitting = false;
            shot.trail = trail;
            var jet = new GameObject("Arcade ignition flash", typeof(LineRenderer));
            jet.transform.SetParent(root.transform, false);
            var exhaust = jet.GetComponent<LineRenderer>();
            exhaust.sharedMaterial = trailMaterial; exhaust.useWorldSpace = false;
            exhaust.positionCount = 2; exhaust.SetPosition(0, Vector3.back * 1.7f);
            exhaust.SetPosition(1, Vector3.back * 4f);
            exhaust.startWidth = .75f; exhaust.endWidth = .12f;
            exhaust.startColor = new Color(1f, .88f, .48f, 1f);
            exhaust.endColor = new Color(1f, .35f, .08f, .8f);
            exhaust.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            exhaust.receiveShadows = false; exhaust.enabled = false;
            shot.exhaust = exhaust;
            return shot;
        }

        // Value-only arcade motion; the projectile owns presentation and contact.
        private struct ArcadeFlight
        {
            private Vector3 start, heading, end;
            private float dropSeconds, dropElapsed, speed, glideSpeed, glideAge, glideSeconds;
            private float dropHeight, turnRemaining, turnRate, diveProgress;
            private bool wasAhead, passed;
            // JDAM08: game-art distances in Unity units. Not terrain following.
            private const float ReleaseDropUnits = 8f;
            private const float DiveStartDistance = 48f;
            private const float DiveContactDistance = 5f;
            private const float VisualDescentLimit = 480f;
            internal const float MaxStep = 1f / 90f;
            internal bool Expired => glideAge >= glideSeconds;

            internal ArcadeFlight(Vector3 start, Vector3 forward, float releaseSpeed,
                Vector3 point, JdamSettings settings)
            {
                this = default;
                this.start = start; heading = forward; end = point;
                dropSeconds = Mathf.Max(.1f, settings.dropSeconds);
                // Release height is independent of the target's elevation.
                dropHeight = start.y - ReleaseDropUnits;
                speed = Mathf.Max(0f, releaseSpeed);
                glideSpeed = Mathf.Max(1f, settings.glideSpeed);
                glideSeconds = Mathf.Max(.1f, settings.glideSeconds);
                turnRemaining = Mathf.Max(0f, settings.turnBudget);
                turnRate = Mathf.Max(0f, settings.turnRate);
            }

            // Track the same actor; the horizontal glide budget remains unchanged.
            internal void UpdateAim(Vector3 point) { end = point; }

            internal bool TryNext(ref float remaining, Vector3 from, out Vector3 next, out bool powered)
            {
                next = from; powered = false;
                while (remaining > .00001f)
                {
                    float step = Mathf.Min(remaining, MaxStep);
                    if (dropElapsed < dropSeconds) step = Mathf.Min(step, dropSeconds - dropElapsed);
                    else step = Mathf.Min(step, glideSeconds - glideAge);
                    if (step <= .00001f)
                    {
                        if (dropElapsed < dropSeconds) { dropElapsed = dropSeconds; continue; }
                        glideAge = glideSeconds;
                        return false;
                    }
                    remaining -= step;
                    if (dropElapsed < dropSeconds)
                    {
                        dropElapsed = Mathf.Min(dropSeconds, dropElapsed + step);
                        float t = Mathf.Clamp01(dropElapsed / dropSeconds);
                        next = from + heading * (speed * step);
                        next.y = Mathf.Lerp(start.y, dropHeight, t*t*(3f-2f*t));
                    }
                    else
                    {
                        powered = true;
                        glideAge += step;
                        Vector3 flat = Vector3.ProjectOnPlane(end - from, Vector3.up);
                        bool ahead = Vector3.Dot(heading, flat) > 0f;
                        if (wasAhead && !ahead) passed = true;
                        wasAhead |= ahead;
                        if (!passed && flat.sqrMagnitude > .0001f)
                        {
                            float angle = Vector3.SignedAngle(heading, flat, Vector3.up);
                            float limit = Mathf.Min(turnRemaining, turnRate * step);
                            float turn = Mathf.Clamp(angle, -limit, limit);
                            heading = Quaternion.Euler(0f, turn, 0f) * heading;
                            turnRemaining = Mathf.Max(0f, turnRemaining - Mathf.Abs(turn));
                        }
                        float previousSpeed = speed;
                        speed = Mathf.MoveTowards(speed, glideSpeed, Mathf.Abs(glideSpeed - speed) * 4f * step);
                        next = from + heading * ((previousSpeed + speed) * .5f * step);

                        // Stay at release height until the final approach. The
                        // descent is a one-way visual envelope, not a second
                        // steering system, and never climbs after a moving target.
                        if (!passed && Vector3.Dot(heading, flat) > 0f)
                        {
                            float distance = Vector3.ProjectOnPlane(end - next, Vector3.up).magnitude;
                            float progress = Mathf.Clamp01((DiveStartDistance - distance) /
                                (DiveStartDistance - DiveContactDistance));
                            diveProgress = Mathf.Max(diveProgress, progress);
                        }
                        else if (passed && diveProgress > 0f)
                        {
                            // Once committed, finish the descent even on a miss.
                            diveProgress = 1f;
                        }
                        float desiredHeight = Mathf.Lerp(dropHeight, Mathf.Min(dropHeight, end.y),
                            diveProgress * diveProgress);
                        // Bound the per-step visual descent, including very late
                        // release; actual contact still decides every hit.
                        next.y = Mathf.MoveTowards(from.y, Mathf.Min(from.y, desiredHeight),
                            VisualDescentLimit * step);
                    }
                    return true;
                }
                return false;
            }
        }

        // Small presentation steps keep the movement and contact tests stable
        // across frame rates. Follow the same actor; never switch to a new one.
        internal bool Step(float dt)
        {
            if (lockedBox && lockedBox.enabled && JdamLauncher.Alive(lockedTarget))
                flight.UpdateAim(lockedBox.bounds.center);
            else
            {
                // Lost/destroyed target: retain last aim, do not reacquire.
                lockedTarget = null; lockedBox = null;
            }
            float remaining = Mathf.Max(0f, dt);
            Vector3 from = transform.position;
            while (flight.TryNext(ref remaining, from, out Vector3 next, out bool powered))
            {
                if (powered && !trail.emitting) { trail.Clear(); trail.emitting = true; exhaust.enabled = true; }
                Vector3 tangent = next - from;
                if (tangent.sqrMagnitude > .000001f)
                {
                    Vector3 direction = tangent.normalized;
                    Vector3 up = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > .98f ? Vector3.forward : Vector3.up;
                    transform.rotation = Quaternion.LookRotation(direction, up);
                }
                if (FirstContact(from, next, out Vector3 point, out DamageableTarget hit))
                    return Finish(point, hit);
                transform.position = next;
                if (flight.Expired) return Finish(next, null);
                from = transform.position;
            }
            return flight.Expired ? Finish(transform.position, null) : true;
        }

        private bool FirstContact(Vector3 from, Vector3 to, out Vector3 point, out DamageableTarget hit)
        {
            point = to; hit = null;
            float best = float.PositiveInfinity;
            bool found = false;
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance <= .00001f) return false;
            if (RadarTerrainObstacle.TryProjectileHit(gameObject.scene, from, to, out float fraction, out Vector3 rock))
            { best = fraction * distance; point = rock; found = true; }
            // Existing ground hitboxes are authoritative; do not deliver damage
            // to the designated receiver just because its animation ended.
            foreach (var contact in Physics.RaycastAll(from, delta / distance, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!contact.collider || contact.collider.gameObject.scene != gameObject.scene || contact.distance >= best) continue;
                var receiver = contact.collider.GetComponentInParent<DamageableTarget>();
                bool ground = receiver && receiver.Domain == CombatTargetDomain.Ground;
                if (!ground && !(contact.collider is TerrainCollider) && contact.collider != trialGroundMesh) continue;
                best = contact.distance; point = contact.point; hit = ground ? receiver : null; found = true;
            }
            // Height check also covers a segment that begins inside terrain.
            if (!found && terrain && to.y <= terrain.SampleHeight(to) + terrain.transform.position.y)
            { point = to; found = true; }
            return found;
        }

        private bool Finish(Vector3 point, DamageableTarget hit)
        {
            transform.position = point;
            if (hit && hit.isActiveAndEnabled) AcceptedHit = hit.ApplyDamage(point, damage);
            if (!AcceptedHit) feedback?.EmitInterceptionBurst(point, transform.forward);
            return false;
        }
    }
}
