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
        private CombatHitFeedback hitFeedback;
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

        public void Begin(Vector3[] route, CombatHitFeedback feedback = null)
        {
            hitFeedback = feedback;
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
            hitFeedback?.EmitInterceptionHit(point, transform.forward);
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
        private GroundSurface surface;
        internal bool HasWrecks => falling.Count > 0;

        internal void Add(CruiseMissileTarget actor)
        {
            if (actor == null || actor.Alive) return;
            // Deliberately arcade-sized glide, not the live dive/route motor.
            Vector3 velocity = actor.transform.forward * 40f;
            velocity.y = Mathf.Min(-5f, velocity.y);
            falling.Add(new Wreck { Actor = actor, Velocity = velocity });
        }


        internal void Tick(float dt, CombatHitFeedback feedback)
        {
            if (dt <= 0f) return;
            const float gravity = 65f, clearance = 2.5f;
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var wreck = falling[i];
                var actor = wreck.Actor;
                if (actor == null) { falling.RemoveAt(i); continue; }
                Transform pose = actor.transform;
                // M03 has an authored ground mesh, not a Unity Terrain.
                // Reuse the same cached surface that ordinary aircraft wrecks use.
                if (surface == null) surface = feedback?.Surface ?? new GroundSurface(actor.gameObject.scene);
                float remaining = Mathf.Min(dt, .25f);
                while (remaining > .00001f)
                {
                    float step = Mathf.Min(remaining, 1f / 60f);
                    remaining -= step;
                    Vector3 from = pose.position;
                    Vector3 next = from + wreck.Velocity * step + Vector3.down * (.5f * gravity * step * step);
                    wreck.Velocity += Vector3.down * (gravity * step);
                    wreck.Age += step;
                    float above = from.y - surface.HeightOr(from) - clearance;
                    float below = next.y - surface.HeightOr(next) - clearance;
                    if (above <= 0f || below <= 0f)
                    {
                        float fraction = above <= 0f ? 0f : Mathf.Clamp01(above / (above - below));
                        Vector3 impact = Vector3.Lerp(from, next, fraction);
                        impact.y = surface.HeightOr(impact) + .4f;
                        feedback?.EmitInterceptionBurst(impact, pose.forward);
                        Remove(i);
                        break;
                    }
                    pose.position = next;
                    Quaternion rotation = Quaternion.LookRotation(wreck.Velocity, Vector3.up) *
                        Quaternion.Euler(0f, 0f, 45f * Mathf.Clamp01(wreck.Age));
                    pose.rotation = Quaternion.RotateTowards(pose.rotation, rotation, 180f * step);
                    if (wreck.Age >= 8f) { Remove(i); break; }
                }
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
            surface = null;
        }
    }
}
