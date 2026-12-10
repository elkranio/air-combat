using UnityEngine;

namespace AirCombat
{
    // Flat sandbox patches, not terrain colliders. One XZ lookup at each impact.
    [DisallowMultipleComponent]
    public sealed class CrashSurfaceReview : MonoBehaviour
    {
        [SerializeField] private Transform rock, water;
        private DamageTrailPool fx;
#if UNITY_EDITOR
        public void Configure(Transform rockPatch, Transform waterPatch)
        { rock = rockPatch; water = waterPatch; }
#endif
        internal void Initialize(DamageTrailPool effects)
        {
            fx = effects;
            fx?.PrepareSurfaceFx();
        }
        private static bool Contains(Transform patch, Vector3 p)
        {
            if (!patch) return false;
            Vector3 local = patch.InverseTransformPoint(p);
            return Mathf.Abs(local.x) <= .5f && Mathf.Abs(local.z) <= .5f;
        }
        internal GroundSurfaceKind KindAt(Vector3 p)
            => Contains(water,p) ? GroundSurfaceKind.Water : Contains(rock,p) ? GroundSurfaceKind.Rock : GroundSurfaceKind.Ground;
        internal void React(GroundImpactEvent impact, GroundSurfaceKind kind)
        {
            if (fx == null) return;
            bool body = impact.Strength >= .75f;
            if (kind == GroundSurfaceKind.Rock)
                fx.EmitRockContact(impact.Position, impact.Velocity, body);
            else if (kind == GroundSurfaceKind.Water && water)
            {
                Vector3 p = impact.Position;
                p.y = water.TransformPoint(new Vector3(0f,.5f,0f)).y + .035f;
                Vector3 local = water.InverseTransformPoint(p), scale = water.lossyScale;
                // Bound the ripple radius by the closest shore. Spray may cross it.
                float margin = Mathf.Min((.5f-Mathf.Abs(local.x))*Mathf.Abs(scale.x),
                    (.5f-Mathf.Abs(local.z))*Mathf.Abs(scale.z));
                fx.EmitWaterContact(p,impact.Velocity,body,Mathf.Max(0f,margin));
            }
        }
    }
}
