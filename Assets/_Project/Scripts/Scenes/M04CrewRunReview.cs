using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Parked, editor-only visual review. Moves only the parked review tank; registers no combat actors.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(910)]
    public sealed class M04CrewRunReview : MonoBehaviour
    {
        [SerializeField] private Transform crew;
        [SerializeField] private Transform tank;
        [SerializeField] private M04AirfieldLaunch launch;
        [SerializeField] private Vector3 start, end;
        [SerializeField, Min(.1f)] private float runSpeed = 5.04f;
        [SerializeField, Min(.1f)] private float strideLength = 2.5625f;
        [SerializeField, Min(.1f)] private float seatedHold = 1.15f;
        [SerializeField, Min(.1f)] private float departureDistance = 18f;
        [SerializeField, Min(.1f)] private float departureSeconds = 4f;
        [SerializeField, Min(.1f)] private float departedHold = .8f;

#if UNITY_EDITOR
        private CrewRunPose pose;
        private Vector3 parkedPosition, tankParkedPosition, tankForward;
        private Quaternion parkedRotation, runRotation, tankParkedRotation;
        private bool parkedVisible, looping, bound;
        private float clock, runSeconds, distance;
        private GUIStyle label;
        private float DepartureStart => runSeconds + Mathf.Max(.1f, seatedHold);
        private float DepartureEnd => DepartureStart + Mathf.Max(.1f, departureSeconds);
        private float LoopSeconds => DepartureEnd + Mathf.Max(.1f, departedHold);

        public void ConfigureForAuthoring(Transform figure, M04AirfieldLaunch airfield, Vector3 startPoint, Vector3 endPoint)
        {
            crew = figure; launch = airfield; start = startPoint; end = endPoint;
        }

        private void Start()
        {
            if (!crew || !tank || !launch || !CrewRunPose.TryBind(crew, out pose))
            { Debug.LogError("CREW03: missing accepted CREW01 rig, review tank or M04 launch.", this); enabled = false; return; }
            tankParkedPosition = tank.position; tankParkedRotation = tank.rotation;
            tankForward = Vector3.ProjectOnPlane(tank.forward, Vector3.up).normalized;
            if (tankForward.sqrMagnitude < .5f)
            { Debug.LogError("CREW03: invalid tank heading.", this); enabled = false; return; }
            Vector3 direction = end - start; direction.y = 0f;
            distance = direction.magnitude;
            if (distance < .5f) { Debug.LogError("CREW02: invalid visual run endpoints.", this); enabled = false; return; }
            runRotation = Quaternion.LookRotation(direction, Vector3.up);
            parkedPosition = crew.position; parkedRotation = crew.rotation; parkedVisible = crew.gameObject.activeSelf;
            bound = true;
        }

        private void Update()
        {
            if (!bound) return;
            var keys = Keyboard.current;
            if (launch.PatrolActive || (keys != null && Application.isFocused && (keys.rKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame)))
            { if (looping) StopReview(); return; }
            if (MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (keys != null && Application.isFocused && keys.f3Key.wasPressedThisFrame)
            {
                if (looping) StopReview(); else BeginReview();
                return;
            }
            if (!looping || Time.deltaTime <= 0f) return;
            // Fixed authored straight vignette, not a navigation or combat actor.
            clock = Mathf.Repeat(clock + Time.deltaTime, LoopSeconds);
            Evaluate();
        }

        private void BeginReview()
        {
            looping = true; clock = 0f;
            runSeconds = distance / Mathf.Max(.1f, runSpeed);
            Evaluate();
        }

        private void Evaluate()
        {
            if (clock >= runSeconds)
            {
                crew.SetPositionAndRotation(end, runRotation);
                crew.gameObject.SetActive(false);
                float tMove = Mathf.Clamp01((clock - DepartureStart) / Mathf.Max(.1f, departureSeconds));
                // Ease into motion over the first quarter, then maintain speed.
                // Integral of a linear acceleration ramp, normalized to end at 1.
                const float ramp = .25f;
                float progress = (tMove < ramp ? tMove * tMove / (2f * ramp) : tMove - ramp * .5f) / (1f - ramp * .5f);
                tank.SetPositionAndRotation(tankParkedPosition + tankForward * (Mathf.Max(.1f, departureDistance) * progress), tankParkedRotation);
                return;
            }
            tank.SetPositionAndRotation(tankParkedPosition, tankParkedRotation);
            float t = Mathf.Clamp01(clock / runSeconds);
            // Keep the entire root on the authored ground line. Only the visual
            // skeleton gets vertical correction, so run endpoints remain fixed.
            crew.SetPositionAndRotation(Vector3.Lerp(start, end, t), runRotation);
            if (!crew.gameObject.activeSelf) crew.gameObject.SetActive(true);
            float phase = t * distance / Mathf.Max(.1f, strideLength) * Mathf.PI * 2f;
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(clock / .12f));
            pose.Apply(phase, blend);
        }

        private void StopReview()
        {
            if (!bound) return;
            looping = false; clock = 0f; pose.Restore();
            if (tank) tank.SetPositionAndRotation(tankParkedPosition, tankParkedRotation);
            if (crew)
            {
                crew.SetPositionAndRotation(parkedPosition, parkedRotation);
                crew.gameObject.SetActive(parkedVisible);
            }
        }

        private void LateUpdate()
        {
            // Takeoff handover occurs in the encounter's LateUpdate.
            if (bound && looping && launch.PatrolActive) StopReview();
        }

        private void OnDisable() { if (looping) StopReview(); }

        private void OnGUI()
        {
            if (!bound || launch.PatrolActive || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            var rect = new Rect((Screen.width - 360f) * .5f, 104f, 360f, 27f);
            string status = !looping ? "READY" : clock < runSeconds ? "RUNNING" :
                clock < DepartureStart ? "BOARDED / STARTING" : clock < DepartureEnd ? "DEPARTING" : "DEPARTED";
            GUI.Box(rect, GUIContent.none); GUI.Label(rect, "CREW03 | " + status + " | F3 loop / stop", label);
        }
#endif
    }

#if UNITY_EDITOR
    // Reusable cosmetic pose sampler for the accepted segmented CREW01 rig.
    // +Z is forward, Y up. Angles are artistic animation parameters only.
    internal sealed class CrewRunPose
    {
        private readonly Transform root, visual;
        private readonly Transform[] joints;
        private readonly Quaternion[] rest;
        private readonly Vector3 visualRest;
        private readonly MeshFilter[] boots;
        private readonly Vector3[][] bootVertices;

        private CrewRunPose(Transform root, Transform visual, Transform[] joints, MeshFilter[] boots)
        {
            this.root = root; this.visual = visual; this.joints = joints; this.boots = boots;
            visualRest = visual.localPosition;
            rest = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) rest[i] = joints[i].localRotation;
            bootVertices = new[] { boots[0].sharedMesh.vertices, boots[1].sharedMesh.vertices };
        }

        internal static bool TryBind(Transform root, out CrewRunPose result)
        {
            result = null;
            var visual = root.Find("Visual");
            if (!visual) return false;
            string[] paths = {
                "Pelvis", "Pelvis/Chest", "Pelvis/Chest/Head",
                "Pelvis/Chest/UpperArmL", "Pelvis/Chest/UpperArmL/ForearmL",
                "Pelvis/Chest/UpperArmR", "Pelvis/Chest/UpperArmR/ForearmR",
                "Pelvis/ThighL", "Pelvis/ThighL/ShinL", "Pelvis/ThighR", "Pelvis/ThighR/ShinR"
            };
            var nodes = new Transform[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            { nodes[i] = visual.Find(paths[i]); if (!nodes[i]) return false; }
            var boots = new MeshFilter[2];
            var left = nodes[8].Find("BootL"); var right = nodes[10].Find("BootR");
            if (!left || !right) return false;
            boots[0] = left.GetComponent<MeshFilter>(); boots[1] = right.GetComponent<MeshFilter>();
            foreach (var b in boots) if (!b || !b.sharedMesh || !b.sharedMesh.isReadable || b.sharedMesh.vertexCount == 0) return false;
            result = new CrewRunPose(root, visual, nodes, boots);
            return true;
        }

        private void Rotate(int joint, float x, float y, float z, float blend)
        { joints[joint].localRotation = rest[joint] * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(x,y,z), blend); }

        internal void Apply(float phase, float blend)
        {
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            visual.localPosition = visualRest;
            Rotate(0, 0f, 5f*s, 2f*s, blend);
            Rotate(1, 12f, -9f*s, -2f*s, blend);
            Rotate(2, -8f, 3f*s, 0f, blend);
            // Forward left leg pairs with backward left arm and vice versa.
            Rotate(3, 38f*s, 0f, 6f, blend);
            Rotate(4, -66f + 10f*s, 0f, 0f, blend);
            Rotate(5, -38f*s, 0f, -6f, blend);
            Rotate(6, -66f - 10f*s, 0f, 0f, blend);
            Rotate(7, -44f*s, 0f, 0f, blend);
            Rotate(8, 8f + 59f*Mathf.Max(0f,c), 0f, 0f, blend);
            Rotate(9, 44f*s, 0f, 0f, blend);
            Rotate(10, 8f + 59f*Mathf.Max(0f,-c), 0f, 0f, blend);
            // Actual sole vertices, not a guessed capsule: keep lowest boot at
            // ground level, with a small visual airborne bounce twice per cycle.
            float lowest = float.PositiveInfinity;
            for (int i = 0; i < boots.Length; i++)
                foreach (var v in bootVertices[i]) lowest = Mathf.Min(lowest, boots[i].transform.TransformPoint(v).y);
            float lift = blend * .045f * (1f - Mathf.Cos(2f*phase));
            float offset = root.position.y - lowest + lift;
            visual.position += Vector3.up * offset;
        }

        internal void Restore()
        {
            if (visual) visual.localPosition = visualRest;
            for (int i = 0; i < joints.Length; i++) if (joints[i]) joints[i].localRotation = rest[i];
        }
    }
#endif
}
