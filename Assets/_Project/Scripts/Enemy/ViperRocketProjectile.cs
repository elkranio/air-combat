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

        internal void Launch(Vector3 forward, ViperCombatSettings settings)
        {
            direction = forward.normalized;
            speed = Mathf.Max(1f, settings.rocketSpeed);
            remaining = Mathf.Max(.1f, settings.rocketLife);
            damage = Mathf.Max(1, settings.rocketDamage);
            trailLength = Mathf.Max(.1f, settings.trailLength);
            travelled = 0f; spent = false;
            trail = GetComponentInChildren<LineRenderer>();
            Draw();
        }

        // The launcher owns updates and lifetime, even after its aircraft is gone.
        internal bool Step(float dt, PlayerHitPoints player, BoxCollider hitbox)
        {
            if (spent || remaining <= 0f) return false;
            float step = Mathf.Min(dt, remaining);
            if (step <= 0f) return true;
            Vector3 start = transform.position;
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
            { transform.position = rockPoint; spent = true; return false; }
            if (hit)
            {
                transform.position = point;
                player.ApplyDamage(point, damage);
                spent = true;
                return false;
            }
            transform.position = end;
            travelled += distance; remaining -= step;
            Draw();
            return remaining > 0f;
        }

        private void Draw()
        {
            if (!trail) return;
            Vector3 nose = transform.position;
            trail.SetPosition(0, nose - direction * Mathf.Min(trailLength, travelled));
            trail.SetPosition(1, nose);
        }
    }
}
