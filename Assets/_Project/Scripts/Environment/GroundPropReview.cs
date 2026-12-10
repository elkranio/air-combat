using System.Collections.Generic;
using UnityEngine;

namespace AirCombat
{
    // DESTRUCT01: one dry-land response for decorative buildings. All geometry
    // is authored before Play; no scene queries, rigidbodies or per-hit instantiation.
    [DisallowMultipleComponent]
    public sealed class GroundPropReview : MonoBehaviour, IGroundImpactResponse, IBombReviewSurface
    {
        private sealed class Prop
        {
            internal Transform root, intact, ruin;
            internal bool destroyed;
            internal float remaining, smokeDebt, fireDebt;
            internal Vector3 fireA, fireB;
        }
        // PG02's existing PG07 collision footprint. Ground-relative and yaw-only.
        private static readonly Bounds BuildingBox = new Bounds(new Vector3(0f,3.7f,-.5f),new Vector3(26f,7.4f,17f));
        private readonly List<Prop> props = new List<Prop>(3);
        private readonly List<Prop> burning = new List<Prop>(3);
        private DamageTrailPool fx;
        private bool initialized;
        internal int Count => props.Count;
        internal int DestroyedCount { get; private set; }

        internal void Initialize(DamageTrailPool effects)
        {
            if (initialized) return;
            fx = effects;
            foreach (Transform root in transform)
            {
                var intact = root.Find("Intact"); var ruin = root.Find("Ruin");
                if (!intact || !ruin) continue;
                var prop = new Prop { root = root, intact = intact, ruin = ruin,
                    fireA = root.TransformPoint(new Vector3(-3.2f,.55f,1.3f)),
                    fireB = root.TransformPoint(new Vector3(9.1f,3.35f,-2.2f)) };
                props.Add(prop);
                intact.gameObject.SetActive(true); ruin.gameObject.SetActive(false);
            }
            initialized = true;
        }

        void IGroundImpactResponse.React(GroundImpactEvent impact) => React(impact);
        internal void React(GroundImpactEvent impact)
        {
            // Small detached sections may scar the ground but do not demolish a house.
            if (!initialized || impact.Strength < .75f || impact.CoreRadius <= 0f) return;
            float r2 = impact.CoreRadius * impact.CoreRadius;
            foreach (var prop in props)
            {
                if (prop.destroyed || !prop.root || !prop.intact || !prop.ruin) continue;
                Vector3 p = prop.root.InverseTransformPoint(impact.Position);
                p.y = BuildingBox.center.y;
                if ((BuildingBox.ClosestPoint(p)-p).sqrMagnitude > r2) continue;
                prop.destroyed = true;
                DestroyedCount++;
                prop.intact.gameObject.SetActive(false);
                prop.ruin.gameObject.SetActive(true);
                // A compact secondary puff at the ruin covers the model swap even
                // when the original impact was near the footprint rather than on it.
                if (fx != null) fx.EmitGroundCrash(prop.root.position,impact.Velocity,false,2.4f);
                prop.remaining = 20f;
                prop.smokeDebt = prop.fireDebt = 1f;
                burning.Add(prop);
            }
        }

        // The actual bomb and its nominal cross use the same intact, authored box.
        // No physics collider on the prop, so it remains outside mission damage.
        bool IBombReviewSurface.TryContact(Vector3 from,Vector3 to,out Vector3 point,out float fraction)
        {
            point = default; fraction = float.PositiveInfinity;
            foreach (var prop in props)
            {
                if (prop.destroyed || !prop.root) continue;
                Vector3 a = prop.root.InverseTransformPoint(from), b = prop.root.InverseTransformPoint(to);
                Vector3 d = b-a; float length = d.magnitude;
                if (length <= .00001f) continue;
                float t;
                if (BuildingBox.Contains(a)) t = 0f;
                else
                {
                    if (!BuildingBox.IntersectRay(new Ray(a,d/length),out float distance) || distance < 0f || distance > length) continue;
                    t = distance/length;
                }
                if (t >= fraction) continue;
                fraction = t; point = Vector3.Lerp(from,to,t);
            }
            return !float.IsPositiveInfinity(fraction);
        }
        bool IBombReviewSurface.TryHeight(float x,float z,out float y)
        {
            y = float.NegativeInfinity;
            foreach (var prop in props)
            {
                if (prop.destroyed || !prop.root) continue;
                Vector3 p = prop.root.InverseTransformPoint(new Vector3(x,0f,z));
                p.y = BuildingBox.center.y;
                if (!BuildingBox.Contains(p)) continue;
                p.y = BuildingBox.max.y;
                y = Mathf.Max(y,prop.root.TransformPoint(p).y);
            }
            return !float.IsNegativeInfinity(y);
        }

        internal void Tick(float dt)
        {
            if (dt <= 0f) return;
            for (int i=burning.Count-1;i>=0;i--)
            {
                Prop prop = burning[i];
                prop.remaining -= dt;
                if (prop.remaining <= 0f || !prop.root) { burning.RemoveAt(i); continue; }
                if (fx == null || !fx.HasCrashFx) continue;
                prop.smokeDebt = Mathf.Min(2f,prop.smokeDebt + dt*2.2f);
                prop.fireDebt = Mathf.Min(2f,prop.fireDebt + dt*5f);
                while (prop.smokeDebt >= 1f)
                {
                    prop.smokeDebt -= 1f;
                    fx.EmitGroundSmoke(prop.fireA); fx.EmitGroundSmoke(prop.fireB);
                }
                while (prop.fireDebt >= 1f)
                {
                    prop.fireDebt -= 1f;
                    fx.EmitGroundFlame(prop.fireA); fx.EmitGroundFlame(prop.fireB);
                }
            }
        }
        internal void ResetProps()
        {
            foreach (var prop in props)
            {
                prop.destroyed = false;
                prop.remaining = prop.smokeDebt = prop.fireDebt = 0f;
                if (prop.intact) prop.intact.gameObject.SetActive(true);
                if (prop.ruin) prop.ruin.gameObject.SetActive(false);
            }
            burning.Clear(); DestroyedCount = 0;
        }
    }
}
