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
        // Bombs use their existing blast radius, not the larger body-crash ring.
        internal static GroundImpactEvent Bomb(Vector3 p, Vector3 velocity, float radius)
            => new GroundImpactEvent(p, velocity, radius, radius, 1f);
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
        private readonly GroundPropReview props;
        private readonly CrashTerrainQuery terrain;
        private readonly DamageTrailPool terrainFx;
        private readonly IGroundImpactResponse productionForest;
        internal GroundImpactRouter(CrashForestReview forest, CrashSurfaceReview surfaces, GroundPropReview props = null,
            CrashTerrainQuery terrain = null, DamageTrailPool terrainFx = null, IGroundImpactResponse productionForest = null)
        {
            this.forest = forest; this.surfaces = surfaces; this.props = props; this.terrain = terrain;
            this.terrainFx = terrainFx; this.productionForest = productionForest;
        }
        public GroundSurfaceKind KindAt(Vector3 position)
            {
            var kind = surfaces ? surfaces.KindAt(position) : GroundSurfaceKind.Ground;
            return kind == GroundSurfaceKind.Ground && terrain != null && terrain.IsRock(position)
                ? GroundSurfaceKind.Rock : kind;
        }
        public void React(GroundImpactEvent impact)
        {
            var kind = KindAt(impact.Position);
            if (surfaces) surfaces.React(impact, kind);
            else if (kind == GroundSurfaceKind.Rock)
                terrainFx?.EmitRockContact(impact.Position, impact.Velocity, impact.Strength >= .75f);
            if (kind == GroundSurfaceKind.Water) return;
            if (forest) forest.React(impact);
            productionForest?.React(impact);
            if (props) props.React(impact);
        }
    }

    // Optional authored surface for the bomb predictor and projectile. No scene
    // lookup or production collider/target changes when the interface is absent.
    internal interface IBombReviewSurface
    {
        bool TryContact(Vector3 from, Vector3 to, out Vector3 point, out float fraction);
        bool TryHeight(float x, float z, out float y);
    }

    internal interface IGroundImpactResponse
    {
        void React(GroundImpactEvent impact);
    }
}
