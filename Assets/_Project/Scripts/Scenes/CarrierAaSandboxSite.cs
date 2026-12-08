using UnityEngine;

namespace AirCombat
{
    // Sandbox-only ground receiver on an existing A2 defense mesh.
    [DisallowMultipleComponent]
    public sealed class CarrierAaSandboxSite : DamageableTarget, IRadarContact
    {
        private BoxCollider hitbox;
        private int hp;
        private CarrierAaLoadout loadout;
        internal bool Alive => hp > 0;
        internal void Initialize(Bounds bounds, CarrierAaLoadout profile)
        {
            loadout = profile;
            hitbox = gameObject.AddComponent<BoxCollider>();
            hitbox.center = bounds.center;
            hitbox.size = bounds.size;
            ResetSite();
        }
        internal void ResetSite()
        {
            hp = loadout.ModuleHp;
            gameObject.SetActive(true);
            hitbox.enabled = true;
        }
        public override CombatTargetDomain Domain => CombatTargetDomain.Ground;
        public Vector3 RadarPosition => transform.position;
        public float RadarThreatRadius => loadout ? loadout.EngagementRange : 0f;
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
