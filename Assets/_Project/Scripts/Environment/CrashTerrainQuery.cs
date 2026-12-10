using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // One explicitly bound, scene-local height cache shared by falling bodies,
    // detached parts and settled wrecks. Never sample buildings as the floor.
    internal sealed class CrashTerrainQuery : IBombReviewSurface
    {
        private readonly GroundSurface ground;
        private readonly Collider collider;
        private readonly Vector4 rockArea;
        internal CrashTerrainQuery(Scene scene, MeshFilter mesh, Collider collider, Vector4 rockArea)
        {
            ground = new GroundSurface(scene, mesh);
            this.collider = collider;
            this.rockArea = rockArea;
        }
        // Production uses the mission-owned baked index, never a new mesh cache per Watcher.
        internal CrashTerrainQuery(Scene scene) : this(scene, null, null, default) { }
        internal float Height(Vector3 p, float fallback) => ground.HeightOr(p, fallback);
        internal bool IsRock(Vector3 p)
        {
            if (ground.TryGetBaked(out var surface))
                return surface.TrySample(p, out _, out _, out bool rock) && rock;
            return p.x >= rockArea.x && p.x <= rockArea.y &&
                p.z >= rockArea.z && p.z <= rockArea.w && ground.TrySample(p,out float y) && y > .08f;
        }

        internal Vector3 Normal(Vector3 p, float radius, float fallback)
        {
            float r = Mathf.Max(.25f,radius);
            float left = Height(p-Vector3.right*r,fallback), right = Height(p+Vector3.right*r,fallback);
            float back = Height(p-Vector3.forward*r,fallback), front = Height(p+Vector3.forward*r,fallback);
            return new Vector3(left-right,2f*r,back-front).normalized;
        }
        internal Quaternion Align(Vector3 p, Vector3 heading, float radius, float fallback)
        {
            Vector3 n = Normal(p,radius,fallback);
            heading.y = 0f;
            Vector3 tangent = Vector3.ProjectOnPlane(heading,n);
            if (tangent.sqrMagnitude < .0001f) tangent = Vector3.ProjectOnPlane(Vector3.forward,n);
            return Quaternion.LookRotation(tangent.normalized,n);
        }
        // Evaluate all corners, not just the lowest world-Y corner: the uphill
        // end can contact a slope first. Return signed clearance and support.
        internal float BoxClearance(Transform t, Vector3 position, Bounds bounds, float fallback, out Vector3 touch)
        {
            float gap = float.PositiveInfinity; touch = position;
            Vector3 e = bounds.extents;
            for (int i=0;i<8;i++)
            {
                Vector3 p = position + t.TransformVector(bounds.center + new Vector3(
                    (i&1)==0 ? -e.x:e.x,(i&2)==0 ? -e.y:e.y,(i&4)==0 ? -e.z:e.z));
                float d = p.y-Height(p,fallback);
                if (d < gap) { gap=d; touch=p; }
            }
            return gap;
        }
        public bool TryHeight(float x,float z,out float y) => ground.TrySample(new Vector3(x,0f,z),out y);
        public bool TryContact(Vector3 from,Vector3 to,out Vector3 point,out float fraction)
        {
            point=default; fraction=float.PositiveInfinity;
            if (ground.TryGetBaked(out var surface))
                return surface.TryContact(from, to, out point, out fraction);
            if (!collider) return false;
            Vector3 delta=to-from; float length=delta.magnitude;
            if (length <= .00001f) return false;
            var ray=new Ray(from,delta/length);
            if (!collider.bounds.Contains(from) && (!collider.bounds.IntersectRay(ray,out float entry) || entry>length)) return false;
            if (collider.Raycast(ray,out var hit,length)) { point=hit.point; fraction=hit.distance/length; return true; }
            if (TryHeight(to.x,to.z,out float y) && to.y<=y && from.y>=Height(from,0f))
            { point=new Vector3(to.x,y,to.z); fraction=1f; return true; }
            return false;
        }
    }

    // Preserve the existing roof-volume review alongside the terrain contact.
    internal sealed class CombinedBombReviewSurface : IBombReviewSurface
    {
        private readonly IBombReviewSurface roofs, terrain;
        internal CombinedBombReviewSurface(IBombReviewSurface roofs, IBombReviewSurface terrain)
        { this.roofs=roofs; this.terrain=terrain; }
        internal bool HasRoofAt(Vector3 p) => roofs != null && roofs.TryHeight(p.x,p.z,out float y) && y >= p.y-.1f;
        public bool TryHeight(float x,float z,out float y)
        {
            y=float.NegativeInfinity;
            if (terrain != null && terrain.TryHeight(x,z,out float a)) y=a;
            if (roofs != null && roofs.TryHeight(x,z,out float b)) y=Mathf.Max(y,b);
            return !float.IsNegativeInfinity(y);
        }
        public bool TryContact(Vector3 from,Vector3 to,out Vector3 point,out float fraction)
        {
            point=default; fraction=float.PositiveInfinity;
            if (terrain != null && terrain.TryContact(from,to,out var a,out float ta)) { point=a; fraction=ta; }
            if (roofs != null && roofs.TryContact(from,to,out var b,out float tb) && tb<fraction) { point=b; fraction=tb; }
            return !float.IsPositiveInfinity(fraction);
        }
    }
}
