using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AirCombat
{
    // AS03: FlightSession owns R and the player reset pose. This is the only
    // encounter/phase owner in M05; the flight laboratory is not present.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public sealed class Mission05Airshow : MonoBehaviour, IFlightSessionEncounter, IPlayerEngineAudioContext
    {
        [SerializeField] private Transform takeoffSpawn, courseStart;
        [SerializeField] private TextAsset referenceGzip, referenceCommands, balloonLayout;
        // Explicit asset dependencies for the shared runtime Shader.Find calls.
        [SerializeField] private Shader[] showShaders;
        private enum Phase { Ready, Takeoff, Approach, Show, Complete }
        private Phase phase;
        private const float Roll = 2.2f, Climb = 2.5f, Pitch = 18f;
        private FlightController flight;
        private Afterburner fuel;
        private PlayerWeaponTrigger weapons;
        private AfterburnerVfx flames;
        private ArcadeCameraFollow follow;
        private PlayerHitPoints health;
        private Quaternion visualRest;
        private ScriptedTakeoff takeoff;
        private AirshowCourse course;
        private AirshowCourseVisuals visuals;
        private AirshowExhibition exhibition;
        private GameObject entry;
        private Material entryMaterial;
        private GUIStyle label;
        private bool bound;
#if UNITY_EDITOR
        private List<AirshowCommand> qaSteps;
        private int qaIndex;
        private double qaCredit;
        private bool qaProbe, qaFired;
#endif
        public string DebugStatus => course == null ? "M05 / UNBOUND" : $"M05 / {phase} | {course.Status}";
        public FlightController EngineAudioFlight => flight;
        public PlayerEnginePhase EngineAudioPhase => !bound || !isActiveAndEnabled ? PlayerEnginePhase.Silent : phase switch
        {
            Phase.Ready => PlayerEnginePhase.Ready,
            Phase.Takeoff => PlayerEnginePhase.Takeoff,
            _ => PlayerEnginePhase.Flight
        };

#if UNITY_EDITOR
        public void ConfigureForAuthoring(Transform spawn, Transform start, TextAsset telemetry,
            TextAsset commands, TextAsset balloons, Shader[] shaders)
        {
            takeoffSpawn = spawn; courseStart = start;
            referenceGzip = telemetry; referenceCommands = commands; balloonLayout = balloons;
            showShaders = shaders;
            // Fail the binding pass before saving if the imported pair is invalid.
            ReadReference();
        }
#endif
        private static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        }

        private AirshowRunResult ReadReference()
        {
            if (!referenceGzip || !referenceCommands || !balloonLayout)
                throw new InvalidDataException("AS03: missing serialized Staircase assets.");
            using var source = new MemoryStream(referenceGzip.bytes, false);
            using var gzip = new GZipStream(source, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip, Encoding.UTF8);
            var result = JsonUtility.FromJson<AirshowRunResult>(reader.ReadToEnd());
            // Git on Windows may normalize text line endings. Accept only the
            // exact command bytes, or the LF/CRLF representations of that text.
            string lf = referenceCommands.text.Replace("\r\n", "\n");
            bool matches = result != null && !string.IsNullOrEmpty(result.inputHash) &&
                (string.Equals(result.inputHash, Hash(referenceCommands.bytes), StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(result.inputHash, Hash(Encoding.UTF8.GetBytes(lf)), StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(result.inputHash, Hash(Encoding.UTF8.GetBytes(lf.Replace("\n", "\r\n"))), StringComparison.OrdinalIgnoreCase));
            if (!matches) throw new InvalidDataException("AS03: telemetry does not match the committed reference commands.");
            return result;
        }

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar radar,
            PlayerHitPoints playerHealth, float halfExtent)
        {
            flight = aircraft.GetComponent<FlightController>();
            fuel = aircraft.GetComponent<Afterburner>();
            weapons = aircraft.GetComponent<PlayerWeaponTrigger>();
            health = playerHealth;
            follow = camera.GetComponent<ArcadeCameraFollow>();
            if (!flight || !flight.Visual || !fuel || !weapons || !takeoffSpawn || !courseStart || !follow)
                throw new InvalidOperationException("AS03: incomplete flight/session binding.");
            if (Vector3.Distance(flight.transform.position, takeoffSpawn.position) > .05f ||
                Quaternion.Angle(flight.transform.rotation, takeoffSpawn.rotation) > .05f)
                throw new InvalidOperationException("AS03: saved player pose must match the runway spawn.");
            if (Vector3.Distance(courseStart.position, new Vector3(0f, 78f, -1000f)) > .05f ||
                Quaternion.Angle(courseStart.rotation, Quaternion.identity) > .05f)
                throw new InvalidOperationException("AS03: Staircase start anchor moved.");
            flight.enabled = false;
            weapons.enabled = false;
            var cheats = aircraft.GetComponent<MissionCheats>();
            if (cheats) cheats.enabled = false;
            visualRest = flight.Visual.localRotation;
            flames = flight.Visual.GetComponent<AfterburnerVfx>();
            takeoff = new ScriptedTakeoff(flight.transform, flight.Visual, takeoffSpawn.position,
                takeoffSpawn.rotation, visualRest);
            try
            {
                course = new AirshowCourse(flight, ReadReference(), 12f, 28f, 1.5f, 3f,
                    new Pose(courseStart.position, courseStart.rotation), waitForStart: true, saveDiagnostics: false);
                if (course.SectionCount != 93) throw new InvalidDataException("AS03: expected 93 Staircase gates.");
                visuals = new AirshowCourseVisuals(transform, course, AirshowCourseStyle.RibbonVector);
                exhibition = AirshowExhibition.CreateFromJson(transform, flight, course, balloonLayout.text,
                    courseStart.position.y, 5.5f, 36f, 135f, 2f, 2f);
                BuildEntry();
                bound = true;
            }
            catch
            {
                DisposeShow();
                throw;
            }
        }

        private void Start() { if (bound) Restart(); }

        public void Restart()
        {
            if (!bound) return;
#if UNITY_EDITOR
            StopQa();
#endif
            phase = Phase.Ready;
            flight.enabled = false;
            flight.SetInputSource(null);
            flight.SetManualDrive(false);
            weapons.enabled = false;
            flight.transform.SetPositionAndRotation(takeoffSpawn.position, takeoffSpawn.rotation);
            flight.Visual.localRotation = visualRest;
            if (flames) flames.SetManeuverFlames(false);
            fuel.enabled = false; fuel.enabled = true;
            flight.PrepareCruiseHandover();
            if (health) health.ResetHealth();
            takeoff.ResetTimer();
            course.Restart();
            visuals.Reset();
            exhibition.Restart();
            entry.SetActive(false);
            follow.SnapToAircraft();
        }

        public void SetAltitude(float altitude) { } // no lab height switching in M05

        private void BeginTakeoff()
        {
            phase = Phase.Takeoff;
            if (flames) flames.SetManeuverFlames(true);
        }

        private void EnterApproach()
        {
            flight.Visual.localRotation = visualRest;
            if (flames) flames.SetManeuverFlames(false);
            flight.PrepareCruiseHandover();
            // ScriptedTakeoff does not emit FlightStepped. Reset the sweep origin
            // at its real end, never sweep from the runway across the show gate.
            course.Restart();
            phase = Phase.Approach;
            entry.SetActive(true);
            flight.enabled = true;
        }

        private void LateUpdate()
        {
            if (!bound || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            var keys = Keyboard.current;
            bool focused = Application.isFocused;
            // FlightSession.Update already handled R; do not launch or fire on
            // the reset frame, even if W/LMB are pressed simultaneously.
            if (focused && keys != null && keys.rKey.wasPressedThisFrame) return;
            float dt = Time.deltaTime;
            if (phase == Phase.Ready)
            {
#if UNITY_EDITOR
                if (focused && keys != null && (keys.f7Key.wasPressedThisFrame || keys.f8Key.wasPressedThisFrame))
                { BeginQa(keys.f7Key.wasPressedThisFrame); return; }
#endif
                if (focused && keys != null && keys.wKey.wasPressedThisFrame) BeginTakeoff();
                return;
            }
            if (phase == Phase.Takeoff)
            {
                if (takeoff.Tick(dt, flight.CruiseSpeed, Roll, Climb, courseStart.position.y, Pitch)) EnterApproach();
                return; // no extra flight displacement on the handover frame
            }
            if (phase == Phase.Complete) return;
#if UNITY_EDITOR
            bool wasQa = qaSteps != null;
            if (wasQa) TickQa(dt);
#else
            const bool wasQa = false;
#endif
            if (phase == Phase.Approach && course.Started)
            {
                phase = Phase.Show;
                entry.SetActive(false);
                Debug.Log($"AS03: start crossed; course clock {course.ActualTime:F3}s (post-crossing fraction only).", this);
            }
            visuals.Refresh(Time.unscaledDeltaTime);
            var mouse = Mouse.current;
            exhibition.Tick(!wasQa && phase == Phase.Show && focused && mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (course.Complete)
            {
                phase = Phase.Complete;
#if UNITY_EDITOR
                StopQa();
#endif
                Debug.Log($"AS03 COMPLETE: {course.Status} | actual {course.ActualTime:F4}s | outside {course.OutsideSeconds:F4}s | {exhibition.Status}", this);
            }
        }

#if UNITY_EDITOR
        // Explicit isolated QA entry, only from Ready. Never used by W launch
        // or manual approach. Start on the exact reference plane; the first
        // positive flight step must still satisfy the shared entry condition.
        private void BeginQa(bool probe)
        {
            qaSteps = JsonUtility.FromJson<AirshowFlightRun>(referenceCommands.text).Expand();
            qaIndex = 0; qaCredit = 0; qaProbe = probe; qaFired = false;
            flight.transform.SetPositionAndRotation(courseStart.position, courseStart.rotation);
            flight.Visual.localRotation = visualRest;
            fuel.enabled = false; fuel.enabled = true;
            EnterApproach();
            flight.SetManualDrive(true);
            follow.SnapToAircraft();
            Debug.Log("AS03 QA: isolated airborne reference start (not the normal launch path).", this);
        }

        private void TickQa(float dt)
        {
            qaCredit += Math.Max(0, dt);
            while (qaSteps != null && qaIndex < qaSteps.Count && qaCredit + 1e-8 >= qaSteps[qaIndex].duration)
            {
                var command = qaSteps[qaIndex++];
                qaCredit -= command.duration;
                flight.StepManual(command.Input, command.duration);
                // B1's committed aim window is 1.048..1.944; use its 1.478s
                // reference fire point. This calls the ordinary ray-sphere shot.
                if (qaProbe && !qaFired && course.ActualTime >= 1.478f)
                {
                    qaFired = true;
                    exhibition.Tick(true);
                    Debug.Log("AS03 QA B1: " + exhibition.Status, this);
                }
                if (course.Complete || qaIndex >= qaSteps.Count || (qaProbe && course.ActualTime >= 1.8f))
                {
                    if (!qaProbe && !course.Complete)
                        Debug.LogError("AS03 QA: reference input ended before the final gate.", this);
                    if (qaProbe) Debug.Log("AS03 QA: manual control; deliberately leave the corridor and rejoin the current gate.", this);
                    StopQa();
                }
            }
        }

        private void StopQa()
        {
            qaSteps = null; qaIndex = 0; qaCredit = 0; qaProbe = qaFired = false;
            if (flight) flight.SetManualDrive(false);
        }
#endif

        private void BuildEntry()
        {
            var shader = Shader.Find("AirCombat/SandboxEffect");
            if (!shader) throw new InvalidOperationException("AS03: missing entry shader.");
            entryMaterial = new Material(shader) { name = "M05 / entry marker" };
            entry = new GameObject("M05 / start gate");
            entry.transform.SetParent(transform, false);
            Vector3 p = courseStart.position, f = courseStart.forward, r = courseStart.right;
            float width = course.EffectiveHalfWidth;
            Line("Entrance", p - r * width, p + r * width);
            Line("Left arrow", p - f * 15f - r * 5f, p - f * 4f);
            Line("Right arrow", p - f * 15f + r * 5f, p - f * 4f);
            entry.SetActive(false);
        }

        private void Line(string name, Vector3 a, Vector3 b)
        {
            var obj = new GameObject(name, typeof(LineRenderer));
            obj.transform.SetParent(entry.transform, false);
            var line = obj.GetComponent<LineRenderer>();
            line.sharedMaterial = entryMaterial;
            line.useWorldSpace = true; line.positionCount = 2;
            line.SetPosition(0, a); line.SetPosition(1, b);
            line.widthMultiplier = 1.3f;
            line.startColor = line.endColor = new Color(1f, .73f, .17f, 1f);
            line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
        }

        private void OnGUI()
        {
            if (!bound || Event.current.type != EventType.Repaint || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
            GUI.Box(new Rect(12f, 12f, 510f, 128f), GUIContent.none);
            string title = phase switch
            {
                Phase.Ready => "AIRSHOW / W TAKE OFF",
                Phase.Takeoff => "AIRSHOW / TAKEOFF",
                Phase.Approach => "AIRSHOW / APPROACH START — TIME 0.00s",
                Phase.Show => course.Status,
                _ => "AIRSHOW COMPLETE / " + course.Status
            };
            label.normal.textColor = course.Outside ? new Color(1f, .32f, .25f) : Color.white;
            GUI.Label(new Rect(22f, 16f, 490f, 24f), title, label);
            label.normal.textColor = Color.white;
            string detail = phase == Phase.Approach ? ApproachGuidance() : phase == Phase.Show ? course.Guidance :
                phase == Phase.Complete ? "Exhibition finished — free flight" : "A/D steer | W boost | S tight | Shift precision";
            GUI.Label(new Rect(22f, 40f, 490f, 24f), detail, label);
            GUI.Label(new Rect(22f, 64f, 490f, 24f), phase == Phase.Show || phase == Phase.Complete ? exhibition.Status : "0/93 gates | 0/8 balloons | LMB after entry", label);
            GUI.Label(new Rect(22f, 88f, 490f, 24f), $"Actual {course.ActualTime:F2}s | Outside {course.OutsideSeconds:F2}s", label);
            GUI.Label(new Rect(22f, 112f, 490f, 24f), "R retry from runway", label);
        }

        private string ApproachGuidance()
        {
            Vector3 delta = courseStart.position - flight.transform.position; delta.y = 0f;
            bool beyond = Vector3.Dot(-delta, courseStart.forward) >= 0f;
            // A missed entrance is recoverable: guide back to a south-side
            // setup point, then approach the start in its forward direction.
            Vector3 aim = beyond ? delta - courseStart.forward * 100f : delta;
            float angle = Vector3.SignedAngle(flight.transform.forward, aim, Vector3.up);
            return $"{(beyond ? "TURN BACK" : "ENTRY +Z")} | {aim.magnitude:F0}u | {(angle < -5f ? "LEFT" : angle > 5f ? "RIGHT" : "AHEAD")} {Mathf.Abs(angle):F0} deg";
        }

        private void DisposeShow()
        {
            exhibition?.Dispose(); exhibition = null;
            visuals?.Dispose(); visuals = null;
            course?.Dispose(); course = null;
            if (entry) { entry.SetActive(false); Destroy(entry); }
            if (entryMaterial) Destroy(entryMaterial);
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR
            StopQa();
#endif
            DisposeShow();
        }
    }
}
