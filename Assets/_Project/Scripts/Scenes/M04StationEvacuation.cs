using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // M04 station blockout. Owns cosmetic actors and their independent clocks,
    // not damage, mission outcomes or retry input.
    [DisallowMultipleComponent, DefaultExecutionOrder(900)]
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

        private enum State { Waiting, Running, Starting, Driving, Escaped }
        private sealed class Actor
        {
            internal Entry entry;
            internal CrewRunPose pose;
            internal Vector3 parked;
            internal Quaternion rotation;
            internal float firstLeg, runLength, driveLength;
            internal State state;
        }

        private Actor[] actors;
        private int revision;
        private float startedAt = -1f;
        private GUIStyle label;
        internal Transform StationRoot => stationRoot;
        internal int TankCount => entries == null ? 0 : entries.Length;
        internal bool TryGetTankPosition(int index, out Vector3 position)
        {
            position = default;
            if (entries == null || index < 0 || index >= entries.Length) return false;
            var tank = entries[index]?.tank;
            if (!tank || !tank.gameObject.activeInHierarchy) return false;
            position = tank.position;
            return true;
        }

#if UNITY_EDITOR
        public void ConfigureForAuthoring(M04AirfieldLaunch airfield, Transform root, Entry[] units)
        { launch = airfield; stationRoot = root; entries = units; }
#endif

        private void Start()
        {
            if (!launch || !stationRoot || entries == null || entries.Length != 3)
            { Debug.LogError("EVAC01: missing station binding.", this); enabled = false; return; }
            var validated = new Actor[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                if (e == null || !e.tank || !e.crew || !CrewRunPose.TryBind(e.crew, out var pose))
                { Debug.LogError("EVAC01: missing tank or readable accepted crew rig.", this); enabled = false; return; }
                float first = Vector3.Distance(e.spawn, e.approach);
                float second = Vector3.Distance(e.approach, e.board);
                float drive = Vector3.Distance(e.tank.position, e.exit);
                if (first < .1f || second < .1f || drive < 1f)
                { Debug.LogError("EVAC01: invalid authored path.", this); enabled = false; return; }
                validated[i] = new Actor { entry = e, pose = pose, parked = e.tank.position,
                    rotation = e.tank.rotation, firstLeg = first, runLength = first + second, driveLength = drive };
            }
            actors = validated;
            ResetSequence();
        }

        private void ResetSequence()
        {
            revision = launch.SortieRevision;
            startedAt = -1f;
            foreach (var a in actors)
            {
                a.state = State.Waiting;
                a.pose.Restore();
                a.entry.crew.SetPositionAndRotation(a.entry.spawn, Quaternion.LookRotation(a.entry.approach - a.entry.spawn));
                a.entry.crew.gameObject.SetActive(false);
                a.entry.tank.SetPositionAndRotation(a.parked, a.rotation);
                a.entry.tank.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (actors == null || !launch) return;
            // R belongs to FlightSession/M04ShipTrial; the launch revision is the
            // accepted reset signal, including Skip Takeoff and paused retries.
            if (revision != launch.SortieRevision) ResetSequence();
            if (!launch.FlightActive || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Time.deltaTime <= 0f) return;
            float now = launch.FlightElapsed;
            if (startedAt < 0f)
            {
#if UNITY_EDITOR
                var keys = Keyboard.current;
                if (Application.isFocused && keys != null && keys.f3Key.wasPressedThisFrame) startedAt = now;
#endif
                if (startedAt < 0f && now >= evacuationDelay) startedAt = evacuationDelay;
                if (startedAt < 0f) return;
            }
            for (int i = 0; i < actors.Length; i++)
                Evaluate(actors[i], now - startedAt - i * Mathf.Max(.1f, spawnInterval));
        }

        private void Evaluate(Actor a, float elapsed)
        {
            if (elapsed < 0f || a.state == State.Escaped) return;
            var e = a.entry;
            float runTime = a.runLength / Mathf.Max(.1f, runSpeed);
            if (elapsed < runTime)
            {
                float traveled = elapsed * Mathf.Max(.1f, runSpeed);
                bool first = traveled < a.firstLeg;
                Vector3 from = first ? e.spawn : e.approach;
                Vector3 to = first ? e.approach : e.board;
                float t = first ? traveled / a.firstLeg : (traveled - a.firstLeg) / (a.runLength - a.firstLeg);
                Quaternion facing = Quaternion.LookRotation(to - from, Vector3.up);
                // Blend the heading near the single authored corner without changing the accepted gait.
                if (!first)
                    facing = Quaternion.Slerp(Quaternion.LookRotation(e.approach - e.spawn), facing,
                        Mathf.Clamp01((traveled - a.firstLeg) / .8f));
                e.crew.SetPositionAndRotation(Vector3.Lerp(from, to, t), facing);
                if (a.state != State.Running) e.crew.gameObject.SetActive(true);
                a.state = State.Running;
                a.pose.Apply(traveled / Mathf.Max(.1f, strideLength) * Mathf.PI * 2f,
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .12f)));
                return;
            }
            if (a.state == State.Running || a.state == State.Waiting)
            {
                e.crew.SetPositionAndRotation(e.board, Quaternion.LookRotation(e.board - e.approach));
                e.crew.gameObject.SetActive(false);
                a.pose.Restore();
            }
            float driveTime = elapsed - runTime - Mathf.Max(.1f, seatedHold);
            if (driveTime <= 0f) { a.state = State.Starting; return; }
            float ramp = Mathf.Max(.1f, accelerationSeconds);
            float speed = Mathf.Max(.1f, tankSpeed);
            float traveledDrive = speed * (driveTime < ramp ? driveTime * driveTime / (2f * ramp) : driveTime - ramp * .5f);
            a.state = State.Driving;
            e.tank.SetPositionAndRotation(Vector3.Lerp(a.parked, e.exit, Mathf.Clamp01(traveledDrive / a.driveLength)), a.rotation);
            if (traveledDrive >= a.driveLength)
            { a.state = State.Escaped; e.tank.gameObject.SetActive(false); }
        }

        private void OnGUI()
        {
            if (actors == null || !launch || !launch.FlightActive || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            string text = startedAt < 0f ? $"STATION TEST | EVAC IN {Mathf.Max(0f, evacuationDelay-launch.FlightElapsed):F1}s" :
                $"STATION TEST | T1 {actors[0].state} / T2 {actors[1].state} / T3 {actors[2].state}";
#if UNITY_EDITOR
            if (startedAt < 0f) text += " | F3 start";
#endif
            var rect = new Rect((Screen.width - 510f) * .5f, 86f, 510f, 28f);
            GUI.Box(rect, GUIContent.none); GUI.Label(rect, text, label);
        }
    }
}
