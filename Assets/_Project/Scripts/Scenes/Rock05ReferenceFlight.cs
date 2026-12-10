using UnityEngine;

namespace AirCombat
{
    // Art-only fly-around. No weapon, obstacle or mission behavior is added.
    [DisallowMultipleComponent]
    public sealed class Rock05ReferenceFlight : MonoBehaviour, IFlightSessionEncounter
    {
        private FlightController flight;
        private Afterburner boost;
        private Quaternion rest;
        public string DebugStatus => "ROCK05 / visual study (no rock contact)";

        public void Bind(JetAssembly aircraft, Camera camera, AircraftRadar sensor,
            PlayerHitPoints health, float halfExtent)
        {
            flight = aircraft.GetComponent<FlightController>();
            boost = aircraft.GetComponent<Afterburner>();
            rest = flight.Visual ? flight.Visual.localRotation : Quaternion.identity;
        }
        public void Restart()
        {
            if (!flight || !boost) return;
            if (flight.Visual) flight.Visual.localRotation = rest;
            boost.RestoreForRetry();
            flight.PrepareCruiseHandover();
            flight.enabled = true;
        }
        public void SetAltitude(float altitude) { }
    }
}
