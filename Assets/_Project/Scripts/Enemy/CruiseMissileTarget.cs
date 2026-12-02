using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // Fictional passive air target. Receives ordinary swept AC hits.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AirRouteMotor), typeof(BoxCollider))]
    public sealed class CruiseMissileTarget : AirDamageableTarget, IRadarAirContact
    {
        [SerializeField, Min(1)] private int maxHp = 1;
        private AirRouteMotor motor;
        private BoxCollider hitbox;
        private int hp;
        private Vector3 diveStart, diveForward;
        private float diveAge, diveFloorY;
        private Transform demoRotor;
        public bool IsDiving { get; private set; }
        public override bool IsAlive => hp > 0;
        public bool Alive => IsAlive;
        public bool Finished => IsDiving ? diveAge >= DiveDuration : motor != null && motor.Finished;
        // Arcade animation values in game units, not a flight model.
        private const float DiveDuration = 1.45f, DiveTravel = 120f;
        public override CombatTargetDomain Domain => CombatTargetDomain.Air;
        public Vector3 RadarPosition => transform.position;
        public Vector3 RadarForward => transform.forward;
        public float RadarThreatRadius => 0f;
        public bool IsRadarVisible => Alive && isActiveAndEnabled;
        public RadarContactType RadarKind => RadarContactType.Aircraft;

        // Original UD01 game art under the existing cosmetic flight pivot.
        public void InstallMothVisual(GameObject prefab)
        {
            var visual = transform.Find("VisualRoot");
            if (visual == null || prefab == null) return;
            foreach (Transform child in visual) child.gameObject.SetActive(false);
            var moth = Instantiate(prefab, visual, false);
            // Arcade readability: enlarge UD01 only, including the rotor.
            const float mothScale = 4f / 3f;
            moth.transform.localScale *= mothScale;
            demoRotor = moth.transform.Find("Moth_Rotor");
            if (demoRotor == null)
                Debug.LogError("UD01: missing cosmetic rotor.", moth);
            var box = GetComponent<BoxCollider>();
            box.size = new Vector3(6f,1.5f,5f) * mothScale;
            box.center = Vector3.zero;
        }

        public void Begin(Vector3[] route)
        {
            motor = GetComponent<AirRouteMotor>();
            hitbox = GetComponent<BoxCollider>();
            hp = Mathf.Max(1, maxHp);
            IsDiving = false;
            diveAge = 0f;
            hitbox.enabled = true;
            motor.Begin(route);
        }

        public void BeginDive(float floorY = .8f)
        {
            if (!Alive || IsDiving) return;
            IsDiving = true;
            diveAge = 0f;
            diveFloorY = floorY;
            diveStart = transform.position;
            diveForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (diveForward.sqrMagnitude < .01f) diveForward = Vector3.forward;
            // Guns stay planar; previously launched AAM retain the target reference.
            hitbox.enabled = false;
        }

        public void Tick(float dt)
        {
            if (!Alive) return;
            if (demoRotor != null) demoRotor.Rotate(0f,0f,720f * dt,Space.Self);
            if (!IsDiving) { motor.Tick(dt); return; }
            diveAge = Mathf.Min(DiveDuration, diveAge + Mathf.Max(0f, dt));
            float t = diveAge / DiveDuration;
            float advance = (2f*t + t*t)/3f;
            Vector3 next = diveStart + diveForward * (DiveTravel * advance);
            next.y = Mathf.Lerp(diveStart.y, diveFloorY, t*t);
            Vector3 movement = next - transform.position;
            if (movement.sqrMagnitude > .000001f)
                transform.rotation = Quaternion.LookRotation(movement, Vector3.up);
            transform.position = next;
        }

        public void SetAltitude(float y) { if (!IsDiving) motor?.SetAltitude(y); }
        public override bool ApplyDamage(Vector3 point, int damage)
        {
            if (!Alive || damage <= 0) return false;
            hp = Mathf.Max(0, hp - damage);
            if (!Alive) hitbox.enabled = false;
            return true;
        }
    }

    // Presentation only. Dead drones are no longer in the encounter's live list.
    // Use the existing model, then play the existing burst at terrain contact.
    internal sealed class CruiseMissileWrecks
    {
        private sealed class Wreck
        {
            internal CruiseMissileTarget Actor;
            internal Vector3 Velocity;
            internal float Age;
        }

        private readonly List<Wreck> falling = new List<Wreck>();
        private Terrain[] terrains;
        internal bool HasWrecks => falling.Count > 0;

        internal void Add(CruiseMissileTarget actor)
        {
            if (actor == null || actor.Alive) return;
            if (falling.Count == 0) terrains = Terrain.activeTerrains;
            // Deliberately arcade-sized glide, not the live dive/route motor.
            Vector3 velocity = actor.transform.forward * 40f;
            velocity.y = Mathf.Min(-5f, velocity.y);
            falling.Add(new Wreck { Actor = actor, Velocity = velocity });
        }

        private float GroundY(CruiseMissileTarget actor, Vector3 point)
        {
            if (terrains != null)
                foreach (var terrain in terrains)
                {
                    if (terrain == null || terrain.terrainData == null ||
                        terrain.gameObject.scene != actor.gameObject.scene) continue;
                    Vector3 origin = terrain.transform.position;
                    Vector3 size = terrain.terrainData.size;
                    if (point.x < origin.x || point.x > origin.x + size.x ||
                        point.z < origin.z || point.z > origin.z + size.z) continue;
                    return origin.y + terrain.SampleHeight(point);
                }
            return 0f; // Flat sandbox / outside authored terrain.
        }

        internal void Tick(float dt, CombatHitFeedback feedback)
        {
            if (dt <= 0f) return;
            const float gravity = 65f, clearance = .4f;
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var wreck = falling[i];
                var actor = wreck.Actor;
                if (actor == null) { falling.RemoveAt(i); continue; }
                Transform pose = actor.transform;
                Vector3 from = pose.position;
                Vector3 next = from + wreck.Velocity * dt + Vector3.down * (.5f * gravity * dt * dt);
                wreck.Velocity += Vector3.down * (gravity * dt);
                wreck.Age += dt;
                float groundFrom = GroundY(actor, from);
                float groundNext = GroundY(actor, next);
                float above = from.y - groundFrom - clearance;
                float below = next.y - groundNext - clearance;
                if (above <= 0f || below <= 0f)
                {
                    float fraction = above <= 0f ? 0f : Mathf.Clamp01(above / (above - below));
                    Vector3 impact = Vector3.Lerp(from, next, fraction);
                    impact.y = GroundY(actor, impact) + clearance;
                    feedback?.EmitInterceptionBurst(impact, pose.forward);
                    Remove(i);
                    continue;
                }
                pose.position = next;
                Quaternion rotation = Quaternion.LookRotation(wreck.Velocity, Vector3.up) *
                    Quaternion.Euler(0f, 0f, 45f * Mathf.Clamp01(wreck.Age));
                pose.rotation = Quaternion.RotateTowards(pose.rotation, rotation, 180f * dt);
            }
        }

        private void Remove(int index)
        {
            var actor = falling[index].Actor;
            if (actor != null)
            {
                actor.gameObject.SetActive(false);
                Object.Destroy(actor.gameObject);
            }
            falling.RemoveAt(index);
        }

        internal void Clear()
        {
            for (int i = falling.Count - 1; i >= 0; i--) Remove(i);
            terrains = null;
        }
    }
}
