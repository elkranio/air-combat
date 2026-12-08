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

        // Runtime-only production overrides. Zero preserves SUB10.
        internal float attackCommitRange, extraSurfaceSeconds;

        internal MoraySandboxTuning WithHuntTuning(float speed, float yaw, float commitRange, float surfaceHold = 0f)
        {
            var copy = (MoraySandboxTuning)MemberwiseClone();
            copy.submergedSpeed = Mathf.Max(1f, speed);
            copy.turnRate = Mathf.Max(1f, yaw);
            float range = Mathf.Max(1f, copy.engagementRange);
            copy.attackCommitRange = Mathf.Clamp(commitRange,
                Mathf.Max(1f, Mathf.Clamp(copy.minimumSurfaceDistance, 0f, range)), range);
            copy.extraSurfaceSeconds = Mathf.Max(0f, surfaceHold);
            return copy;
        }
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
        private bool hunting, waitingForWater;
        private Vector3 coastAvoidance;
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
            $"{(waitingForWater ? "WAIT" : hunting ? "HUNT" : "PATROL")} {readyIn:F1}" : state.ToString().ToUpperInvariant();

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
            state = State.Hidden; hunting = waitingForWater = false; revealRemaining = revealDelay;
            coastAvoidance = Vector3.zero;
            transform.SetPositionAndRotation(ClampToArea(start), Quaternion.Euler(0f, patrolAngle, 0f));
            Covers(0f); loadedRound.gameObject.SetActive(true); SetDepth(Depth); hitbox.enabled = false;
        }

        private Vector3 ClampToArea(Vector3 point)
        {
            Vector3 offset = point - home; offset.y = 0f;
            return home + Vector3.ClampMagnitude(offset, Mathf.Max(1f, tuning.areaRadius));
        }

        private static Vector3 Flat(Vector3 value) { value.y = 0f; return value; }

        // Null preserves SUB10 sandbox's original bounded patrol/hunt. M05
        // supplies the player's water state once per tick for unrestricted hunt.
        internal void Tick(float dt, Vector3 player, IReadOnlyList<MoraySandboxUnit> others,
            bool? openWaterHunt = null, Vector3 playerVelocity = default)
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
            waitingForWater = openWaterHunt == false;
            if (state != State.Hidden) { TickCycle(dt, !waitingForWater); return; }
            Vector3 here = transform.position;
            Vector3 delta = Flat(player - here);
            hunting = openWaterHunt ?? (Flat(player - home).sqrMagnitude <= tuning.areaRadius * tuning.areaRadius);
            if (waitingForWater)
            {
                // Stay at the current valid water position. Cooldown continues.
                coastAvoidance = Vector3.zero;
                return;
            }
            float range = Mathf.Max(1f, tuning.engagementRange);
            float spacing = Mathf.Max(1f, tuning.separation);
            float minSurface = Mathf.Clamp(tuning.minimumSurfaceDistance, 0f, range);
            // MORAY07: use the same predicted position for pursuit and commit.
            // At 70u/s the target moves 182u before launch; requiring a current
            // 80u radius as well could leave a Moray ahead of it hunting forever.
            bool predictiveHunt = openWaterHunt.HasValue && tuning.attackCommitRange > 0f;
            float commitRange = predictiveHunt ? tuning.attackCommitRange : range;
            Vector3 projectedDelta = predictiveHunt
                ? delta + Flat(playerVelocity) * (SurfaceBeat + LaunchBeat) : delta;
            bool commitInRange = (predictiveHunt ? projectedDelta : delta).sqrMagnitude <= commitRange * commitRange;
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
            // The real current distance still prevents surfacing beneath the target.
            // No current maximum in predictive mode: an ahead-of-target Moray
            // may surface before the aircraft arrives. commitRange is clamped to range.
            if (hunting && readyIn <= 0f && commitInRange &&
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
            if (hunting && predictiveHunt)
            {
                // Four stable, deterministic offsets around the moving projected
                // position. No per-frame random target or change to the launch cycle.
                Vector3 offset = Quaternion.Euler(0f, 45f + 90f * index, 0f) * Vector3.forward;
                wish = projectedDelta + offset * (commitRange * .75f);
            }
            // Preserve SUB10's original close-range avoidance. M05's offset
            // target and existing separation checks handle the close approach.
            else if (hunting && wish.magnitude < minSurface)
                wish = wish.sqrMagnitude > .01f ? -wish : transform.right;
            Vector3 desired = wish.normalized + repel * 1.8f;
            if (desired.sqrMagnitude < .0001f) desired = transform.forward;
            float speed = hunting ? tuning.submergedSpeed : tuning.patrolSpeed;
            float travel = Mathf.Max(0f, speed) * dt;
            float turn = Mathf.Max(1f, tuning.turnRate) * Mathf.Deg2Rad * dt;
            Vector3 previousHeading = transform.forward;
            Vector3 desiredHeading = Flat(desired).normalized;
            // M05 can follow anywhere in the navigable sea. A short lookahead
            // is used only while avoiding a blocked shore/operation edge.
            if (openWaterHunt.HasValue && coastAvoidance.sqrMagnitude > .01f)
            {
                if (canMove == null || canMove(here, here + desiredHeading * Mathf.Max(16f, travel)))
                    coastAvoidance = Vector3.zero;
                else desiredHeading = coastAvoidance;
            }
            Vector3 heading = Flat(Vector3.RotateTowards(previousHeading, desiredHeading, turn, 0f)).normalized;
            if (heading.sqrMagnitude < .001f) return;
            transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
            Vector3 next = here + heading * travel;
            if (!openWaterHunt.HasValue) next = ClampToArea(next);
            if (canMove != null && !canMove(here, next))
            {
                if (openWaterHunt.HasValue)
                {
                    // Find a nearby valid course, not a return to the spawn.
                    // Remember it until the direct heading is navigable again.
                    coastAvoidance = FindWaterHeading(here, Flat(desired).normalized, previousHeading, Mathf.Max(16f, travel));
                    if (coastAvoidance.sqrMagnitude < .01f) return;
                    heading = Flat(Vector3.RotateTowards(previousHeading, coastAvoidance, turn, 0f)).normalized;
                    if (heading.sqrMagnitude < .001f) return;
                    transform.rotation = Quaternion.LookRotation(heading, Vector3.up);
                    next = here + heading * travel;
                    // May rotate in place at an edge; never step onto land.
                    if (!canMove(here, next)) return;
                }
                else
                {
                    Vector3 safe = Flat(home - here);
                    if (safe.sqrMagnitude < .01f) return;
                    next = ClampToArea(here + safe.normalized * travel);
                    if (!canMove(here, next)) return;
                    transform.rotation = Quaternion.LookRotation(safe.normalized, Vector3.up);
                }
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

        private Vector3 FindWaterHeading(Vector3 here, Vector3 desired, Vector3 previous, float probe)
        {
            if (desired.sqrMagnitude < .01f) desired = Flat(previous).normalized;
            if (canMove(here, here + desired * probe)) return desired;
            for (int step = 1; step <= 6; step++)
            {
                Vector3 a = Quaternion.AngleAxis(30f * step, Vector3.up) * desired;
                Vector3 b = Quaternion.AngleAxis(-30f * step, Vector3.up) * desired;
                // Prefer less turning if both candidates are equivalent.
                if (Vector3.Dot(b, previous) > Vector3.Dot(a, previous)) { Vector3 swap = a; a = b; b = swap; }
                if (canMove(here, here + a * probe)) return a;
                if (canMove(here, here + b * probe)) return b;
            }
            return Vector3.zero;
        }

        private void TickCycle(float dt, bool allowLaunch)
        {
            // Extra vulnerable surface dwell is after the lids close, not before firing.
            float diveBeat = DiveBeat + tuning.extraSurfaceSeconds;
            float cycleEnd = CycleEnd + tuning.extraSurfaceSeconds;
            float before = age;
            age = Mathf.Min(cycleEnd, age + dt);
            float coverAge = Mathf.Clamp(age - SurfaceBeat, 0f, EndBeat);
            if (age < RiseSeconds)
                SetDepth(Depth * (1f - Mathf.SmoothStep(0f, 1f, age / RiseSeconds)));
            else if (age < diveBeat)
            {
                state = State.Exposed; hitbox.enabled = true; SetDepth(0f);
            }
            if (allowLaunch && before < SurfaceBeat + LaunchBeat && age >= SurfaceBeat + LaunchBeat)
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
            if (age >= diveBeat)
            {
                if (state != State.Diving)
                    readyIn = Mathf.Max(0f, tuning.cooldown + tuning.cooldownStagger * index - (age - diveBeat));
                state = State.Diving; hitbox.enabled = false;
                SetDepth(Depth * Mathf.SmoothStep(0f, 1f, (age - diveBeat) / DiveSeconds));
            }
            if (age >= cycleEnd)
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
