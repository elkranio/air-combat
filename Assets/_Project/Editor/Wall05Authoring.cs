using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Visual-only upper envelope; the accepted WALL04 closed solids retain gameplay ownership.
    public static class Wall05Authoring
    {
        private const string Source = "Assets/_Project/Scenes/Sandboxes/Wall04SeamSandbox.unity";
        private const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall05PlateauSandbox.unity";
        private const string Parent = "Assets/_Project/Art/Environment";
        private const string Folder = "Wall05Plateau";
        private const string Art = Parent + "/" + Folder;
        private const float FlightY = 78f;

        private sealed class Body
        {
            public MeshFilter Filter;
            public Vector3[] Points;
            public int[] Triangles;
            public float Peak;
            public Body(MeshFilter f, Transform root)
            {
                Filter = f;
                var m = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Points = f.sharedMesh.vertices.Select(p => m.MultiplyPoint3x4(p)).ToArray();
                Triangles = f.sharedMesh.triangles;
                Peak = Points.Max(p => p.y);
            }
        }
        private struct Segment
        {
            public Vector2 A, B;
            public Segment(Vector2 a, Vector2 b) { A = a; B = b; }
        }
        private struct Station
        {
            public float X, South, North;
            public Station(float x, float s, float n) { X = x; South = s; North = n; }
        }
        private static List<Segment> Slice(Body[] bodies, float y)
        {
            var result = new List<Segment>();
            foreach (var b in bodies)
            {
                var p = b.Points; var t = b.Triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector2 a = default, c = default; int count = 0;
                    for (int j = 0; j < 3; j++)
                    {
                        Vector3 u = p[t[i+j]], v = p[t[i+(j+1)%3]];
                        if ((u.y > y) == (v.y > y)) continue;
                        if (u.y > v.y) { var swap = u; u = v; v = swap; }
                        Vector3 q = Vector3.LerpUnclamped(u, v, (y-u.y)/(v.y-u.y));
                        if (count++ == 0) a = new Vector2(q.x,q.z); else c = new Vector2(q.x,q.z);
                    }
                    if (count == 2 && (a-c).sqrMagnitude > 1e-10f) result.Add(new Segment(a,c));
                }
            }
            return result;
        }
        private static bool Envelope(List<Segment> edges, float x, out Station station)
        {
            float south = float.PositiveInfinity, north = float.NegativeInfinity;
            foreach (var e in edges)
            {
                if ((e.A.x > x) == (e.B.x > x)) continue;
                float z = Mathf.LerpUnclamped(e.A.y,e.B.y,(x-e.A.x)/(e.B.x-e.A.x));
                south = Mathf.Min(south,z); north = Mathf.Max(north,z);
            }
            station = new Station(x,south,north);
            return north-south > .10f;
        }
        // Sample actual section rather than a bounding box. Keep the rounded ends,
        // but remove little outline zigzags that don't matter from the game camera.
        private static List<Station> Outline(Body[] bodies,float y)
        {
            var edges = Slice(bodies,y+.001f);
            if (edges.Count == 0) throw new InvalidOperationException("WALL05: empty upper section.");
            float min = edges.Min(e => Mathf.Min(e.A.x,e.B.x));
            float max = edges.Max(e => Mathf.Max(e.A.x,e.B.x));
            float start = min+.18f, end = max-.18f;
            int steps = Mathf.CeilToInt((end-start)/4f);
            var dense = new List<Station>();
            for (int i=0;i<=steps;i++)
            {
                float x=Mathf.Lerp(start,end,i/(float)steps);
                if (!Envelope(edges,x,out var station))
                    throw new InvalidOperationException($"WALL05: disconnected crest at X{x:F1}, Y{y:F2}.");
                dense.Add(station);
            }
            var keep = new SortedSet<int>{0,dense.Count-1};
            // Fixed broad relief landmarks also become mesh stations.
            foreach(float t in new[]{.16f,.34f,.52f,.70f,.86f})
                keep.Add(Mathf.RoundToInt((dense.Count-1)*t));
            void Refine(int a,int b)
            {
                if(b-a<2)return;
                float worst=0;int index=-1;
                for(int i=a+1;i<b;i++)
                {
                    float t=(dense[i].X-dense[a].X)/(dense[b].X-dense[a].X);
                    float error=Mathf.Max(Mathf.Abs(dense[i].South-Mathf.Lerp(dense[a].South,dense[b].South,t)),
                        Mathf.Abs(dense[i].North-Mathf.Lerp(dense[a].North,dense[b].North,t)));
                    if(error>worst){worst=error;index=i;}
                }
                if(worst>.8f || dense[b].X-dense[a].X>32f)
                {
                    if(index<0)index=(a+b)/2;
                    keep.Add(index);Refine(a,index);Refine(index,b);
                }
            }
            var fixedIndices=keep.ToArray();
            for(int i=1;i<fixedIndices.Length;i++)Refine(fixedIndices[i-1],fixedIndices[i]);
            return keep.Select(i=>dense[i]).ToList();
        }
        private static float Relief(float u)
        {
            // Three broad changes in elevation, no per-chunk crowns or random noise.
            float[] x={0,.16f,.34f,.52f,.70f,.86f,1};
            float[] h={.4f,7f,11f,8f,12f,7f,.4f};
            for(int i=1;i<x.Length;i++)if(u<=x[i])return Mathf.Lerp(h[i-1],h[i],(u-x[i-1])/(x[i]-x[i-1]));
            return h[h.Length-1];
        }
        private static Mesh MakeCrown(List<Station> rows,float cut)
        {
            const int bands=5;
            var p=new List<Vector3>();var indices=new List<int>();
            float first=rows[0].X,last=rows[rows.Count-1].X;
            for(int i=0;i<rows.Count;i++)
            {
                var r=rows[i];float u=(r.X-first)/(last-first),w=r.North-r.South;
                // A short sloped shoulder into two broad, slightly unequal planes.
                // The outermost edge follows the existing rock section, not the chunk grid.
                float inset=Mathf.Min(10f,w*.24f), height=Relief(u);
                float[] z={r.South-.35f,r.South+inset,Mathf.Lerp(r.South,r.North,.48f),r.North-inset,r.North+.35f};
                float[] h={1.35f,1.35f+height*.68f,1.35f+height,1.35f+height*.78f,1.35f};
                for(int j=0;j<bands;j++)p.Add(new Vector3(r.X,cut+h[j],z[j]));
                for(int j=0;j<bands;j++)p.Add(new Vector3(r.X,cut-2f,z[j]));
            }
            int Id(int row,int col,bool bottom)=>row*bands*2+(bottom?bands:0)+col;
            void Quad(int a,int b,int c,int d){indices.Add(a);indices.Add(b);indices.Add(c);indices.Add(a);indices.Add(c);indices.Add(d);}
            int end=rows.Count-1;
            for(int i=0;i<end;i++)
            {
                for(int j=0;j<bands-1;j++)
                {
                    Quad(Id(i,j,false),Id(i,j+1,false),Id(i+1,j+1,false),Id(i+1,j,false));
                    Quad(Id(i,j,true),Id(i+1,j,true),Id(i+1,j+1,true),Id(i,j+1,true));
                }
                Quad(Id(i,0,true),Id(i,0,false),Id(i+1,0,false),Id(i+1,0,true));
                Quad(Id(i,bands-1,true),Id(i+1,bands-1,true),Id(i+1,bands-1,false),Id(i,bands-1,false));
            }
            for(int j=0;j<bands-1;j++)
            {
                Quad(Id(0,j,true),Id(0,j+1,true),Id(0,j+1,false),Id(0,j,false));
                Quad(Id(end,j,true),Id(end,j,false),Id(end,j+1,false),Id(end,j+1,true));
            }
            var edgeCounts=new Dictionary<(int,int),(int Count,int Balance)>();double volume=0;
            for(int i=0;i<indices.Count;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                if(Vector3.Cross(p[b]-p[a],p[c]-p[a]).sqrMagnitude<1e-10f)
                    throw new InvalidOperationException("WALL05: degenerate crown face.");
                volume+=Vector3.Dot(p[a]-p[0],Vector3.Cross(p[b]-p[0],p[c]-p[0]))/6.0;
                for(int j=0;j<3;j++)
                {
                    int u=indices[i+j],v=indices[i+(j+1)%3];var key=u<v?(u,v):(v,u);
                    edgeCounts.TryGetValue(key,out var e);edgeCounts[key]=(e.Count+1,e.Balance+(u<v?1:-1));
                }
            }
            if(volume<=1||edgeCounts.Values.Any(e=>e.Count!=2||e.Balance!=0))
                throw new InvalidOperationException($"WALL05: crown is not a closed oriented solid (volume {volume:F1}).");
            var verts=indices.Select(i=>p[i]).ToArray();
            var mesh=new Mesh{name="WALL05_Continuous_Crown"};mesh.vertices=verts;
            mesh.uv=verts.Select(v=>new Vector2(v.x*.01f,v.z*.01f)).ToArray();
            mesh.triangles=Enumerable.Range(0,verts.Length).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
        private sealed class Trim
        {
            public MeshFilter Filter;
            public Mesh Mesh;
            public int ZeroArea;
        }
        private struct VisualCorner
        {
            public Vector3 Position;
            public Vector2 Uv;
            public Color Color;
            public VisualCorner(Vector3 position,Vector2 uv,Color color)
            {Position=position;Uv=uv;Color=color;}
        }
        // Presentation geometry, deliberately separate from the closed bodies
        // used by flight collision/radar. No polygon cap and no spatial weld.
        // Split each crossing triangle before compressing its upper half. This
        // retains the actual lower triangle planes, even for long wall facets.
        private static Trim TrimUpperVisual(Body b,float level,string name)
        {
            var source=b.Filter.sharedMesh;
            var uv=source.uv;var color=source.colors;
            bool hasUv=uv.Length==b.Points.Length,hasColor=color.Length==b.Points.Length;
            float ratio=.85f/(b.Peak-level);
            if(ratio>=1f)return null;
            var vertices=new List<Vector3>();var uvs=new List<Vector2>();var colors=new List<Color>();
            var indices=Enumerable.Range(0,source.subMeshCount).Select(_=>new List<int>()).ToArray();
            int zeroArea=0;
            VisualCorner Corner(int id)=>new VisualCorner(b.Points[id],hasUv?uv[id]:Vector2.zero,hasColor?color[id]:Color.white);
            VisualCorner Intersect(VisualCorner a,VisualCorner c)
            {
                // Canonical low-to-high direction gives shared edges the same
                // position even when original flat triangles have separate indices.
                if(a.Position.y>c.Position.y){var temp=a;a=c;c=temp;}
                float t=(level-a.Position.y)/(c.Position.y-a.Position.y);
                Vector3 p=Vector3.LerpUnclamped(a.Position,c.Position,t);p.y=level;
                return new VisualCorner(p,Vector2.LerpUnclamped(a.Uv,c.Uv,t),Color.LerpUnclamped(a.Color,c.Color,t));
            }
            VisualCorner Map(VisualCorner c)
            {
                var p=c.Position;
                if(p.y>level)p.y=level+(p.y-level)*ratio;
                c.Position=p;return c;
            }
            void Emit(VisualCorner a,VisualCorner c,VisualCorner d,int slot)
            {
                a=Map(a);c=Map(c);d=Map(d);
                Vector3 cross=Vector3.Cross(c.Position-a.Position,d.Position-a.Position);
                if(float.IsNaN(cross.sqrMagnitude)||float.IsInfinity(cross.sqrMagnitude))
                    throw new InvalidOperationException("WALL05B: non-finite visual triangle.");
                // Exactly zero-area fragments have no visual surface. Do not
                // reject a whole render mesh for a sub-pixel upper sliver.
                if(cross.sqrMagnitude==0f){zeroArea++;return;}
                foreach(var v in new[]{a,c,d})
                {
                    indices[slot].Add(vertices.Count);vertices.Add(v.Position);
                    if(hasUv)uvs.Add(v.Uv);if(hasColor)colors.Add(v.Color);
                }
            }
            for(int slot=0;slot<source.subMeshCount;slot++)
            {
                var tris=source.GetTriangles(slot);
                for(int i=0;i<tris.Length;i+=3)
                {
                    var face=new[]{Corner(tris[i]),Corner(tris[i+1]),Corner(tris[i+2])};
                    int above=face.Count(c=>c.Position.y>level);
                    if(above==0||above==3){Emit(face[0],face[1],face[2],slot);continue;}
                    foreach(bool upper in new[]{false,true})
                    {
                        var polygon=new List<VisualCorner>(4);
                        for(int j=0;j<3;j++)
                        {
                            var a=face[j];var c=face[(j+1)%3];
                            bool ai=(a.Position.y>level)==upper,ci=(c.Position.y>level)==upper;
                            if(ai)polygon.Add(a);
                            if(ai!=ci)polygon.Add(Intersect(a,c));
                        }
                        for(int j=1;j+1<polygon.Count;j++)Emit(polygon[0],polygon[j],polygon[j+1],slot);
                    }
                }
            }
            if(vertices.Count<12||vertices.Max(v=>v.y)>level+.86f)
                throw new InvalidOperationException("WALL05B: visual compression bounds guard: "+source.name);
            var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
            mesh.SetVertices(vertices);
            if(hasUv)mesh.SetUVs(0,uvs);if(hasColor)mesh.SetColors(colors);
            mesh.subMeshCount=indices.Length;
            for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i,false);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return new Trim{Filter=b.Filter,Mesh=mesh,ZeroArea=zeroArea};
        }
        private static void InstallVisual(Trim trim,Transform group)
        {
            var original=trim.Filter.GetComponent<MeshRenderer>();
            if(!original||!original.enabled)throw new InvalidOperationException("WALL05B: source renderer unavailable.");
            var go=new GameObject(trim.Mesh.name);go.transform.SetParent(group,false);go.layer=original.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh=trim.Mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=original.sharedMaterials;
            renderer.shadowCastingMode=original.shadowCastingMode;renderer.receiveShadows=original.receiveShadows;
            renderer.lightProbeUsage=original.lightProbeUsage;renderer.reflectionProbeUsage=original.reflectionProbeUsage;
            renderer.motionVectorGenerationMode=original.motionVectorGenerationMode;
            renderer.renderingLayerMask=original.renderingLayerMask;
            renderer.allowOcclusionWhenDynamic=original.allowOcclusionWhenDynamic;
            renderer.sortingLayerID=original.sortingLayerID;renderer.sortingOrder=original.sortingOrder;
            // Do not disable the GameObject or its filter: its original closed
            // mesh must remain available to RadarTerrainObstacle.ReadGeometry.
            original.enabled=false;EditorUtility.SetDirty(original);
        }
        [MenuItem("Air Combat/Authoring/Rocks/WALL05 - Continuous crest and plateau")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||
                SceneManager.sceneCount!=1||!initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL05: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)){EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source))throw new InvalidOperationException("WALL05: install and bake WALL04 first.");
            if(File.Exists(Destination)||File.Exists(Destination+".meta")||Directory.Exists(Art))
                throw new InvalidOperationException("WALL05: partial output exists; inspect first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;Scene scene=default;
            var trims=new List<Trim>();Mesh crown=null;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL05: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var massif=roots.Single(r=>r.name.StartsWith("WALL04 - Local seam infill",StringComparison.Ordinal));
                var root=massif.transform;
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var front=root.Cast<Transform>().Single(t=>t.name=="01 Front cliff / south");
                var snapshot=massif.GetComponent<WallRadarSnapshot>();
                if(!snapshot||Vector3.Angle(root.up,Vector3.up)>.01f||Mathf.Abs(root.position.y)>.01f||
                    (root.lossyScale-Vector3.one).sqrMagnitude>1e-6f)
                    throw new InvalidOperationException("WALL05: expected baked WALL04 and unscaled upright massif at Y0.");
                var rocks=massif.GetComponentsInChildren<RadarTerrainObstacle>();
                var filters=rocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>()).ToArray();
                if(rocks.Length<26||rocks.Length>33||filters.Length!=rocks.Length||filters.Distinct().Count()!=filters.Length||
                    filters.Any(f=>!f.sharedMesh||!f.sharedMesh.isReadable||!EditorUtility.IsPersistent(f.sharedMesh)||!f.GetComponent<MeshRenderer>()))
                    throw new InvalidOperationException("WALL05: unexpected source bodies.");
                var bodies=filters.Select(f=>new Body(f,root)).ToArray();
                var frontBodies=bodies.Where(b=>b.Filter.transform.IsChildOf(front)).ToArray();
                if(frontBodies.Length!=9)throw new InvalidOperationException("WALL05: expected nine front chunks.");
                float target=Mathf.Clamp(frontBodies.Min(b=>b.Peak)-7f,95f,101f);
                float cut=0;List<Station> outline=null;string failure="";
                // First find a continuous actual upper envelope. Only then make
                // render copies, so no failed closed-shell operation can block it.
                foreach(float offset in new[]{0f,-.41f,.37f,-.89f,.83f,-1.47f,1.31f,-2.17f,-3.11f,-4f,-5f,-6f})
                {
                    float level=target+offset;if(level<95f||level>104f)continue;
                    try{outline=Outline(bodies,level);crown=MakeCrown(outline,level);cut=level;break;}
                    catch(InvalidOperationException e){failure=$"Y{level:F2}: {e.Message}";Debug.LogWarning("WALL05B crown candidate rejected: "+failure);}
                }
                if(!crown)throw new InvalidOperationException("WALL05B: no continuous upper envelope. "+failure);
                foreach(var b in bodies)
                {
                    if(b.Peak<=cut+.85f)continue;
                    var trim=TrimUpperVisual(b,cut,$"WALL05_Visual_{Array.IndexOf(bodies,b)+1:00}");
                    if(trim!=null)trims.Add(trim);
                }
                if(trims.Count==0)throw new InvalidOperationException("WALL05B: no upper surfaces to modify.");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("WALL05: art folder creation failed.");
                folder=true;
                var visualGroup=new GameObject("05 Sculpted upper shells / visual only");visualGroup.transform.SetParent(root,false);
                foreach(var t in trims)
                {
                    AssetDatabase.CreateAsset(t.Mesh,Art+"/"+t.Mesh.name+".asset");InstallVisual(t,visualGroup.transform);
                    if(t.ZeroArea>0)Debug.Log($"WALL05B: {t.Mesh.name}: omitted {t.ZeroArea} zero-area visual fragments.");
                }
                AssetDatabase.CreateAsset(crown,Art+"/"+crown.name+".asset");
                var cap=new GameObject("06 Continuous crown / visual only");cap.transform.SetParent(root,false);
                var capFilter=cap.AddComponent<MeshFilter>();capFilter.sharedMesh=crown;
                cap.AddComponent<MeshRenderer>().sharedMaterial=frontBodies[0].Filter.GetComponent<MeshRenderer>().sharedMaterial;
                // The new geometry is strictly above the fixed flight plane.
                // Keep the accepted closed 3D source solids and Y78 contact.
                // Never include presentation copies in obstacle enumeration.
                var allRocks=massif.GetComponentsInChildren<RadarTerrainObstacle>();
                var allFilters=allRocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>()).ToArray();
                if(!allRocks.SequenceEqual(rocks)||!allFilters.SequenceEqual(filters))
                    throw new InvalidOperationException("WALL05B: collision ownership changed.");
                bool Valid(Vector2[] e,Vector2[] f)=>e!=null&&f!=null&&e.Length>0&&e.Length%2==0&&f.Length>0&&f.Length%3==0&&
                    !e.Concat(f).Any(p=>float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.x)||float.IsInfinity(p.y));
                bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count)&&count==allRocks.Length&&Valid(edges,fill);
                if(!exact)WallRadarGridBake.Bake(allFilters,FlightY,out edges,out fill);
                if(!Valid(edges,fill))throw new InvalidOperationException("WALL05: radar bake failed.");
                AssetDatabase.SaveAssets();
                snapshot.Configure(FlightY,edges,fill,allRocks,allFilters,!exact);snapshot.enabled=true;EditorUtility.SetDirty(snapshot);
                massif.name="WALL05B - Continuous crest and plateau (rotate this root)";
                flight.ConfigureReviewName("WALL05B / CONTINUOUS PLATEAU");EditorUtility.SetDirty(flight);
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL05: save failed.");
                saved=true;Selection.activeGameObject=massif;
                Debug.Log($"WALL05B: {trims.Count} visual upper shells at Y{cut:F2}; {outline.Count} crown stations, {crown.triangles.Length/3} triangles; radar {(exact?"exact":"grid")} rebaked from original {rocks.Length} closed bodies. Y78 contact retained; above-plane art-only geometry.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(folder)AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
            finally
            {
                foreach(var t in trims)if(t.Mesh&&!EditorUtility.IsPersistent(t.Mesh))Object.DestroyImmediate(t.Mesh);
                if(crown&&!EditorUtility.IsPersistent(crown))Object.DestroyImmediate(crown);
            }
        }
    }
}
