using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Sandbox-only scenario. FlightSession retains input, camera, HUD and R.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(90)]
    public sealed class RockCanyonLoopFlight : MonoBehaviour, IFlightSessionEncounter
    {
        [SerializeField] private LineRenderer guide;
        private JetAssembly jet;
        private FlightController flight;
        private Afterburner boost;
        private Quaternion rest;
        private Vector3 previous;
        private bool crashed;
        private bool showGuide;

        public void Configure(LineRenderer line) => guide = line;
        public string DebugStatus => crashed ? "Terrain collision | R reset" : "Closed canyon | G guide | R reset";

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor,
            PlayerHitPoints health, float halfExtent)
        {
            jet = aircraft;
            flight = jet.GetComponent<FlightController>();
            boost = jet.GetComponent<Afterburner>();
            rest = flight.Visual ? flight.Visual.localRotation : Quaternion.identity;
            previous = jet.transform.position;
            if (guide) guide.enabled = false;

            // The authored CombatHUD is a root in this sandbox. Bind once,
            // during FlightSession.Awake, using the same warning as M01.
            // No saved scene migration or additional per-frame search required.
            CombatHud hud = null;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var candidate = root.GetComponent<CombatHud>();
                if (!candidate) continue;
                if (hud)
                {
                    Debug.LogError("ROCK03A: multiple CombatHUD roots; terrain warning not bound.", this);
                    return;
                }
                hud = candidate;
            }
            if (hud && flight && camera)
                TerrainCollisionWarning.Create(hud.transform, flight, camera);
            else
                Debug.LogError("ROCK03A: missing HUD, flight or camera for terrain warning.", this);
        }

        public void Restart()
        {
            if (!jet || !flight || !boost) return;
            crashed = false;
            if (flight.Visual) flight.Visual.localRotation = rest;
            boost.RestoreForRetry();
            flight.PrepareCruiseHandover();
            flight.enabled = true;
            previous = jet.transform.position;
        }

        public void SetAltitude(float altitude) { if (jet) previous = jet.transform.position; }

        private void LateUpdate()
        {
            if (!jet || !flight || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && Application.isFocused && keyboard.gKey.wasPressedThisFrame)
            {
                showGuide = !showGuide;
                if (guide) guide.enabled = showGuide;
            }
            if (crashed) return;
            Vector3 next = jet.transform.position;
            if (TerrainFlightCollision.TryHit(gameObject.scene, previous, next, 3.5f, out Vector3 impact))
            {
                jet.transform.position = impact;
                flight.enabled = false;
                boost.enabled = false;
                crashed = true;
            }
            previous = jet.transform.position;
        }

        private void OnGUI()
        {
            if (!jet || Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(12, 12, 370, 48), crashed ? "ROCK03A / TERRAIN COLLISION" : "ROCK03A / CLOSED CANYON");
            GUI.Label(new Rect(22, 34, 350, 22), crashed ? "R — restart at canyon entrance" : "A/D turn   W boost   S tight   G guide   R reset");
        }
    }
}
