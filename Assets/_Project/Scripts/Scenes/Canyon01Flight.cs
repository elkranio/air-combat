using UnityEngine;

namespace AirCombat
{
    // Sandbox-only. Reuses the same collision/warning as ROCK03A, no guided flight.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(90)]
    public sealed class Canyon01Flight : MonoBehaviour, IFlightSessionEncounter
    {
        private JetAssembly jet;
        private FlightController flight;
        private Afterburner boost;
        private Quaternion rest;
        private Vector3 previous;
        private bool crashed;
        public string DebugStatus => crashed ? "Terrain collision | R reset" : "S-Pass | A/D steer | W boost | S tight | R reset";

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor,
            PlayerHitPoints health, float halfExtent)
        {
            jet = aircraft;
            flight = jet.GetComponent<FlightController>();
            boost = jet.GetComponent<Afterburner>();
            rest = flight.Visual ? flight.Visual.localRotation : Quaternion.identity;
            previous = jet.transform.position;
            CombatHud hud = null;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var candidate = root.GetComponent<CombatHud>();
                if (!candidate) continue;
                if (hud) { Debug.LogError("CANYON01: multiple CombatHUD roots.", this); return; }
                hud = candidate;
            }
            if (hud && flight && camera) TerrainCollisionWarning.Create(hud.transform, flight, camera);
            else Debug.LogError("CANYON01: terrain warning binding missing.", this);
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
            if (!jet || !flight || crashed || MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (TerrainFlightCollision.TryHit(gameObject.scene, previous, jet.transform.position, 3.5f, out Vector3 impact))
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
            GUI.Box(new Rect(12, 12, 395, 48), crashed ? "CANYON01 / TERRAIN COLLISION" : "CANYON01 / S-PASS");
            GUI.Label(new Rect(22, 34, 375, 22), crashed ? "R — restart at canyon entrance" : "A/D turn   W boost   S tight   R reset");
        }
    }
}
