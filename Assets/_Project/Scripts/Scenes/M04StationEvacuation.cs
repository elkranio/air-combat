using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // M04 station owns the independent actor sequences. ShipTrial owns retry,
    // timing and weapon tick ordering; no second clock or mission outcome here.
    [DisallowMultipleComponent]
    public sealed class M04StationEvacuation : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Entry
        {
            public Transform tank, crew;
            public Vector3 spawn, approach, board, exit;
        }

        [SerializeField] private M04AirfieldLaunch launch;
        [SerializeField] private Transform stationRoot;
        [SerializeField] private Entry[] entries;
        [Header("Provisional evacuation tuning")]
        [SerializeField, Min(0f)] private float evacuationDelay = 90f;
        [SerializeField, Min(.1f)] private float spawnInterval = 2.5f;
        [SerializeField, Min(.1f)] private float runSpeed = 5.04f;
        [SerializeField, Min(.1f)] private float strideLength = 2.5625f;
        [SerializeField, Min(.1f)] private float seatedHold = 1.15f;
        [SerializeField, Min(.1f)] private float tankSpeed = 12f;
        [SerializeField, Min(.1f)] private float accelerationSeconds = 1f;
        [SerializeField, Min(0f)] private float shelterEntryDistance = 4.5f;

        // Match M04's baked tactical map, not the extra terrain apron.
        private const float WestEdge = -2000f, NorthEdge = 1400f;
        private enum State { Waiting, Running, Starting, Driving, Escaped, Returning, Destroyed }
        private sealed class Actor
        {
            internal Entry entry;
            internal CrewRunPose pose;
            internal M04TankTarget target;
            internal Vector3 parked, heading;
            internal Quaternion rotation;
            internal float firstLeg, runLength, crewDistance, returnStarted, returnDistance;
            internal int dispatchSlot;
            internal State state;
        }

        private Actor[] actors;
        private Camera view;
        private Bounds groundBounds;
        private float startedAt = -1f;
        internal Transform StationRoot => stationRoot;
        internal int TankCount => entries == null ? 0 : entries.Length;
        internal bool TryGetTankPosition(int index, out Vector3 position)
        {
            position = default;
            if (actors == null || index < 0 || index >= actors.Length || !actors[index].target.IsAlive) return false;
            position = actors[index].entry.tank.position;
            return true;
        }

#if UNITY_EDITOR
        public void ConfigureForAuthoring(M04AirfieldLaunch airfield, Transform root, Entry[] units)
        { launch = airfield; stationRoot = root; entries = units; }
#endif

        internal bool Bind(Camera camera, Collider ground, CombatHitFeedback feedback)
        {
            if (!launch || !stationRoot || !camera || !ground || !feedback || entries == null || entries.Length != 3) return false;
            view = camera; groundBounds = ground.bounds;
            var validated = new Actor[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                if (e == null || !e.tank || !e.crew || !CrewRunPose.TryBind(e.crew, out var pose)) return false;
                float first = Vector3.Distance(e.spawn, e.approach);
                float second = Vector3.Distance(e.approach, e.board);
                Vector3 heading = Vector3.ProjectOnPlane(e.exit - e.tank.position, Vector3.up).normalized;
                if (first < .1f || second < .1f || heading.sqrMagnitude < .5f || heading.z <= .01f || heading.x >= 0f) return false;
                if (Vector3.Dot(heading, e.tank.forward) < .99f) return false;
                validated[i] = new Actor { entry = e, pose = pose, parked = e.tank.position, heading = heading,
                    rotation = e.tank.rotation, firstLeg = first, runLength = first + second };
            }
            // Longest crew route first, shortest last. Keep the 2.5 s spawn
            // stagger and accepted run speed; prevent the short route jumping the queue.
            var order = (Actor[])validated.Clone();
            System.Array.Sort(order, (a,b) => b.runLength.CompareTo(a.runLength));
            for (int i = 0; i < order.Length; i++) order[i].dispatchSlot = i;
            foreach (var a in validated)
            {
                var target = a.entry.tank.GetComponent<M04TankTarget>();
                if (!target) target = a.entry.tank.gameObject.AddComponent<M04TankTarget>();
                if (!target.Bind(feedback)) return false;
                a.target = target;
            }
            actors = validated;
            return true;
        }

        internal bool Restart(JdamLauncher jdam)
        {
            if (actors == null || !jdam) return false;
            startedAt = -1f;
            foreach (var a in actors)
            {
                a.state = State.Waiting;
                a.crewDistance = a.returnDistance = a.returnStarted = 0f;
                a.pose.Restore();
                a.entry.crew.SetPositionAndRotation(a.entry.spawn, Quaternion.LookRotation(a.entry.approach - a.entry.spawn));
                a.entry.crew.gameObject.SetActive(false);
                a.entry.tank.SetPositionAndRotation(a.parked, a.rotation);
                a.entry.tank.gameObject.SetActive(true);
                a.target.ResetTarget();
                if (!jdam.Register(a.target)) return false;
            }
            return true;
        }

        internal void Tick(float dt)
        {
            if (actors == null || !launch.FlightActive || dt <= 0f || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            float now = launch.FlightElapsed;
            if (startedAt < 0f)
            {
#if UNITY_EDITOR
                var keys = Keyboard.current;
                if (Application.isFocused && keys != null && keys.f3Key.wasPressedThisFrame) startedAt = now;
#endif
                if (startedAt < 0f && now >= evacuationDelay) startedAt = evacuationDelay;
            }
            foreach (var a in actors)
            {
                // Damage is accepted synchronously by the target. On the next
                // encounter tick, stop movement and reverse a visible runner.
                if (a.target.IsDestroyed)
                {
                    TickDestroyed(a, now, dt);
                    continue;
                }
                if (startedAt >= 0f)
                    Evaluate(a, now - startedAt - a.dispatchSlot * Mathf.Max(.1f, spawnInterval));
            }
        }

        private void TickDestroyed(Actor a, float now, float dt)
        {
            a.target.TickWreck(dt);
            if (a.state != State.Returning && a.state != State.Destroyed)
            {
                if (a.state == State.Running && a.entry.crew.gameObject.activeSelf)
                {
                    a.returnStarted = now;
                    a.returnDistance = a.crewDistance;
                    a.state = State.Returning;
                }
                else
                {
                    HideCrew(a); a.state = State.Destroyed;
                }
            }
            if (a.state != State.Returning) return;
            float back = (now - a.returnStarted) * Mathf.Max(.1f, runSpeed);
            float entrance = Mathf.Max(0f, shelterEntryDistance);
            if (back >= a.returnDistance + entrance)
            {
                a.entry.crew.position = a.entry.spawn - a.heading * entrance;
                HideCrew(a); a.state = State.Destroyed;
                return;
            }
            if (back >= a.returnDistance)
            {
                // The authored spawn is just outside CQ01's steps. Finish at
                // the door instead of popping out of existence at spawn.
                a.entry.crew.SetPositionAndRotation(a.entry.spawn - a.heading * (back-a.returnDistance),
                    Quaternion.LookRotation(-a.heading));
                a.pose.Apply(back / Mathf.Max(.1f,strideLength) * Mathf.PI * 2f, 1f);
                return;
            }
            PlaceRunner(a, a.returnDistance - back, back, true, 1f);
        }

        private void HideCrew(Actor a)
        {
            a.entry.crew.gameObject.SetActive(false);
            a.pose.Restore();
        }

        private void PlaceRunner(Actor a, float distance, float phaseDistance, bool reverse, float blend)
        {
            var e = a.entry;
            bool first = distance < a.firstLeg;
            Vector3 from = first ? e.spawn : e.approach;
            Vector3 to = first ? e.approach : e.board;
            float t = first ? distance / a.firstLeg : (distance - a.firstLeg) / (a.runLength - a.firstLeg);
            float sign = reverse ? -1f : 1f;
            Quaternion facing = Quaternion.LookRotation((to - from) * sign, Vector3.up);
            if (!first)
                facing = Quaternion.Slerp(Quaternion.LookRotation((e.approach-e.spawn)*sign), facing,
                    Mathf.Clamp01((distance-a.firstLeg)/.8f));
            e.crew.SetPositionAndRotation(Vector3.Lerp(from,to,t),facing);
            if (!e.crew.gameObject.activeSelf) e.crew.gameObject.SetActive(true);
            a.pose.Apply(phaseDistance / Mathf.Max(.1f,strideLength) * Mathf.PI * 2f, blend);
        }

        private void Evaluate(Actor a, float elapsed)
        {
            if (elapsed < 0f || !a.entry.tank.gameObject.activeSelf) return;
            var e = a.entry;
            float runTime = a.runLength / Mathf.Max(.1f, runSpeed);
            if (elapsed < runTime)
            {
                a.crewDistance = elapsed * Mathf.Max(.1f, runSpeed);
                PlaceRunner(a, a.crewDistance, a.crewDistance, false,
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed/.12f)));
                a.state = State.Running;
                return;
            }
            if (a.state == State.Running || a.state == State.Waiting)
            {
                e.crew.SetPositionAndRotation(e.board, Quaternion.LookRotation(e.board-e.approach));
                HideCrew(a);
            }
            float driveTime = elapsed - runTime - Mathf.Max(.1f, seatedHold);
            if (driveTime <= 0f) { a.state = State.Starting; return; }
            float ramp = Mathf.Max(.1f, accelerationSeconds);
            float speed = Mathf.Max(.1f, tankSpeed);
            float distance = speed * (driveTime < ramp ? driveTime*driveTime/(2f*ramp) : driveTime-ramp*.5f);
            // The authored exit defines heading, not a despawn point. No clamp
            // to Z=1410: keep driving until the entire visual leaves the map.
            e.tank.SetPositionAndRotation(a.parked + a.heading*distance, a.rotation);
            Bounds visual = a.target.WorldVisualBounds();
            if (a.state != State.Escaped)
            {
                a.state = State.Driving;
                if (visual.max.x < WestEdge || visual.min.z > NorthEdge)
                {
                    a.state = State.Escaped;
                    a.target.Escape();
                }
            }
            // Keep the off-map cosmetic exit if the main camera still sees it.
            // Never continue indefinitely beyond the actual terrain apron.
            if (a.state == State.Escaped && (visual.max.x < groundBounds.min.x || visual.min.z > groundBounds.max.z ||
                !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(view), visual)))
                e.tank.gameObject.SetActive(false);
        }

        // Read actual target damage and irreversible escape; crew retreat is
        // presentation, not a second destruction event. No new mission gate.
        internal MissionObjectiveRow ReadOptionalObjective()
        {
            if (actors == null || !launch)
                return new MissionObjectiveRow("Stop evacuation", MissionObjectiveState.Unavailable, optional: true);
            int destroyed = 0;
            bool escaped = false;
            foreach (var actor in actors)
            {
                if (actor.state == State.Escaped) escaped = true;
                else if (actor.target.IsDestroyed) destroyed++;
            }
            string countdown = startedAt < 0f ? $"{Mathf.CeilToInt(Mathf.Max(0f, evacuationDelay - launch.FlightElapsed))}s" : null;
            return MissionObjectiveRow.Counter("Stop evacuation", destroyed, actors.Length, true,
                optional: true, failed: escaped, activeNote: countdown);
        }
    }
}
