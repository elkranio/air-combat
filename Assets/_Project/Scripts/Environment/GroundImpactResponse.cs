using UnityEngine;

namespace AirCombat
{
    // Presentation/environment event; not a combat damage or objective event.
    // Future bombs can supply their own radii and strength without knowing forest internals.
    internal readonly struct GroundImpactEvent
    {
        internal readonly Vector3 Position, Velocity;
        internal readonly float CoreRadius, Radius, Strength;
        internal GroundImpactEvent(Vector3 position, Vector3 velocity, float coreRadius, float radius, float strength)
        {
            Position = position; Velocity = velocity;
            CoreRadius = Mathf.Max(0f, coreRadius);
            Radius = Mathf.Max(CoreRadius, radius);
            Strength = Mathf.Clamp01(strength);
        }
        internal static GroundImpactEvent Crash(Vector3 p, Vector3 velocity, bool body)
            => new GroundImpactEvent(p, velocity, body ? 7f : 3f, body ? 15f : 8f, body ? 1f : .43f);
    }

    internal interface IGroundImpactResponse
    {
        void React(GroundImpactEvent impact);
    }
}
