using UnityEngine;
using System.Collections.Generic;

namespace AirCombat
{
    // SUB09: deliberately simple fictional arcade encounter, not a navigation model.
    [System.Serializable]
    public sealed class MoraySandboxTuning
    {
        [Min(50f)] public float areaRadius = 370f;
        [Min(1f)] public float submergedSpeed = 32f;
        [Min(1f)] public float patrolSpeed = 19f;
        [Min(1f)] public float turnRate = 115f;
        [Min(1f)] public float engagementRange = 165f;
        [Min(0f)] public float minimumSurfaceDistance = 45f;
        [Min(0f)] public float cooldown = 6.5f;
        [Min(0f)] public float cooldownStagger = .75f;
        [Min(1f)] public float separation = 40f;
        [Min(1)] public int hp = 3;
    }

    [DisallowMultipleComponent]
    public sealed class MoraySandboxUnit : DamageableTarget, IRadarContact
    {
        private enum State { Hidden, Rising, Exposed, Diving, Dead }
        private const float Depth = 6f, RiseSeconds = 1.25f, SettleSeconds = .35f;
        private const float OpenSeconds = .65f, LaunchBeat = 1f, CloseBeat = 3.5f, EndBeat = 4.25f;
        private const float DiveDelay = .25f, DiveSeconds = 1.35f, Slide = 1.56f;
        private const float SurfaceBeat = RiseSeconds + SettleSeconds;
        private const float DiveBeat = SurfaceBeat + EndBeat + DiveDelay;
        private const float CycleEnd = DiveBeat + DiveSeconds;
        private MoraySandboxTuning tuning;
        private Transform visual, left, right;
        private Transform loadedRound;
        private System.Action<MoraySandboxUnit, Transform> fire;
        private System.Func<Vector3, Vector3, bool> canMove;
        private float revealDelay, revealRemaining;
        private BoxCollider hitbox;
        private Vector3 home, start;
        private int index, hp;
        private float age, readyIn, patrolAngle;
        private State state;
        private bool hunting;
        private int launches;

        public override CombatTargetDomain Domain => CombatTargetDomain.Ground;
        public bool Alive => hp > 0;
        public bool Vulnerable => Alive && state == State.Exposed;
        public Vector3 RadarPosition => transform.position;
        public bool IsRadarVisible => Alive && isActiveAndEnabled && revealRemaining <= 0f;
        public float RadarThreatRadius => Vulnerable ? tuning.engagementRange : 0f;
        public RadarContactType RadarKind => Vulnerable ? RadarContactType.GroundDefense : RadarContactType.MoraySubmerged;
        internal int Launches => launches;
        internal string Status => !Alive ? "DOWN" : state == State.Hidden ?
            $"{(hunting ? "HUNT" : "PATROL")} {readyIn:F1}" : state.ToString().ToUpperInvariant();

        internal void Initialize(GameObject prefab, MoraySandboxTuning settings, Vector3 center, Vector3 position, int slot, MoraySandboxEncounter owner)
        {
            Initialize(prefab, settings, center, position, slot, owner.Fire, null, 0f);
        }

        internal void Initialize(GameObject prefab, MoraySandboxTuning settings, Vector3 center, Vector3 position,
            int slot, System.Action<MoraySandboxUnit, Transform> launch,
            System.Func<Vector3, Vector3, bool> movementCheck, float revealSeconds)
        {
            tuning = settings; index = slot; home = center; start = position; fire = launch;
            canMove = movementCheck; revealDelay = Mathf.Max(0f, revealSeconds);
            visual = Instantiate(prefab, transform, false).transform;
            visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            left = visual.Find("CoverLeft"); right = visual.Find("CoverRight");
            loadedRound = visual.Find("MorayRound");
            hitbox = gameObject.AddComponent<BoxCollider>();
            hitbox.center = new Vector3(0f, 1.5f, 0f);
            hitbox.size = new Vector3(8.2f, 3f, 20f);
            Restart();
        }

        internal void Restart()
        {
            hp = Mathf.Max(1, tuning.hp); age = 0f; launches = 0;
            readyIn = 1.5f + 2f * index; patrolAngle = 120f * index;
            state = State.Hidden; hunting = false; revealRemaining = revealDelay;
            transform.SetPositionAndRotation(ClampToArea(start), Quaternion.Euler(0f, patrolAngle, 0f));
            Covers(0f); loadedRound.gameObject.SetActive(true); SetDepth(Depth); hitbox.enabled = false;
        }

        private Vector3 ClampToArea(Vector3 point)
        {
            Vector3 offset = point - home; offset.y = 0f;
            return home + Vector3.ClampMagnitude(offset, Mathf.Max(1f, tuning.areaRadius));
        }

        private static Vector3 Flat(Vector3 value) { value.y = 0f; return value; }

        internal void Tick(float dt, Vector3 player, IReadOnlyList<MoraySandboxUnit> others)
        {
            if (!Alive) return;
            // Deep reserve is neither visible nor attack-capable. The ordinary
            // SUB10 initial cooldown starts only after the patrol reveal.
            if (revealRemaining > 0f)
            {
                revealRemaining = Mathf.Max(0f, revealRemaining - dt);
                return;
            }
            readyIn = Mathf.Max(0f, readyIn - dt);
            if (state != State.Hidden) { TickCycle(dt); return; }
            Vector3 here = transform.position;
            Vector3 delta = Flat(player - here);
            hunting = Flat(player - home).sqrMagnitude <= tuning.areaRadius * tuning.areaRadius;
            float range = Mathf.Max(1f, tuning.engagementRange);
            float spacing = Mathf.Max(1f, tuning.separation);
            float minSurface = Mathf.Clamp(tuning.minimumSurfaceDistance, 0f, range);
            bool room = true;
            Vector3 repel = Vector3.zero;
            foreach (var other in others)
            {
                if (other == this || !other.Alive) continue;
                Vector3 away = Flat(here - other.transform.position);
                float distance = away.magnitude;
                if (distance < spacing * 1.5f) room = false;
                if (distance < spacing * 2f)
                    repel += (distance > .01f ? away / distance : transform.right) * (1f - distance / (spacing * 2f));
            }
            if (hunting && readyIn <= 0f && delta.sqrMagnitude <= range * range &&
                delta.sqrMagnitude >= minSurface * minSurface && room)
            {
                // Commit to the existing surface and launch cycle.
                state = State.Rising; age = 0f;
                if (delta.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
                visual.gameObject.SetActive(true); return;
            }
            patrolAngle = Mathf.Repeat(patrolAngle + dt * 12f, 360f);
            Vector3 patrol = home + Quaternion.Euler(0f, patrolAngle, 0f) * Vector3.forward * (tuning.areaRadius * .63f);
            Vector3 wish = hunting ? delta : Flat(patrol - here);
            // Avoid piling up at one coordinate while the aircraft loops overhead.
            if (hunting && wish.magnitude < minSurface)
                wish = wish.sqrMagnitude > .01f ? -wish : transform.right;
            Vector3 desired = wish.normalized + repel * 1.8f;
            if (desired.sqrMagnitude < .0001f) desired = transform.forward;
            Vector3 heading = Vector3.RotateTowards(transform.forward, desired.normalized,
                Mathf.Max(1f, tuning.turnRate) * Mathf.Deg2Rad * dt, 0f);
            heading = Flat(heading).normalized;
            if (heading.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
            float speed = hunting ? tuning.submergedSpeed : tuning.patrolSpeed;
            Vector3 next = ClampToArea(here + heading * Mathf.Max(0f, speed) * dt);
            // The sandbox has no coast; M05 supplies a checked water segment.
            // If blocked, turn back toward home while still submerged.
            if (canMove != null && !canMove(here, next))
            {
                Vector3 safe = Flat(home - here);
                if (safe.sqrMagnitude < .01f) return;
                next = ClampToArea(here + safe.normalized * Mathf.Max(0f, speed) * dt);
                if (!canMove(here, next)) return;
                transform.rotation = Quaternion.LookRotation(safe.normalized, Vector3.up);
            }
            // Do not worsen existing overlap or cross a neighbor's minimum spacing.
            foreach (var other in others)
            {
                if (other == this || !other.Alive) continue;
                float before = Flat(here - other.transform.position).sqrMagnitude;
                float after = Flat(next - other.transform.position).sqrMagnitude;
                if (after < spacing * spacing && after < before) return;
            }
            transform.position = next;
        }

        private void TickCycle(float dt)
        {
            float before = age;
            age = Mathf.Min(CycleEnd, age + dt);
            float coverAge = Mathf.Clamp(age - SurfaceBeat, 0f, EndBeat);
            if (age < RiseSeconds)
                SetDepth(Depth * (1f - Mathf.SmoothStep(0f, 1f, age / RiseSeconds)));
            else if (age < DiveBeat)
            {
                state = State.Exposed; hitbox.enabled = true; SetDepth(0f);
            }
            if (before < SurfaceBeat + LaunchBeat && age >= SurfaceBeat + LaunchBeat)
            {
                // The in-shaft model remains on the boat. The fired visual is
                // owned by the encounter, so sinking or destroying the boat
                // cannot cancel an already launched round.
                fire?.Invoke(this, loadedRound);
                loadedRound.gameObject.SetActive(false);
                launches++;
            }
            float opening = coverAge < OpenSeconds ? Mathf.SmoothStep(0f, 1f, coverAge / OpenSeconds) :
                coverAge < CloseBeat ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (coverAge - CloseBeat) / (EndBeat - CloseBeat));
            Covers(opening);
            if (age >= DiveBeat)
            {
                if (state != State.Diving)
                    readyIn = Mathf.Max(0f, tuning.cooldown + tuning.cooldownStagger * index - (age - DiveBeat));
                state = State.Diving; hitbox.enabled = false;
                SetDepth(Depth * Mathf.SmoothStep(0f, 1f, (age - DiveBeat) / DiveSeconds));
            }
            if (age >= CycleEnd)
            {
                state = State.Hidden; age = 0f;
                Covers(0f); loadedRound.gameObject.SetActive(true); SetDepth(Depth);
            }
        }

        private void Covers(float amount)
        {
            left.localPosition = Vector3.left * (Slide * amount);
            right.localPosition = Vector3.right * (Slide * amount);
        }

        private void SetDepth(float depth)
        {
            visual.localPosition = Vector3.down * depth;
            // No underwater overlay: only the radar contact remains.
            visual.gameObject.SetActive(depth < Depth - .001f);
        }

        public override bool ApplyDamage(Vector3 point, int damage)
        {
            if (!Vulnerable || damage <= 0) return false;
            hp = Mathf.Max(0, hp - damage);
            if (hp == 0)
            {
                state = State.Dead; hitbox.enabled = false;
                visual.gameObject.SetActive(false);
            }
            return true;
        }

    }
}
