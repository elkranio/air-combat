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

    internal enum GroundSurfaceKind { Ground, Rock, Water }

    // Query only the chosen contact point. Actual terrain height is still supplied
    // by the flight/contact code, not by this presentation router.
    internal interface IGroundSurfaceQuery
    {
        GroundSurfaceKind KindAt(Vector3 position);
    }

    internal sealed class GroundImpactRouter : IGroundImpactResponse, IGroundSurfaceQuery
    {
        private readonly CrashForestReview forest;
        private readonly CrashSurfaceReview surfaces;
        internal GroundImpactRouter(CrashForestReview forest, CrashSurfaceReview surfaces)
        { this.forest = forest; this.surfaces = surfaces; }
        public GroundSurfaceKind KindAt(Vector3 position)
            => surfaces ? surfaces.KindAt(position) : GroundSurfaceKind.Ground;
        public void React(GroundImpactEvent impact)
        {
            var kind = KindAt(impact.Position);
            if (surfaces) surfaces.React(impact, kind);
            if (kind != GroundSurfaceKind.Water && forest) forest.React(impact);
        }
    }

    internal interface IGroundImpactResponse
    {
        void React(GroundImpactEvent impact);
    }
}
