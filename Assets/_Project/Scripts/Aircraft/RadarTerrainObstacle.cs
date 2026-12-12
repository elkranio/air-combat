using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

namespace AirCombat
{
    // Explicit opt-in for authored, stationary, closed rock meshes. Slice the
    // combined geometry (including material seams), not the renderer bounds.
    [DisallowMultipleComponent]
    public sealed class RadarTerrainObstacle : MonoBehaviour
    {
        internal static readonly List<RadarTerrainObstacle> Active = new List<RadarTerrainObstacle>();
        internal static int Revision { get; private set; }
        internal readonly List<Vector2> Edges = new List<Vector2>(); // pairs, world XZ
        internal readonly List<Vector2> Fill = new List<Vector2>(); // triangles, world XZ
        private readonly List<Vector3> triangles = new List<Vector3>();
        private float cachedHeight = float.NaN;
        private bool warned;
        private Bounds bounds;
        private readonly List<float> heights = new List<float>();
        private readonly List<SliceHit> crossings = new List<SliceHit>();
        private struct SliceHit : System.IComparable<SliceHit>
        {
            public int Edge;
            public float X;
            public int CompareTo(SliceHit other) => X.CompareTo(other.X);
        }

        internal bool ContainsHeight(float altitude) => triangles.Count != 0 &&
            altitude + .001f >= bounds.min.y && altitude + .001f < bounds.max.y;

        internal bool IsNear(Vector2 origin, float distance, float altitude)
        {
            if (!ContainsHeight(altitude)) return false;
            Vector3 min = bounds.min, max = bounds.max;
            float dx = Mathf.Max(0f, Mathf.Max(min.x - origin.x, origin.x - max.x));
            float dz = Mathf.Max(0f, Mathf.Max(min.z - origin.y, origin.y - max.z));
            return dx * dx + dz * dz <= distance * distance;
        }

        // Weapon sweeps use real three-dimensional rock faces, not the flight
        // slice. Reuse the world-space mesh cache; no new physics colliders or
        // per-shot mesh allocations. Only explicit rock and opted-in ground block.
        private static readonly ProfilerMarker ProjectileMarker = new ProfilerMarker("AirCombat.TerrainProjectile.Query");
        private static readonly List<float> InsideCrossings = new List<float>(32);
        private static readonly Vector3 InsideDirection = new Vector3(.81237f, .33179f, .47913f).normalized;

        internal static bool TryProjectileHit(UnityEngine.SceneManagement.Scene scene,
            Vector3 from, Vector3 to, out float fraction, out Vector3 point)
        {
            using (ProjectileMarker.Auto())
            {
                fraction = float.PositiveInfinity; point = default;
                Vector3 delta = to - from;
                float length = delta.magnitude;
                if (length <= .00001f) return false;
                var ray = new Ray(from, delta / length);
                float best = length;
                bool found = MissionGroundSurface.TryContact(scene, from, to, out _, out float groundAt);
                if (found) best = groundAt * length;
                foreach (var rock in Active)
                {
                    if (rock == null || rock.gameObject.scene != scene) continue;
                    bool startsInBounds = rock.bounds.Contains(from);
                    if (!startsInBounds && (!rock.bounds.IntersectRay(ray, out float entry) || entry > best)) continue;
                    if (startsInBounds && rock.ContainsProjectileOrigin(from))
                    {
                        fraction = 0f; point = from; return true;
                    }
                    for (int i = 0; i < rock.triangles.Count; i += 3)
                    {
                        if (!RayTriangle(ray, rock.triangles[i], rock.triangles[i+1], rock.triangles[i+2], out float t) || t > best) continue;
                        best = t; found = true;
                    }
                }
                if (!found) return false;
                fraction = Mathf.Clamp01(best / length);
                point = Vector3.LerpUnclamped(from, to, fraction);
                return true;
            }
        }

        // A muzzle can protrude into a rock even though the forgiving aircraft
        // hit radius has not touched it. Treat a shot born inside as blocked.
        // Use a separate oblique ray and deduplicate shared triangle edges.
        private bool ContainsProjectileOrigin(Vector3 origin)
        {
            var ray = new Ray(origin, InsideDirection);
            InsideCrossings.Clear();
            for (int i = 0; i < triangles.Count; i += 3)
                if (RayTriangle(ray, triangles[i], triangles[i+1], triangles[i+2], out float t))
                {
                    if (t <= .0001f) return true;
                    InsideCrossings.Add(t);
                }
            InsideCrossings.Sort();
            int count = 0;
            float last = float.NegativeInfinity;
            foreach (float t in InsideCrossings)
            {
                if (t - last <= .0005f) continue;
                last = t; count++;
            }
            return (count & 1) != 0;
        }

        // Two-sided Moller-Trumbore intersection; ray direction is normalized.
        private static bool RayTriangle(Ray ray, Vector3 a, Vector3 b, Vector3 c, out float distance)
        {
            distance = 0f;
            Vector3 ab = b - a, ac = c - a;
            Vector3 p = Vector3.Cross(ray.direction, ac);
            float det = Vector3.Dot(ab, p);
            if (Mathf.Abs(det) < 1e-6f) return false;
            float inv = 1f / det;
            Vector3 s = ray.origin - a;
            float u = Vector3.Dot(s, p) * inv;
            if (u < -1e-5f || u > 1.00001f) return false;
            Vector3 q = Vector3.Cross(s, ab);
            float v = Vector3.Dot(ray.direction, q) * inv;
            if (v < -1e-5f || u + v > 1.00001f) return false;
            float t = Vector3.Dot(ac, q) * inv;
            if (t < -.0001f) return false;
            distance = Mathf.Max(0f, t);
            return true;
        }

        private void OnEnable()
        {
            if (!ReadGeometry()) return;
            if (!Active.Contains(this)) { Active.Add(this); Revision++; }
        }

        // Shared by runtime registration and the explicit editor map baker.
        // Reading a mesh does not register it in the live obstacle list.
        internal bool ReadGeometry()
        {
            triangles.Clear();
            Edges.Clear(); Fill.Clear(); cachedHeight = float.NaN;
            warned = false;
            foreach (var filter in GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable)
                {
                    Debug.LogWarning("Terrain radar requires readable closed meshes.", this);
                    triangles.Clear(); return false;
                }
                var vertices = mesh.vertices;
                foreach (int index in mesh.triangles)
                    triangles.Add(filter.transform.TransformPoint(vertices[index]));
            }
            if (triangles.Count == 0) return false;
            bounds = new Bounds(triangles[0], Vector3.zero);
            foreach (var vertex in triangles) bounds.Encapsulate(vertex);
            return true;
        }

        private void OnDisable() { if (Active.Remove(this)) Revision++; }

#if UNITY_EDITOR
        // ALPINE_FREE01C: the explicit editor union bake has already read and
        // sliced this single obstacle. Preserve its exact raw flight contour.
        public Vector2[] CopyExactOutlineForAuthoring(float altitude)
        {
            if (Application.isPlaying || float.IsNaN(cachedHeight) ||
                Mathf.Abs(cachedHeight - altitude) >= .001f || Edges.Count == 0 || Fill.Count == 0)
                throw new System.InvalidOperationException("No valid editor-baked obstacle section.");
            return Edges.ToArray();
        }
#endif
        // Opt-in for the immutable single-mesh C sandbox. The authoring pass
        // bakes the raw outline from this actual mesh and the matching union
        // fill. Other obstacles and altitudes retain their existing slice path.
        internal bool PrimeExactSection(float altitude, Vector2[] edges, Vector2[] fill)
        {
            if (!Application.isPlaying || !Active.Contains(this) || !ContainsHeight(altitude) ||
                edges == null || edges.Length == 0 || edges.Length % 2 != 0 ||
                fill == null || fill.Length == 0 || fill.Length % 3 != 0) return false;
            Edges.Clear(); Edges.AddRange(edges); Fill.Clear(); Fill.AddRange(fill);
            cachedHeight = altitude; warned = false;
            return true;
        }

        internal void Slice(float altitude)
        {
            if (!float.IsNaN(cachedHeight) && Mathf.Abs(cachedHeight - altitude) < .001f) return;
            cachedHeight = altitude;
            Edges.Clear(); Fill.Clear();
            if (!ContainsHeight(altitude)) return;
            // Sample infinitesimally above the plane to resolve vertex-on-plane cases.
            float h = altitude + .001f;
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector2 a = default, b = default;
                int count = 0;
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = triangles[i + j], q = triangles[i + (j + 1) % 3];
                    if ((p.y > h) == (q.y > h)) continue;
                    // Canonical direction: shared triangle edges produce exactly
                    // the same float intersection even with reversed winding.
                    if (p.y > q.y) { Vector3 t = p; p = q; q = t; }
                    Vector3 hit = Vector3.LerpUnclamped(p, q, (h - p.y) / (q.y - p.y));
                    if (count++ == 0) a = new Vector2(hit.x, hit.z);
                    else b = new Vector2(hit.x, hit.z);
                }
                if (count == 2 && (a - b).sqrMagnitude > 1e-10f)
                { Edges.Add(a); Edges.Add(b); }
            }
            // Even-odd scan strips between each contour vertex. This handles
            // concave outlines and multiple loops without a convex hull or fan.
            heights.Clear();
            foreach (var p in Edges) heights.Add(p.y);
            heights.Sort();
            for (int i = 1; i < heights.Count; i++)
            {
                float lo = heights[i - 1], hi = heights[i];
                if (hi - lo < .0005f) continue;
                float mid = (lo + hi) * .5f;
                crossings.Clear();
                for (int e = 0; e < Edges.Count; e += 2)
                {
                    Vector2 a = Edges[e], b = Edges[e + 1];
                    if (mid > Mathf.Min(a.y, b.y) && mid < Mathf.Max(a.y, b.y))
                        crossings.Add(new SliceHit { Edge = e, X = At(e, mid) });
                }
                crossings.Sort();
                if (crossings.Count % 2 != 0)
                {
                    if (!warned) Debug.LogWarning("Terrain radar: open or inconsistent section; outline only.", this);
                    warned = true; Fill.Clear(); return;
                }
                for (int j = 0; j < crossings.Count; j += 2)
                {
                    int l = crossings[j].Edge, r = crossings[j + 1].Edge;
                    Vector2 a = new Vector2(At(l, lo), lo), b = new Vector2(At(r, lo), lo);
                    Vector2 c = new Vector2(At(r, hi), hi), d = new Vector2(At(l, hi), hi);
                    Fill.Add(a); Fill.Add(b); Fill.Add(c);
                    Fill.Add(a); Fill.Add(c); Fill.Add(d);
                }
            }
        }

        private float At(int edge, float z)
        {
            Vector2 a = Edges[edge], b = Edges[edge + 1];
            return Mathf.LerpUnclamped(a.x, b.x, (z - a.y) / (b.y - a.y));
        }
    }

    // Render the filled section and its actual boundary under the radar grid,
    // threat rings and contact glyphs. Clip all geometry to the circular display.
    internal static class TerrainRadarOverlay
    {
        private const int Sides = 48;
        private static readonly ProfilerMarker DrawMarker = new ProfilerMarker("AirCombat.TerrainRadar.Draw");
        private static readonly Vector2[] Normals = MakeNormals();
        private static readonly float ClipScale = Mathf.Cos(Mathf.PI / Sides);
        private static readonly List<Vector2> BufferA = new List<Vector2>(64);
        private static readonly List<Vector2> BufferB = new List<Vector2>(64);

#if UNITY_EDITOR
        private static readonly ProfilerMarker IndexBuildMarker = new ProfilerMarker("AirCombat.TerrainRadar.IndexBuild");
        private static readonly ProfilerMarker SelectMarker = new ProfilerMarker("AirCombat.TerrainRadar.Select");
        private static readonly ProfilerMarker FillMarker = new ProfilerMarker("AirCombat.TerrainRadar.Fill");
        private static readonly ProfilerMarker OutlineMarker = new ProfilerMarker("AirCombat.TerrainRadar.Outline");
        private static SectionIndex fillIndex, edgeIndex;
        private static int indexedGeneration;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetIndex()
        {
            fillIndex = null; edgeIndex = null; indexedGeneration = -1;
        }

        private static void EnsureIndex()
        {
            if (fillIndex != null && edgeIndex != null && indexedGeneration == TerrainSectionUnion.CacheGeneration) return;
            using (IndexBuildMarker.Auto())
            {
                fillIndex = new SectionIndex(TerrainSectionUnion.Fill, 3);
                edgeIndex = new SectionIndex(TerrainSectionUnion.Edges, 2);
                indexedGeneration = TerrainSectionUnion.CacheGeneration;
            }
        }

        // Contiguous-range bounding volume hierarchy: preserve original primitive
        // order and exploit the baked union's scanline ordering. No spatial grid
        // quantization, duplicate primitives, per-frame sorting or geometry changes.
        private sealed class SectionIndex
        {
            private struct Bounds2
            {
                public float x0, y0, x1, y1;
                public static Bounds2 At(Vector2 p) => new Bounds2 { x0=p.x, y0=p.y, x1=p.x, y1=p.y };
                public void Include(Bounds2 b)
                {
                    x0=Mathf.Min(x0,b.x0); y0=Mathf.Min(y0,b.y0);
                    x1=Mathf.Max(x1,b.x1); y1=Mathf.Max(y1,b.y1);
                }
                public bool Overlaps(Bounds2 b) => x0<=b.x1 && x1>=b.x0 && y0<=b.y1 && y1>=b.y0;
                public bool Within(Bounds2 b) => x0>=b.x0 && x1<=b.x1 && y0>=b.y0 && y1<=b.y1;
            }
            private struct Node
            {
                public Bounds2 bounds;
                public int start, count, left, right;
            }
            private readonly Bounds2[] primitives;
            private readonly List<Node> nodes;
            private readonly List<int> results;
            private readonly int stride;
            public SectionIndex(List<Vector2> points, int stride)
            {
                this.stride=stride;
                int count=points.Count/stride;
                primitives=new Bounds2[count]; results=new List<int>(count);
                nodes=new List<Node>(Mathf.Max(1, count/4));
                for(int i=0;i<count;i++)
                {
                    int start=i*stride; var bounds=Bounds2.At(points[start]);
                    for(int j=1;j<stride;j++) bounds.Include(Bounds2.At(points[start+j]));
                    primitives[i]=bounds;
                }
                if(count>0) Build(0,count);
            }
            private int Build(int start,int count)
            {
                int slot=nodes.Count; nodes.Add(default);
                var node=new Node { start=start, count=count, left=-1, right=-1, bounds=primitives[start] };
                if(count<=16)
                {
                    for(int i=start+1;i<start+count;i++) node.bounds.Include(primitives[i]);
                }
                else
                {
                    int half=count/2; node.left=Build(start,half); node.right=Build(start+half,count-half);
                    node.bounds=nodes[node.left].bounds; node.bounds.Include(nodes[node.right].bounds);
                }
                nodes[slot]=node; return slot;
            }
            public List<int> Query(Vector2 origin,float range)
            {
                results.Clear();
                // Pad against floating-point rounding in the original relative
                // world-square reject. It remains authoritative in DrawSection.
                float pad=range+.02f;
                var query=new Bounds2 { x0=origin.x-pad,y0=origin.y-pad,x1=origin.x+pad,y1=origin.y+pad };
                if(nodes.Count>0) Visit(0,query);
                return results;
            }
            private void Visit(int slot,Bounds2 query)
            {
                var node=nodes[slot];
                if(!node.bounds.Overlaps(query)) return;
                if(node.bounds.Within(query))
                {
                    for(int i=node.start;i<node.start+node.count;i++) results.Add(i*stride);
                }
                else if(node.left<0)
                {
                    for(int i=node.start;i<node.start+node.count;i++)
                        if(primitives[i].Overlaps(query)) results.Add(i*stride);
                }
                else { Visit(node.left,query); Visit(node.right,query); }
            }
        }

        private static bool VerifyOutput(AircraftRadar sensor,Vector2 center,float radius,Vector2 right,Vector2 up,float opacity)
        {
            // Explicit one-frame diagnostic only; exclude this frame from performance captures.
            using(var baseline=new VertexHelper())
            using(var candidate=new VertexHelper())
            {
                DrawCore(baseline,sensor,center,radius,right,up,opacity,false);
                DrawCore(candidate,sensor,center,radius,right,up,opacity,true);
                var a=new List<UIVertex>(); var b=new List<UIVertex>();
                baseline.GetUIVertexStream(a); candidate.GetUIVertexStream(b);
                bool same=baseline.currentVertCount==candidate.currentVertCount &&
                    baseline.currentIndexCount==candidate.currentIndexCount && a.Count==b.Count;
                int mismatch=-1;
                for(int i=0;same&&i<a.Count;i++)
                    if(!a[i].position.Equals(b[i].position)||!a[i].color.Equals(b[i].color)||!a[i].uv0.Equals(b[i].uv0))
                    { same=false; mismatch=i; }
                string report=$"ALPINE_RADAR_PERF02 geometry parity: {(same?"PASS":"FAIL")} | baseline {baseline.currentVertCount}/{baseline.currentIndexCount}, optimized {candidate.currentVertCount}/{candidate.currentIndexCount} vertices/indices; stream mismatch {mismatch}";
                if(same) Debug.Log(report); else Debug.LogError(report+"; returning to baseline.");
                return same;
            }
        }
#endif

        internal static void Draw(VertexHelper mesh, AircraftRadar sensor, Vector2 center,
            float radius, Vector2 right, Vector2 up, float opacity)
        {
            using (DrawMarker.Auto())
            {
                bool optimized=false;
#if UNITY_EDITOR
                if (AlpineRadarPerf02.IsStudy(sensor.gameObject.scene) &&
                    TerrainSectionUnion.TryGet(sensor.gameObject.scene,sensor.transform.position.y))
                {
                    if(AlpineRadarPerf02.VerifyPending)
                        AlpineRadarPerf02.CompleteVerification(VerifyOutput(sensor,center,radius,right,up,opacity));
                    optimized=AlpineRadarPerf02.Optimized;
                }
#endif
                DrawCore(mesh, sensor, center, radius, right, up, opacity, optimized);
            }
        }

        private static void DrawCore(VertexHelper mesh, AircraftRadar sensor, Vector2 center,
            float radius, Vector2 right, Vector2 up, float opacity, bool optimized)
        {
            if (RadarTerrainObstacle.Active.Count == 0 || radius < 3f) return;
            Vector3 origin = sensor.transform.position;
            Vector2 originXZ = new Vector2(origin.x, origin.z);
            float scale = radius / sensor.Range;
            float clipRadius = radius - 1.5f;
            Color32 fill = new Color(.66f, .61f, .54f, .70f * opacity);
            Color32 edge = new Color(.86f, .81f, .72f, .92f * opacity);
            if (TerrainSectionUnion.TryGet(sensor.gameObject.scene, origin.y))
            {
#if UNITY_EDITOR
                if (optimized)
                {
                    EnsureIndex();
                    List<int> fillCandidates, edgeCandidates;
                    using (SelectMarker.Auto())
                    {
                        fillCandidates=fillIndex.Query(originXZ,sensor.Range);
                        edgeCandidates=edgeIndex.Query(originXZ,sensor.Range);
                    }
                    DrawSection(TerrainSectionUnion.Fill,TerrainSectionUnion.Edges,fillCandidates,edgeCandidates,true);
                }
                else
#endif
                    DrawSection(TerrainSectionUnion.Fill, TerrainSectionUnion.Edges);
            }
            else
            {
                foreach (var obstacle in RadarTerrainObstacle.Active)
                {
                    if (obstacle == null || obstacle.gameObject.scene != sensor.gameObject.scene ||
                        !obstacle.IsNear(originXZ, sensor.Range, origin.y)) continue;
                    obstacle.Slice(origin.y);
                    DrawSection(obstacle.Fill, obstacle.Edges);
                }
            }

            void DrawSection(List<Vector2> points, List<Vector2> edges,
                List<int> fillCandidates=null, List<int> edgeCandidates=null, bool fastClip=false)
            {
                int fills=fillCandidates==null?points.Count/3:fillCandidates.Count;
#if UNITY_EDITOR
                using (FillMarker.Auto())
#endif
                for (int j=0;j<fills;j++)
                {
                    int i=fillCandidates==null?j*3:fillCandidates[j];
                    Vector2 a = points[i] - originXZ, b = points[i+1] - originXZ, c = points[i+2] - originXZ;
                    if (SameOutside(a.x,b.x,c.x,c.x,sensor.Range) || SameOutside(a.y,b.y,c.y,c.y,sensor.Range)) continue;
                    DrawPolygon(mesh, center, clipRadius, fill, Project(points[i]), Project(points[i+1]), Project(points[i+2]), default, false, fastClip);
                }
                points = edges;
                int outlines=edgeCandidates==null?points.Count/2:edgeCandidates.Count;
#if UNITY_EDITOR
                using (OutlineMarker.Auto())
#endif
                for (int j=0;j<outlines;j++)
                {
                    int i=edgeCandidates==null?j*2:edgeCandidates[j];
                    Vector2 wa = points[i] - originXZ, wb = points[i+1] - originXZ;
                    if (SameOutside(wa.x,wb.x,wb.x,wb.x,sensor.Range) || SameOutside(wa.y,wb.y,wb.y,wb.y,sensor.Range)) continue;
                    Vector2 a = Project(points[i]), b = Project(points[i+1]);
                    Vector2 delta = b - a;
                    if (delta.sqrMagnitude < 1e-8f) continue;
                    Vector2 n = new Vector2(-delta.y, delta.x).normalized * .6f;
                    DrawPolygon(mesh, center, clipRadius, edge, a-n, b-n, b+n, a+n, true, fastClip);
                }
            }
            Vector2 Project(Vector2 p)
            {
                Vector2 d = p - originXZ;
                return new Vector2(Vector2.Dot(d, right), Vector2.Dot(d, up)) * scale;
            }
        }

        private static Vector2[] MakeNormals()
        {
            var result = new Vector2[Sides];
            for (int i = 0; i < Sides; i++)
            {
                float angle = (i + .5f) * 2f * Mathf.PI / Sides;
                result[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            return result;
        }

        private static void DrawPolygon(VertexHelper mesh, Vector2 center, float radius, Color32 tint,
            Vector2 a, Vector2 b, Vector2 c, Vector2 d, bool quad, bool fastClip)
        {
            // Fast reject against the enclosing square, then convex disc clipping.
            if (SameOutside(a.x,b.x,c.x,quad?d.x:c.x,radius) ||
                SameOutside(a.y,b.y,c.y,quad?d.y:c.y,radius)) return;
            float limit = radius * ClipScale;
            float limitSq = limit * limit;
            // Most visible triangles and edge quads are entirely inside the
            // inscribed circle. Don't run 48 clip planes on those primitives.
            if (a.sqrMagnitude <= limitSq && b.sqrMagnitude <= limitSq &&
                c.sqrMagnitude <= limitSq && (!quad || d.sqrMagnitude <= limitSq))
            {
                int index = mesh.currentVertCount;
                mesh.AddVert(center + a, tint, Vector2.zero);
                mesh.AddVert(center + b, tint, Vector2.zero);
                mesh.AddVert(center + c, tint, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                if (quad)
                {
                    mesh.AddVert(center + d, tint, Vector2.zero);
                    mesh.AddTriangle(index, index + 2, index + 3);
                }
                return;
            }
            // Clip planes wholly containing the original convex polygon cannot
            // change it; earlier clips only remove points. Keep a conservative
            // margin for floating-point interpolation near the actual boundary.
            ulong activePlanes=ulong.MaxValue;
#if UNITY_EDITOR
            if(fastClip)
            {
                activePlanes=0;
                const float margin=.002f;
                for(int i=0;i<Normals.Length;i++)
                {
                    var n=Normals[i];
                    float da=limit-Vector2.Dot(a,n), db=limit-Vector2.Dot(b,n),
                        dc=limit-Vector2.Dot(c,n), dd=quad?limit-Vector2.Dot(d,n):dc;
                    if(da < -margin && db < -margin && dc < -margin && dd < -margin) return;
                    if(da <= margin || db <= margin || dc <= margin || dd <= margin) activePlanes|=1UL<<i;
                }
            }
#endif
            var input = BufferA; var output = BufferB;
            input.Clear(); input.Add(a); input.Add(b); input.Add(c); if (quad) input.Add(d);
            for(int plane=0;plane<Normals.Length;plane++)
            {
                if((activePlanes&(1UL<<plane))==0) continue;
                var normal=Normals[plane];
                output.Clear();
                Vector2 prev = input[input.Count - 1];
                float pd = limit - Vector2.Dot(prev, normal);
                foreach (var p in input)
                {
                    float dist = limit - Vector2.Dot(p, normal);
                    if ((dist >= 0f) != (pd >= 0f))
                        output.Add(Vector2.LerpUnclamped(prev, p, pd / (pd - dist)));
                    if (dist >= 0f) output.Add(p);
                    prev = p; pd = dist;
                }
                if (output.Count < 3) return;
                var swap = input; input = output; output = swap;
            }
            int first = mesh.currentVertCount;
            foreach (var p in input)
                mesh.AddVert(center + p, tint, Vector2.zero);
            for (int i = 1; i + 1 < input.Count; i++)
                mesh.AddTriangle(first, first+i, first+i+1);
        }

        private static bool SameOutside(float a, float b, float c, float d, float r) =>
            (a > r && b > r && c > r && d > r) || (a < -r && b < -r && c < -r && d < -r);
    }

#if UNITY_EDITOR
    // F-only review switch. No saved scene, mesh, radar data or build changes.
    public static class AlpineRadarPerf02
    {
        internal static bool Optimized { get; private set; } = true;
        internal static bool VerifyPending { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Optimized=true; VerifyPending=false; }
        internal static bool IsStudy(UnityEngine.SceneManagement.Scene scene) => Application.isPlaying && scene.path==AlpineFree01FReview.ScenePath;
        private static void RequireStudy()
        {
            if(!IsStudy(UnityEngine.SceneManagement.SceneManager.GetActiveScene()))
                throw new System.InvalidOperationException("ALPINE_RADAR_PERF02 requires saved F in Play Mode");
        }
        public static void SetOptimized(bool value)
        {
            RequireStudy(); Optimized=value;
            Debug.Log("ALPINE_RADAR_PERF02: "+(value?"optimized":"baseline"));
        }
        public static void VerifyNextDraw() { RequireStudy(); VerifyPending=true; }
        internal static void CompleteVerification(bool passed)
        { VerifyPending=false; if(!passed) Optimized=false; }
        [UnityEditor.MenuItem("Air Combat/Diagnostics/ALPINE_RADAR_PERF02 Toggle algorithm")]
        private static void Toggle() => SetOptimized(!Optimized);
        [UnityEditor.MenuItem("Air Combat/Diagnostics/ALPINE_RADAR_PERF02 Verify current radar")]
        private static void VerifyMenu() => VerifyNextDraw();
        [UnityEditor.MenuItem("Air Combat/Diagnostics/ALPINE_RADAR_PERF02 Toggle algorithm",true)]
        [UnityEditor.MenuItem("Air Combat/Diagnostics/ALPINE_RADAR_PERF02 Verify current radar",true)]
        private static bool CanUse() => IsStudy(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
#endif
}
