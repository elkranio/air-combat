using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Offline deep, broad shelf and branching fracture sculpt of WALL07; negative-X remains a visual control.
    // Reuse WALL06H as scene/material source, same as WALL07. The closed base
    // remains continuous at flight altitude; local scars taper inside the crown.
    public static class Wall08DFractureDiversityAuthoring
    {
        const string Source = "Assets/_Project/Scenes/Sandboxes/Wall06HRampEdgeSandbox.unity";
        const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall08DFractureDiversitySandbox.unity";
        const string DataPath = "Assets/_Project/Editor/Wall08DFractureDiversityGeometry.txt";
        const string Parent = "Assets/_Project/Art/Environment";
        const string Folder = "Wall08DFractureDiversity";
        const float FlightY = 78f;
        const double Step = .5;
        static readonly string[] Groups = { "01 Front cliff / south", "02 Plateau fill / provisional", "03 Rear cliff / north", "04 Front seam infill / local bridges" };
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        readonly struct Edge
        {
            public readonly Vector2 A,B;
            public Edge(Vector2 a,Vector2 b){ A=a; B=b; }
            public bool Cross(double x,out double z)
            {
                z=0; if((A.x>x)==(B.x>x))return false;
                z=A.y+((double)B.y-A.y)*(x-A.x)/((double)B.x-A.x); return true;
            }
            public float DistanceSquared(Vector2 p)
            {
                var d=B-A;float t=d.sqrMagnitude>0?Mathf.Clamp01(Vector2.Dot(p-A,d)/d.sqrMagnitude):0;
                return (p-(A+t*d)).sqrMagnitude;
            }
        }
        readonly struct Span
        {
            public readonly double Lo,Hi;
            public Span(double lo,double hi){Lo=lo;Hi=hi;}
        }
        sealed class Section
        {
            public readonly List<Edge> Edges=new List<Edge>();
            public float MinX=float.PositiveInfinity,MaxX=float.NegativeInfinity,MinZ=float.PositiveInfinity,MaxZ=float.NegativeInfinity;
            public Section(Mesh mesh,Matrix4x4 toWorld)
            {
                var v=mesh.vertices;for(int i=0;i<v.Length;i++)v[i]=toWorld.MultiplyPoint3x4(v[i]);
                var t=mesh.triangles;double h=FlightY+.001f;
                for(int i=0;i<t.Length;i+=3)
                {
                    Vector2 a=default,b=default;int n=0;
                    for(int j=0;j<3;j++)
                    {
                        Vector3 p=v[t[i+j]],q=v[t[i+(j+1)%3]];
                        if((p.y>h)==(q.y>h))continue;
                        if(p.y>q.y){var temp=p;p=q;q=temp;}
                        double u=(h-p.y)/((double)q.y-p.y);
                        var hit=new Vector2((float)(p.x+((double)q.x-p.x)*u),(float)(p.z+((double)q.z-p.z)*u));
                        if(n++==0)a=hit;else b=hit;
                    }
                    if(n!=2||(a-b).sqrMagnitude<=1e-12f)continue;
                    Edges.Add(new Edge(a,b));MinX=Mathf.Min(MinX,a.x,b.x);MaxX=Mathf.Max(MaxX,a.x,b.x);
                    MinZ=Mathf.Min(MinZ,a.y,b.y);MaxZ=Mathf.Max(MaxZ,a.y,b.y);
                }
                if(Edges.Count==0)throw new InvalidOperationException("WALL08D: empty Y78 section: "+mesh.name);
            }
            public bool SpansAt(double x,List<Span> result)
            {
                if(x<MinX||x>=MaxX)return true;
                var hits=new List<double>();foreach(var e in Edges)if(e.Cross(x,out double z))hits.Add(z);
                hits.Sort();if((hits.Count&1)!=0)return false;
                for(int i=0;i<hits.Count;i+=2)if(hits[i+1]>hits[i])result.Add(new Span(hits[i],hits[i+1]));
                return true;
            }
            public bool Contains(Vector2 p)
            {
                if(p.x<MinX||p.x>MaxX||p.y<MinZ||p.y>MaxZ)return false;
                bool inside=false;
                foreach(var e in Edges)
                {
                    if(e.DistanceSquared(p)<1e-8f)return true;
                    if(e.Cross(p.x,out double z)&&z>p.y)inside=!inside;
                }
                return inside;
            }
        }
        static List<Span> Union(List<Span> raw)
        {
            raw.Sort((a,b)=>a.Lo.CompareTo(b.Lo));var result=new List<Span>();
            foreach(var s in raw)
            {
                if(result.Count==0||s.Lo>result[result.Count-1].Hi)result.Add(s);
                else {var last=result[result.Count-1];result[result.Count-1]=new Span(last.Lo,Math.Max(last.Hi,s.Hi));}
            }
            return result;
        }
        static double Difference(List<Span> a,List<Span> b)
        {
            double sum=0;
            foreach(var s in a)
            {
                double z=s.Lo;
                foreach(var r in b)
                {
                    if(r.Hi<=z)continue;if(r.Lo>=s.Hi)break;
                    sum+=Math.Max(0,Math.Min(r.Lo,s.Hi)-z);z=Math.Max(z,r.Hi);if(z>=s.Hi)break;
                }
                sum+=Math.Max(0,s.Hi-z);
            }
            return sum;
        }
        static float OutsideDistance(Section[] from,Section[] to)
        {
            float worst=0;
            foreach(var s in from)foreach(var e in s.Edges)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(e.A,e.B)/2f));
                for(int i=0;i<=n;i++)
                {
                    Vector2 p=Vector2.Lerp(e.A,e.B,i/(float)n);
                    if(to.Any(t=>t.Contains(p)))continue;
                    float min=float.PositiveInfinity;
                    foreach(var t in to)foreach(var edge in t.Edges)min=Mathf.Min(min,edge.DistanceSquared(p));
                    worst=Mathf.Max(worst,Mathf.Sqrt(min));
                }
            }
            return worst;
        }
        // Sample actual imported source and destination meshes, not the HUD grid.
        // Reject major footprint drift, including invisible collision additions.
        static void Report(MeshFilter[] previous,Mesh mesh,Transform root)
        {
            var old=previous.Select(f=>new Section(f.sharedMesh,f.transform.localToWorldMatrix)).ToArray();
            var next=new[]{new Section(mesh,root.localToWorldMatrix)};
            var all=old.Concat(next).ToArray();double lo=all.Min(s=>s.MinX),hi=all.Max(s=>s.MaxX);
            int count=(int)Math.Ceiling((hi-lo)/Step);if(count<=0||count>4000)throw new InvalidOperationException("WALL08D: unexpected review span.");
            double dx=(hi-lo)/count,lost=0,added=0,oldArea=0;int retries=0;
            for(int i=0;i<count;i++)
            {
                double x=lo+(i+.5)*dx;List<Span> a=null,b=null;
                bool Sample(double at)
                {
                    var aa=new List<Span>();var bb=new List<Span>();
                    foreach(var s in old)if(!s.SpansAt(at,aa))return false;
                    foreach(var s in next)if(!s.SpansAt(at,bb))return false;
                    a=Union(aa);b=Union(bb);return true;
                }
                if(!Sample(x))
                {
                    if(!Sample(x+.0005)&&!Sample(x-.0005))throw new InvalidOperationException($"WALL08D: odd Y78 crossings at X{x:F4}.");
                    retries++;
                }
                lost+=Difference(a,b)*dx;added+=Difference(b,a)*dx;oldArea+=a.Sum(s=>s.Hi-s.Lo)*dx;
            }
            float retreat=OutsideDistance(old,next),advance=OutsideDistance(next,old);
            double pct=100*(lost+added)/Math.Max(oldArea,1);
            Debug.Log($"WALL08D: actual 06H -> fracture diversity Y78, sampled old area {oldArea:F1}, lost {lost:F1}, added {added:F1} u^2 ({pct:F3}% symmetric change); max sampled boundary retreat {retreat:F2}, advance {advance:F2} u; {count} strips, {retries} retries.");
            // Deliberate full-scene art trial; small reconstruction differences and
            // removal of the last two seam bridges are allowed, gross changes are not.
            if(pct>1.0||retreat>18||advance>6)throw new InvalidOperationException("WALL08D: collision outline drift exceeds review limits (1% area / 18 retreat / 6 advance). Source preserved.");
        }

        static float F(string s)=>float.Parse(s,NumberStyles.Float,Inv);
        static int I(string s)=>int.Parse(s,NumberStyles.Integer,Inv);
        static bool Finite(Vector3 v)=>!float.IsNaN(v.x)&&!float.IsNaN(v.y)&&!float.IsNaN(v.z)&&!float.IsInfinity(v.x)&&!float.IsInfinity(v.y)&&!float.IsInfinity(v.z);
        static Mesh Build(Material[] tags,out Material[] materials)
        {
            var data=AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
            if(!data)throw new InvalidOperationException("WALL08D: missing baked exterior data.");
            var tokens=data.text.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);int at=0;
            if(tokens[at++]!="WALL08D")throw new InvalidOperationException("WALL08D: unexpected data header.");
            int nv=I(tokens[at++]),nf=I(tokens[at++]);
            if(nv!=1488||nf!=2972||tokens.Length!=3+nv*3+nf*7)throw new InvalidOperationException("WALL08D: invalid data size.");
            var points=new Vector3[nv];var weld=new HashSet<Vector3Int>();
            for(int i=0;i<nv;i++)
            {
                var p=new Vector3(F(tokens[at++]),F(tokens[at++]),F(tokens[at++]));
                if(!Finite(p)||!weld.Add(new Vector3Int(Mathf.RoundToInt(p.x/.001f),Mathf.RoundToInt(p.y/.001f),Mathf.RoundToInt(p.z/.001f))))
                    throw new InvalidOperationException("WALL08D: invalid or duplicate welded vertex "+i);
                points[i]=p;
            }
            var verts=new List<Vector3>(nf*3);var normals=new List<Vector3>(nf*3);
            var mats=new List<Material>();var indices=new List<List<int>>();
            var edges=new Dictionary<(int,int),(int Count,int Balance)>();double volume=0;var used=new HashSet<int>();
            var neighbors=Enumerable.Range(0,nv).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<nf;i++)
            {
                int a=I(tokens[at++]),b=I(tokens[at++]),c=I(tokens[at++]),tag=I(tokens[at++]);
                var normal=new Vector3(F(tokens[at++]),F(tokens[at++]),F(tokens[at++]));
                if(a<0||b<0||c<0||a>=nv||b>=nv||c>=nv||a==b||b==c||a==c||tag<0||tag>=tags.Length||!tags[tag])
                    throw new InvalidOperationException("WALL08D: invalid face "+i);
                var p=points[a];var q=points[b];var r=points[c];var cross=Vector3.Cross(q-p,r-p);
                if(cross.sqrMagnitude<=1e-10f||!Finite(normal)||Mathf.Abs(normal.sqrMagnitude-1f)>.002f||Vector3.Dot(normal,cross.normalized)<.94f||
                    (Mathf.Min(p.y,Mathf.Min(q.y,r.y))>78.49f&&cross.normalized.y<-.00001f))
                    throw new InvalidOperationException("WALL08D: bad face geometry/normal "+i);
                volume+=Vector3.Dot(p,Vector3.Cross(q,r))/6.0;
                int[] ids={a,b,c};
                for(int j=0;j<3;j++)
                {
                    int u=ids[j],v=ids[(j+1)%3];var key=u<v?(u,v):(v,u);edges.TryGetValue(key,out var e);
                    edges[key]=(e.Count+1,e.Balance+(u<v?1:-1));used.Add(u);neighbors[u].Add(v);neighbors[v].Add(u);
                }
                int slot=mats.IndexOf(tags[tag]);if(slot<0){slot=mats.Count;mats.Add(tags[tag]);indices.Add(new List<int>());}
                foreach(int j in ids){indices[slot].Add(verts.Count);verts.Add(points[j]);normals.Add(normal.normalized);}
            }
            var seen=new HashSet<int>();var queue=new Queue<int>();queue.Enqueue(0);seen.Add(0);
            while(queue.Count>0)foreach(int j in neighbors[queue.Dequeue()])if(seen.Add(j))queue.Enqueue(j);
            if(used.Count!=nv||seen.Count!=nv||volume<=1||edges.Values.Any(e=>e.Count!=2||e.Balance!=0)||nv-edges.Count+nf!=2)
                throw new InvalidOperationException("WALL08D: exterior is not a single closed oriented genus-zero solid.");
            var mesh=new Mesh{name="WALL08D_FractureDiversity_Exterior"};mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.subMeshCount=indices.Count;
            for(int i=0;i<indices.Count;i++)mesh.SetTriangles(indices[i],i,false);
            mesh.RecalculateBounds();materials=mats.ToArray();return mesh;
        }
        static void Bake(Scene scene,GameObject root,MeshFilter f,RadarTerrainObstacle obstacle)
        {
            var rocks=new[]{obstacle};var filters=new[]{f};
            bool Valid(Vector2[] e,Vector2[] t)=>e!=null&&t!=null&&e.Length>0&&e.Length%2==0&&t.Length>0&&t.Length%3==0&&
                !e.Concat(t).Any(p=>float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.x)||float.IsInfinity(p.y));
            bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count)&&count==1&&Valid(edges,fill);
            if(!exact)WallRadarGridBake.Bake(filters,FlightY,out edges,out fill);
            if(!Valid(edges,fill))throw new InvalidOperationException("WALL08D: invalid radar output.");
            var snapshot=root.GetComponent<WallRadarSnapshot>();if(!snapshot)throw new InvalidOperationException("WALL08D: missing snapshot.");
            snapshot.Configure(FlightY,edges,fill,rocks,filters,!exact);snapshot.enabled=true;EditorUtility.SetDirty(snapshot);
            Debug.Log($"WALL08D: baked {(exact?"exact":"radar-only grid")} outline, {edges.Length/2} edges and {fill.Length/3} fill triangles.");
        }
        [MenuItem("Air Combat/Authoring/Rocks/WALL08D - Fracture diversity half trial")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||SceneManager.sceneCount!=1||
                !initial.IsValid()||!initial.isLoaded||initial.isDirty||string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL08D: requires one clean saved Edit Mode scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)){EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            string art=Parent+"/"+Folder;
            if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)||File.Exists(Destination)||File.Exists(Destination+".meta")||Directory.Exists(art)||AssetDatabase.IsValidFolder(art))
                throw new InvalidOperationException("WALL08D: missing 06H or partial output; inspect before retrying.");
            bool copied=false,folder=false,saved=false;string previous=initial.path;Scene scene=default;Mesh mesh=null;
            try
            {
                if(!AssetDatabase.CopyAsset(Source,Destination))throw new InvalidOperationException("WALL08D: scene copy failed.");
                copied=true;scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();var root=roots.Single(r=>r.name=="WALL06H - Ramp edge shading");
                for(int i=0;i<16;i++)if(Mathf.Abs(root.transform.localToWorldMatrix[i]-Matrix4x4.identity[i])>.002f)
                    throw new InvalidOperationException("WALL08D: baseline massif transform differs from offline source.");
                var groups=Groups.Select(name=>root.transform.Cast<Transform>().Single(t=>t.name==name)).ToArray();
                if(root.transform.childCount!=4||groups[0].childCount!=7||groups[1].childCount!=7||groups[2].childCount!=9||groups[3].childCount!=2)
                    throw new InvalidOperationException("WALL08D: unexpected 06H hierarchy.");
                var oldRocks=roots.SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).ToArray();
                var filters=oldRocks.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                if(oldRocks.Length!=25||filters.Length!=25||filters.Distinct().Count()!=25||oldRocks.Any(r=>!r.isActiveAndEnabled||!r.transform.IsChildOf(root.transform))||
                    filters.Any(f=>!f.sharedMesh||!f.sharedMesh.isReadable||!EditorUtility.IsPersistent(f.sharedMesh)||!f.GetComponent<MeshRenderer>()||!f.GetComponent<MeshRenderer>().enabled))
                    throw new InvalidOperationException("WALL08D: expected 25 visible 06H bodies.");
                var accepted=filters.Single(f=>f.sharedMesh.name=="WALL06H_Front_04_05_06_RampEdge");var renderer=accepted.GetComponent<MeshRenderer>();
                var src=renderer.sharedMaterials;
                if(accepted.sharedMesh.vertexCount!=2118||accepted.sharedMesh.subMeshCount!=4||src.Length!=4||src.Any(m=>!m))
                    throw new InvalidOperationException("WALL08D: expected accepted 06H geometry/materials.");
                var tags=new Material[26];tags[0]=src[3];tags[4]=src[0];tags[5]=src[1];tags[6]=src[2];
                for(int i=1;i<=25;i++)if(i<4||i>6)
                {
                    string name=i<10?$"WALL03A_Front_{i:00}":$"WALL02B_Chunk_{i:00}";
                    var f=filters.Single(x=>x.sharedMesh.name==name);var mat=f.GetComponent<MeshRenderer>().sharedMaterials;
                    if(mat.Length!=1||!mat[0])throw new InvalidOperationException("WALL08D: unexpected source material on "+name);
                    tags[i]=mat[0];
                }
                if(!filters.Any(f=>f.sharedMesh.name=="WALL04_Seam_02")||!filters.Any(f=>f.sharedMesh.name=="WALL04_Seam_07"))
                    throw new InvalidOperationException("WALL08D: expected final two old bridge bodies.");
                mesh=Build(tags,out var materials);Report(filters,mesh,root.transform);
                var go=new GameObject("Fracture diversity exterior (positive X test)");go.transform.SetParent(root.transform,false);go.layer=accepted.gameObject.layer;
                GameObjectUtility.SetStaticEditorFlags(go,GameObjectUtility.GetStaticEditorFlags(accepted.gameObject));
                var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
                var mr=go.AddComponent<MeshRenderer>();EditorUtility.CopySerialized(renderer,mr);mr.sharedMaterials=materials;
                var obstacle=go.AddComponent<RadarTerrainObstacle>();
                new Wall02MeshSculpt(mf,root.transform).Validate("WALL08D imported exterior");
                if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,Folder)))throw new InvalidOperationException("WALL08D: art folder creation failed.");
                folder=true;AssetDatabase.CreateAsset(mesh,art+"/"+mesh.name+".asset");
                if(!EditorUtility.IsPersistent(mesh))throw new InvalidOperationException("WALL08D: mesh save failed.");
                // No legacy hidden solids; the render mesh is the sole terrain body.
                foreach(var group in groups)Object.DestroyImmediate(group.gameObject);
                if(root.transform.childCount!=1||root.GetComponentsInChildren<MeshFilter>(true).Length!=1||root.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=1)
                    throw new InvalidOperationException("WALL08D: unexpected post-replacement geometry.");
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                root.name="WALL08D - Fracture diversity half trial";flight.ConfigureReviewName("WALL08D / FRACTURE DIVERSITY / POSITIVE X TEST");EditorUtility.SetDirty(flight);
                AssetDatabase.SaveAssets();Bake(scene,root,mf,obstacle);
                if(!EditorSceneManager.MarkSceneDirty(scene)||!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("WALL08D: scene save failed.");
                saved=true;Selection.activeGameObject=go;
                Debug.Log($"WALL08D: three distinct local fracture profiles in positive X, one closed flight barrier, {mesh.triangles.Length/3} triangles, {materials.Length} distinct materials; no old seam bridges. 06H, 07, 08A, 08B and 08C retained. Review the positive-X half from front, end and rear; negative-X is control.");
            }
            catch
            {
                if(!saved)
                {
                    if(scene.IsValid()&&scene.isLoaded&&SceneManager.GetActiveScene()==scene)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if(copied)AssetDatabase.DeleteAsset(Destination);
                    if(folder)AssetDatabase.DeleteAsset(art);
                }
                throw;
            }
            finally {if(mesh&&!EditorUtility.IsPersistent(mesh))Object.DestroyImmediate(mesh);}
        }
    }
}
