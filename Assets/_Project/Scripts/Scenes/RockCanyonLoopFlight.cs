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
