using UnityEngine;

namespace AirCombat
{
    // Dedicated arcade projectile; no shared weapon data or guidance.
    [DisallowMultipleComponent]
    public sealed class ViperRocketProjectile : MonoBehaviour
    {
        private Vector3 direction;
        private float speed, remaining, trailLength, travelled;
        private int damage;
        private LineRenderer trail;
        private bool spent;
        private ViperRocketSmoke smoke;
        private float nozzleZ, smokeDistance;
        private const float BodyWidthScale = 1.30f;

        internal void Launch(Vector3 forward, ViperCombatSettings settings, ViperRocketSmoke smokeFx)
        {
            direction = forward.normalized;
            speed = Mathf.Max(1f, settings.rocketSpeed);
            remaining = Mathf.Max(.1f, settings.rocketLife);
            damage = Mathf.Max(1, settings.rocketDamage);
            trailLength = Mathf.Max(.1f, settings.trailLength);
            travelled = 0f; spent = false;
            // This prefab has a visual mesh at its root, with no projectile collider.
            // Scale only the transverse axes; the swept gameplay point is unchanged.
            Vector3 scale = transform.localScale;
            transform.localScale = new Vector3(scale.x * BodyWidthScale, scale.y * BodyWidthScale, scale.z);
            var mesh = GetComponent<MeshFilter>();
            nozzleZ = mesh && mesh.sharedMesh ? mesh.sharedMesh.bounds.min.z : -2.85f;
            trail = GetComponentInChildren<LineRenderer>();
            if (trail)
            {
                trail.startWidth = .16f;
                trail.endWidth = .50f;
            }
            smoke = smokeFx;
            smokeDistance = 0f;
            Draw();
        }

        // The launcher owns updates and lifetime, even after its aircraft is gone.
        internal bool Step(float dt, PlayerHitPoints player, BoxCollider hitbox)
        {
            if (spent || remaining <= 0f) return false;
            float step = Mathf.Min(dt, remaining);
            if (step <= 0f) return true;
            Vector3 start = transform.position;
            Vector3 previousNozzle = Nozzle;
            float distance = speed * step;
            Vector3 end = start + direction * distance;
            bool hit = false;
            Vector3 point = end;
            float hitDistance = float.PositiveInfinity;
            if (player && player.IsAlive && hitbox && hitbox.enabled)
            {
                if ((hitbox.ClosestPoint(start) - start).sqrMagnitude < .000001f)
                { hit = true; point = start; hitDistance = 0f; }
                else if (hitbox.Raycast(new Ray(start, direction), out var info, distance))
                { hit = true; point = info.point; hitDistance = info.distance; }
            }
            if (RadarTerrainObstacle.TryProjectileHit(gameObject.scene, start, end,
                    out float rockAt, out Vector3 rockPoint) && rockAt * distance <= hitDistance)
            {
                transform.position = rockPoint;
                EmitSmoke(previousNozzle);
                spent = true; return false;
            }
            if (hit)
            {
                transform.position = point;
                EmitSmoke(previousNozzle);
                player.ApplyDamage(point, damage);
                spent = true;
                return false;
            }
            transform.position = end;
            EmitSmoke(previousNozzle);
            travelled += distance; remaining -= step;
            Draw();
            return remaining > 0f;
        }

        private Vector3 Nozzle => transform.TransformPoint(0f, 0f, nozzleZ);

        private void EmitSmoke(Vector3 previousNozzle)
        {
            smoke?.EmitSegment(previousNozzle, Nozzle, ref smokeDistance);
        }

        private void Draw()
        {
            if (!trail) return;
            Vector3 nozzle = Nozzle;
            trail.SetPosition(0, nozzle - direction * Mathf.Min(4.5f, Mathf.Min(trailLength, travelled)));
            trail.SetPosition(1, nozzle);
        }
    }
}
