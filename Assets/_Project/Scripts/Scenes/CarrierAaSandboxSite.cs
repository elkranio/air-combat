using UnityEngine;

namespace AirCombat
{
    // Sandbox-only ground receiver on an existing A2 defense mesh.
    [DisallowMultipleComponent]
    public sealed class CarrierAaSandboxSite : DamageableTarget, IRadarContact
    {
        public const float Coverage = 430f;
        private BoxCollider hitbox;
        private int hp;
        internal bool Alive => hp > 0;
        internal void Initialize(Bounds bounds)
        {
            hitbox = gameObject.AddComponent<BoxCollider>();
            hitbox.center = bounds.center;
            hitbox.size = bounds.size;
            ResetSite();
        }
        internal void ResetSite()
        {
            hp = 3;
            gameObject.SetActive(true);
            hitbox.enabled = true;
        }
        public override CombatTargetDomain Domain => CombatTargetDomain.Ground;
        public Vector3 RadarPosition => transform.position;
        public float RadarThreatRadius => Coverage;
        public bool IsRadarVisible => Alive && isActiveAndEnabled;
        public RadarContactType RadarKind => RadarContactType.GroundDefense;
        public override bool ApplyDamage(Vector3 point, int damage)
        {
            if (!Alive || damage <= 0) return false;
            hp = Mathf.Max(0, hp - damage);
            if (!Alive)
            {
                hitbox.enabled = false;
                // Provisional disappearance; wreck/fire art is a later pass.
                gameObject.SetActive(false);
            }
            return true;
        }
    }
}
