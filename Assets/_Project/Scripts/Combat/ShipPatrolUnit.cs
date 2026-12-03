using UnityEngine;

namespace AirCombat
{
    // Runtime combat wrapper around the accepted SHIP04 visual prefab.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ShipPatrolUnit : DamageableTarget, IRadarContact
    {
        private M04ShipTrial owner;
        private ShipPatrolRoute route;
        private AircraftRadar radar;
        private Transform[] tubes;
        private BoxCollider hitbox;
        private float distance, nextShot, threatRadius;
        private int hp, nextTube;
        public bool IsAlive => hp > 0 && isActiveAndEnabled;
        public override CombatTargetDomain Domain => CombatTargetDomain.Ground;
        public RadarContactType RadarKind => RadarContactType.GroundDefense;
        public Vector3 RadarPosition => transform.position;
        public float RadarThreatRadius => threatRadius;
        public bool IsRadarVisible => IsAlive;

        internal bool Initialize(M04ShipTrial trial, ShipPatrolRoute path, AircraftRadar sensor,
            int health, float range, float initialDelay)
        {
            owner = trial; route = path; radar = sensor; threatRadius = range;
            var group = transform.Find("SHIP02 armament visual");
            if (group == null) return false;
            var left = group.Find("Mantis vertical L/Vertical tube visual");
            var right = group.Find("Mantis vertical R/Vertical tube visual");
            if (left == null || right == null) return false;
            tubes = new[] { left, right };
            hitbox = GetComponent<BoxCollider>();
            hitbox.center = new Vector3(0f, 2.45f, 0f);
            hitbox.size = new Vector3(7.4f, 5.7f, 18f);
            hitbox.isTrigger = false;
            hp = Mathf.Max(1, health);
            distance = route.Length * route.startFraction;
            SetPose();
            nextShot = Time.time + initialDelay;
            radar.Register(this);
            return true;
        }

        internal void TickMove(float dt, float speed)
        {
            if (!IsAlive || dt <= 0f) return;
            distance = Mathf.Repeat(distance + Mathf.Max(0f, speed) * dt, route.Length);
            SetPose();
        }

        private void SetPose()
        {
            route.Sample(distance, out Vector3 position, out Vector3 forward);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
        }

        internal void TickFire(PlayerHitPoints player, float now, float cooldown)
        {
            if (!IsAlive || player == null || !player.IsAlive || now < nextShot) return;
            Vector3 delta = player.transform.position - transform.position; delta.y = 0f;
            if (delta.sqrMagnitude > threatRadius * threatRadius) return;
            // Socket at the visible tube opening, not at the boat origin.
            Transform tube = tubes[nextTube];
            Vector3 start = tube.TransformPoint(new Vector3(0f, 3.02f, 0f));
            owner.Fire(this, start);
            nextTube = 1 - nextTube;
            nextShot = now + Mathf.Max(.1f, cooldown);
        }

        public override bool ApplyDamage(Vector3 point, int damage)
        {
            if (!IsAlive || damage <= 0) return false;
            hp = Mathf.Max(0, hp - damage);
            owner.Hit(this, point, hp == 0);
            if (hp == 0)
            {
                hitbox.enabled = false;
                gameObject.SetActive(false);
            }
            return true;
        }

        private void OnDisable()
        {
            if (radar != null) radar.Unregister(this);
        }
    }
}
