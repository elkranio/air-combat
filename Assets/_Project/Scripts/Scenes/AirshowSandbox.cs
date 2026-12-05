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

        public string DebugStatus => "AIRSHOW02 / " + InputLabel;
        private string InputLabel => !flight || flight.InputSource == null ? "KEYBOARD" :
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
            weapons.enabled = false;
            // The first deterministic baseline must use ordinary fuel rules.
            var cheats = aircraft.GetComponent<MissionCheats>();
            if (cheats) cheats.enabled = false;
        }

        private void Start()
        {
            Restart();
            BuildGrid();
        }

        private void Update()
        {
            if (!flight || !flight.isActiveAndEnabled || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            // Do not steal ownership if a different external source replaced the demo.
            if (demo != null && flight.InputSource != demo) demo = null;
            if (demo != null && demo.Finished) StopDemo();
            var keys = Keyboard.current;
            if (!Application.isFocused || keys == null || keys.rKey.wasPressedThisFrame || !keys.f4Key.wasPressedThisFrame) return;
            if (flight.InputSource != null)
            {
                flight.SetInputSource(null);
                demo = null;
            }
            else
            {
                demo = new DemoPilot();
                flight.SetInputSource(demo);
            }
        }

        private void StopDemo()
        {
            if (flight && flight.InputSource == demo) flight.SetInputSource(null);
            demo = null;
        }

        public void Restart()
        {
            if (!flight || !fuel || !flight.Visual) return;
            flight.SetInputSource(null);
            demo = null;
            weapons.enabled = false;
            flight.Visual.localRotation = visualRest;
            flight.PrepareCruiseHandover();
            fuel.enabled = false;
            fuel.enabled = true;
            flight.enabled = true;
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
            GUI.Box(new Rect(12f, 12f, 360f, 70f), GUIContent.none);
            GUI.Label(new Rect(20f, 17f, 344f, 22f), "AIRSHOW / " + InputLabel, label);
            string mode = fuel.IsActive ? "BOOST" : fuel.IsManeuvering ? "MANEUVER" : "CRUISE";
            GUI.Label(new Rect(20f, 38f, 344f, 22f), $"{mode}  |  SPEED {flight.CurrentSpeed:F0}  |  FUEL {fuel.Charge01:P0}", label);
            GUI.Label(new Rect(20f, 59f, 344f, 20f), "W/S  A/D  Shift  |  F4 demo  |  R reset", label);
        }

        private void OnDisable() => StopDemo();

        private void OnDestroy()
        {
            if (gridMesh) Destroy(gridMesh);
            if (gridMaterial) Destroy(gridMaterial);
        }
    }
}
