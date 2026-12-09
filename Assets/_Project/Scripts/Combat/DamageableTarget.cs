using UnityEngine;

namespace AirCombat
{
    public enum CombatTargetDomain { Air, Ground }

    // Common target for physical projectiles. Air/Ground classification is a
    // target property, not a projectile-specific dependency on a scene class.
    public abstract class DamageableTarget : MonoBehaviour
    {
        public abstract CombatTargetDomain Domain { get; }
        // Presentation only: motion inherited by emitted surface debris.
        public virtual Vector3 ImpactVelocity => Vector3.zero;
        // True if the target accepted the hit (for hit counters/feedback).
        public abstract bool ApplyDamage(Vector3 point, int damage);
    }

    // Shared lockable air target; ground receivers remain outside AAM designation.
    public abstract class AirDamageableTarget : DamageableTarget
    {
        public abstract bool IsAlive { get; }
    }
}
