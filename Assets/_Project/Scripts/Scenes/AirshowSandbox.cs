using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // AIRSHOW01: scene-local noncombat test harness. FlightSession owns the
    // camera and retry pose; the real FlightController/Afterburner own motion.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)] // Choose the source before FlightController.Update.
    public sealed class AirshowSandbox : MonoBehaviour, IFlightSessionEncounter, IPlayerEngineAudioContext
    {
        private FlightController flight;
        private Afterburner fuel;
        private PlayerWeaponTrigger weapons;
        private Quaternion visualRest;
        private Mesh gridMesh;
        private Material gridMaterial;
        private GUIStyle label;
        private DemoPilot demo;
        private AirshowFlightLab lab;
        private AirshowCourse course;
        private AirshowCourseVisuals courseVisuals;
        private AirshowCourseStyle courseStyle;
        private AirshowExhibition exhibition;
        [Header("Review environment")]
        [SerializeField] private bool showPracticeGrid = true;
        [SerializeField] private bool useScratchCandidate = true;
        [Header("AIRSHOW06A course build (next F9/F10)")]
        [SerializeField, Range(4f, 35f)] private float courseHalfWidth = 12f;
        [SerializeField, Range(12f, 80f)] private float courseGateSpacing = 28f;
        [SerializeField, Range(0f, 4f)] private float courseEdgeTolerance = 1.5f;
        [SerializeField, Range(1f, 6f)] private float courseOutsideTimeMultiplier = 3f;
        [Header("AIRSHOW06B exhibition (next F9)")]
        [SerializeField, Range(2f, 10f)] private float balloonRadius = 5.5f;
        [SerializeField, Range(15f, 60f)] private float railgunAimLength = 36f;
        [SerializeField, Range(60f, 200f)] private float railgunRange = 135f;
        [SerializeField, Range(.25f, 5f)] private float railgunCooldown = 2f;
        [SerializeField, Range(0f, 5f)] private float balloonTimeBonus = 2f;
        private Vector3 spawn;
        private Quaternion spawnRotation;
        private ArcadeCameraFollow follow;
        public bool LabReady { get; private set; }
        private string CandidatePath => useScratchCandidate && File.Exists(AirshowFlightRun.Resolve("candidate.json"))
            ? AirshowFlightRun.Resolve("candidate.json")
            : Path.Combine(Path.GetDirectoryName(Application.dataPath), "Tools", "Airshow", "AIRSHOW05", "03-staircase", "reference.json");

        // Short proof of programmatic intent, not a course or exact replay.
        // Every command is processed by the ordinary flight controller/fuel.
        private sealed class DemoPilot : IFlightInputSource
        {
            private float elapsed;
            internal bool Finished => elapsed >= 6f;

            public FlightInput Read(float deltaTime)
            {
                float t = elapsed;
                elapsed += Mathf.Max(0f, deltaTime);
                if (t < 1.2f) return new FlightInput(0f, boost: true);
                if (t < 2f) return new FlightInput(-1f, maneuver: true);
                if (t < 3.6f) return new FlightInput(0f);
                if (t < 4.4f) return new FlightInput(1f, maneuver: true);
                if (t < 5.2f) return new FlightInput(-1f, precision: true);
                return new FlightInput(0f);
            }
        }

        public string DebugStatus => "AIRSHOW06B / " + InputLabel;
        private string InputLabel => course != null ? (lab.OwnsClock ? "COURSE / " + lab.Status : "COURSE / KEYBOARD") :
            lab != null && lab.OwnsClock ? "RUN / " + lab.Status :
            lab != null && lab.Recording ? "RECORDING" : !flight || flight.InputSource == null ? "KEYBOARD" :
            flight.InputSource == demo ? "DEMO PILOT" : "SCRIPT";
        public FlightController EngineAudioFlight => flight;
        public PlayerEnginePhase EngineAudioPhase => flight && flight.isActiveAndEnabled
            ? PlayerEnginePhase.Flight : PlayerEnginePhase.Silent;

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar radar,
            PlayerHitPoints health, float halfExtent)
        {
            flight = aircraft.GetComponent<FlightController>();
            fuel = aircraft.GetComponent<Afterburner>();
            weapons = aircraft.GetComponent<PlayerWeaponTrigger>();
            if (!flight || !flight.Visual || !fuel || !weapons)
            {
                Debug.LogError("AIRSHOW01: missing flight bindings.", this);
                enabled = false;
                return;
            }
            visualRest = flight.Visual.localRotation;
            spawn = flight.transform.position;
            spawnRotation = flight.transform.rotation;
            follow = camera.GetComponent<ArcadeCameraFollow>();
            lab = new AirshowFlightLab(flight, fuel);
            weapons.enabled = false;
            // The first deterministic baseline must use ordinary fuel rules.
            var cheats = aircraft.GetComponent<MissionCheats>();
            if (cheats) cheats.enabled = false;
        }

        private void Start()
        {
            Restart();
            if (showPracticeGrid) BuildGrid();
            LabReady = lab != null;
        }

        private void Update()
        {
            if (!flight || !flight.isActiveAndEnabled || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            var keys = Keyboard.current;
            if (Application.isFocused && keys != null && keys.rKey.wasPressedThisFrame) return;
            try
            {
                if (Application.isFocused && keys != null)
                {
                    if (keys.f12Key.wasPressedThisFrame)
                    {
                        SetCourseStyle(courseStyle == AirshowCourseStyle.RibbonVector
                            ? AirshowCourseStyle.Original : courseStyle + 1);
                    }
                    if (keys.f9Key.wasPressedThisFrame || keys.f10Key.wasPressedThisFrame)
                    {
                        BuildCourse(keys.f10Key.wasPressedThisFrame ? AirshowFlightRun.Resolve("last-recording.json") : CandidatePath);
                        return;
                    }
                    if (keys.f11Key.wasPressedThisFrame) { ClearCourse(); return; }
                    if (keys.f5Key.wasPressedThisFrame)
                    {
                        ClearCourse();
                        if (lab.Recording) lab.EndRecording();
                        else { ResetToStart(); lab.BeginRecording(); }
                        return;
                    }
                    if (keys.f6Key.wasPressedThisFrame)
                    {
                        var referencePath = AirshowFlightRun.Resolve("last-recording-result.json");
                        var reference = File.Exists(referencePath)
                            ? JsonUtility.FromJson<AirshowRunResult>(File.ReadAllText(referencePath)) : null;
                        BeginRun(AirshowFlightRun.Resolve("last-recording.json"),
                            AirshowFlightRun.Resolve("last-replay-result.json"), reference);
                        return;
                    }
                    if (keys.f7Key.wasPressedThisFrame)
                    {
                        RunFast(CandidatePath, AirshowFlightRun.Resolve("candidate-fast-result.json")); return;
                    }
                    if (keys.f8Key.wasPressedThisFrame)
                    {
                        if (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed)
                        {
                            BeginCourseReplay(CandidatePath);
                            return;
                        }
                        var path = AirshowFlightRun.Resolve("candidate-fast-result.json");
                        var reference = File.Exists(path)
                            ? JsonUtility.FromJson<AirshowRunResult>(File.ReadAllText(path)) : null;
                        BeginRun(CandidatePath, AirshowFlightRun.Resolve("candidate-replay-result.json"), reference);
                        return;
                    }
                    if (keys.f4Key.wasPressedThisFrame)
                    {
                        ClearCourse();
                        if (lab.Recording) lab.EndRecording();
                        if (lab.OwnsClock) { lab.Cancel(); return; }
                        if (flight.InputSource != null) { flight.SetInputSource(null); demo = null; }
                        else { demo = new DemoPilot(); flight.SetInputSource(demo); }
                        return;
                    }
                }
                if (lab.Replaying) { lab.Tick(Time.deltaTime); return; }
                if (lab.OwnsClock) return;
                // Do not steal ownership if an external source replaced the demo.
                if (demo != null && flight.InputSource != demo) demo = null;
                if (demo != null && demo.Finished) StopDemo();
            }
            catch (Exception ex) { lab.Cancel(); Debug.LogException(ex, this); }
        }

        private void LateUpdate()
        {
            if (!flight || !flight.isActiveAndEnabled ||
                MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            courseVisuals?.Refresh(Time.unscaledDeltaTime);
            if (exhibition == null) return;
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            bool fire = !lab.OwnsClock && Application.isFocused && mouse != null && mouse.leftButton.wasPressedThisFrame &&
                (keyboard == null || !keyboard.rKey.wasPressedThisFrame);
            exhibition.Tick(fire);
        }

        private void ResetToStart()
        {
            flight.transform.SetPositionAndRotation(spawn, spawnRotation);
            Restart();
            if (follow) follow.SnapToAircraft();
        }

        private void ClearCourse()
        {
            exhibition?.Dispose(); exhibition = null;
            courseVisuals?.Dispose(); courseVisuals = null;
            course?.Dispose(); course = null;
        }

        internal void SetCourseStyle(AirshowCourseStyle value)
        {
            courseStyle = value;
            courseVisuals?.SetStyle(value);
        }

        private void BuildCourse(string input)
        {
            // Re-evaluate the exact input with current tuning rather than using
            // possibly stale telemetry from a previous candidate or project revision.
            string output = AirshowFlightRun.Resolve("course-reference-result.json");
            RunFast(input, output);
            var result = JsonUtility.FromJson<AirshowRunResult>(File.ReadAllText(output));
            ResetToStart();
            course = new AirshowCourse(flight, result, courseHalfWidth, courseGateSpacing,
                courseEdgeTolerance, courseOutsideTimeMultiplier);
            try
            {
                courseVisuals = new AirshowCourseVisuals(transform, course, courseStyle);
                exhibition = AirshowExhibition.TryCreate(transform, flight, course, result.inputHash,
                    balloonRadius, railgunAimLength, railgunRange, railgunCooldown, balloonTimeBonus);
            }
            catch { ClearCourse(); throw; }
            Debug.Log("AIRSHOW06B: built course from " + input +
                (exhibition != null ? " / exhibition active" : " / no matching balloon layout"));
        }

        internal void BeginCourseReplay(string input)
        {
            BuildCourse(input);
            var steps = AirshowFlightRun.Load(input).Expand();
            lab.BeginReplay(steps, AirshowFlightRun.Resolve("course-replay-result.json"),
                AirshowFlightRun.Fingerprint(input), null);
        }

        private void BeginRun(string input, string output, AirshowRunResult expected)
        {
            ClearCourse();
            var steps = AirshowFlightRun.Load(input).Expand();
            var hash = AirshowFlightRun.Fingerprint(input);
            ResetToStart(); lab.BeginReplay(steps, output, hash, expected);
        }

        // Also called by the batch-mode editor bridge after the normal scene
        // has entered Play Mode. No render frames or time scaling per step.
        public void RunFast(string input, string output)
        {
            if (!LabReady || !isActiveAndEnabled) throw new InvalidOperationException("AIRSHOW03: lab not initialized.");
            try
            {
                BeginRun(input, output, null); lab.RunFast();
                if (follow) follow.SnapToAircraft();
            }
            catch { lab.Cancel(); throw; }
        }

        private void StopDemo()
        {
            if (flight && flight.InputSource == demo) flight.SetInputSource(null);
            demo = null;
        }

        public void Restart()
        {
            if (!flight || !fuel || !flight.Visual) return;
            lab?.Cancel();
            flight.SetInputSource(null);
            demo = null;
            weapons.enabled = false;
            flight.Visual.localRotation = visualRest;
            flight.PrepareCruiseHandover();
            fuel.enabled = false;
            fuel.enabled = true;
            flight.enabled = true;
            course?.Restart();
            courseVisuals?.Reset();
            exhibition?.Restart();
        }

        public void SetAltitude(float altitude) { } // No separate altitude lab controls.

        // Purely visual scale/speed cues, not a course or collision geometry.
        // A single mesh avoids dozens of individual line-renderer updates.
        private void BuildGrid()
        {
            var shader = Shader.Find("AirCombat/SandboxEffect");
            if (!shader) { Debug.LogWarning("AIRSHOW01: grid shader missing; free flight remains available."); return; }
            const float edge = 2000f;
            const int spacing = 100;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var colors = new List<Color>();
            var uv = new List<Vector2>();
            void Strip(Vector3 start, Vector3 end, float width, Color color)
            {
                Vector3 side = Vector3.Cross(Vector3.up, (end - start).normalized) * (width * .5f);
                int i = vertices.Count;
                vertices.Add(start - side); vertices.Add(start + side);
                vertices.Add(end + side); vertices.Add(end - side);
                indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
                indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
                for (int k = 0; k < 4; k++) { colors.Add(color); uv.Add(new Vector2(.5f, .5f)); }
            }
            for (int p = -(int)edge + spacing; p < edge; p += spacing)
            {
                bool major = p % 500 == 0;
                float width = major ? 1.6f : .8f;
                Color color = new Color(.19f, .25f, .19f, major ? .55f : .27f);
                Strip(new Vector3(p, .08f, -edge), new Vector3(p, .08f, edge), width, color);
                Strip(new Vector3(-edge, .08f, p), new Vector3(edge, .08f, p), width, color);
            }
            gridMesh = new Mesh { name = "Airshow / practice grid" };
            gridMesh.SetVertices(vertices);
            gridMesh.SetColors(colors);
            gridMesh.SetUVs(0, uv);
            gridMesh.SetTriangles(indices, 0);
            gridMesh.RecalculateBounds();
            gridMaterial = new Material(shader) { name = "Airshow / practice grid" };
            var root = new GameObject("Airshow / scale reference", typeof(MeshFilter), typeof(MeshRenderer));
            root.transform.SetParent(transform, false);
            root.GetComponent<MeshFilter>().sharedMesh = gridMesh;
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = gridMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void OnGUI()
        {
            if (!flight || !fuel || Event.current.type != EventType.Repaint) return;
            if (label == null)
                label = new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = Color.white } };
            GUI.Box(new Rect(12f, 12f, 490f, course != null ? 194f : 134f), GUIContent.none);
            GUI.Label(new Rect(20f, 17f, 440f, 22f), "AIRSHOW / " + InputLabel, label);
            string mode = fuel.IsActive ? "BOOST" : fuel.IsManeuvering ? "MANEUVER" : "CRUISE";
            GUI.Label(new Rect(20f, 38f, 344f, 22f), $"{mode}  |  SPEED {flight.CurrentSpeed:F0}  |  FUEL {fuel.Charge01:P0}", label);
            GUI.Label(new Rect(20f, 59f, 344f, 20f), "W/S A/D Shift | F4 demo / manual | R reset", label);
            GUI.Label(new Rect(20f, 79f, 440f, 20f), "F5 record/save | F6 replay | F7 fast | F8 candidate", label);
            GUI.Label(new Rect(20f, 99f, 470f, 20f), "F9 candidate course | F10 recorded course | F11 clear", label);
            if (course != null && course.Outside) label.normal.textColor = new Color(1f, .32f, .25f);
            GUI.Label(new Rect(20f, 119f, 470f, 20f), course != null ? course.Status : $"{lab?.Status}  |  {lab?.Elapsed:F2}s", label);
            label.normal.textColor = Color.white;
            if (course != null)
            {
                GUI.Label(new Rect(20f, 139f, 470f, 20f), course.Guidance, label);
                GUI.Label(new Rect(20f, 159f, 470f, 20f), exhibition != null
                    ? (lab.OwnsClock ? "REPLAY | " : "LMB | ") + exhibition.Status : "Balloon layout: Staircase reference only", label);
                string styleName = courseStyle switch
                {
                    AirshowCourseStyle.Ribbon => "A / Holographic Ribbon",
                    AirshowCourseStyle.Beacons => "B / Floating Beacons",
                    AirshowCourseStyle.Energy => "C / Energy Corridor",
                    AirshowCourseStyle.Aviation => "D / Aviation HUD",
                    AirshowCourseStyle.RibbonLite => "E / Ribbon Lite",
                    AirshowCourseStyle.RibbonVector => "F / Ribbon Vector",
                    _ => "Original"
                };
                GUI.Label(new Rect(20f, 179f, 470f, 20f), $"F12 {styleName}   |   Shift+F8 course replay", label);
            }
        }

        private void OnDisable() { ClearCourse(); StopDemo(); lab?.Cancel(); }

        private void OnDestroy()
        {
            ClearCourse();
            lab?.Dispose();
            if (gridMesh) Destroy(gridMesh);
            if (gridMaterial) Destroy(gridMaterial);
        }
    }
}
