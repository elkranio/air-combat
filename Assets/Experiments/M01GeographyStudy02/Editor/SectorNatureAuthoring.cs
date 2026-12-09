using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace M01GeographyStudy02
{
    // Independent, repeatable editor bake. Uses the actual saved F surface,
    // not the old TerrainData or the analytic height before triangulation.
    public static class SectorNatureAuthoring
    {
        private const string Package=GeographyAuthoring.Package;
        private const string ScenePath=Package+"Scenes/M01_Geography_F_MixedGeography.unity";
        private const string Locked="Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity";
        private const string Palette="Assets/_Project/Art/Phase01VisualLock/Materials";
        private const string PlanPath=Package+"Drafts/F/SW_Nature.json";
        private const string BankPath=Package+"Baked/F/SW_Nature.asset";
        private const string RootName="SW Baked nature";
        private static readonly Rect Area=GeographyLayout.Sectors[0];

        [MenuItem("Air Combat/Authoring/M01 Geography Study 02/Bake F SW nature")]
        public static void BakeSW()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
               SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty ||
               string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Use one saved scene in Edit Mode after compilation.");
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var roots=scene.GetRootGameObjects();
            var land=roots.Single(r=>r.name==GeographyAuthoring.LandRoot).transform.Find("SW");
            var parent=roots.Single(r=>r.name==GeographyAuthoring.AnchorRoot).transform.Find("SW");
            if(!land || !parent) throw new InvalidOperationException("Expected baked F ground and SW anchors.");
            var previous=parent.Find(RootName);
            // Own only this subtree; never remove manually placed anchors or unrelated children.
            if(previous && (previous.GetComponentsInChildren<Collider>(true).Length!=0 ||
                previous.GetComponentsInChildren<MonoBehaviour>(true).Length!=0))
                throw new InvalidOperationException("Unexpected gameplay component in generated nature root.");
            var plan=JsonUtility.FromJson<NaturePlan>(File.ReadAllText(PlanPath));
            if(plan==null || plan.groves==null || plan.props==null) throw new InvalidDataException(PlanPath);
            var surface=new Surface(land);
            var guard=new Protection(roots);
            var materials=AssetDatabase.FindAssets("t:Material",new[]{Palette}).Select(AssetDatabase.GUIDToAssetPath)
                .ToDictionary(p=>int.Parse(Path.GetFileName(p).Substring(0,3)),AssetDatabase.LoadAssetAtPath<Material>);
            var reference=EditorSceneManager.OpenPreviewScene(Locked);
            Dictionary<string,Buffer> chunks;
            try
            {
                var nature=reference.GetRootGameObjects().Single(r=>r.name=="01  Terrain and woodland").transform;
                var models=new Specimens(nature.Find("North ridge woodland").GetComponent<MeshFilter>().sharedMesh,
                    nature.Find("Meadow shrubs and exposed stone").GetComponent<MeshFilter>().sharedMesh);
                chunks=Compose(plan,surface,guard,models);
            }
            finally { EditorSceneManager.ClosePreviewScene(reference); }
            if(chunks.Count==0) throw new InvalidOperationException("No nature generated; previous bake retained.");
            var staged=new List<(string name,Mesh mesh,int[] ids,Vector3 origin,bool bed)>();
            try
            {
                foreach(var item in chunks.OrderBy(p=>p.Key,StringComparer.Ordinal))
                {
                    var data=item.Value.Build(item.Key);
                    if(data.ids.Any(id=>!materials.ContainsKey(id))) throw new InvalidOperationException("Locked material missing.");
                    staged.Add((item.Key,data.mesh,data.ids,item.Value.origin,item.Value.bed));
                }
                var bank=AssetDatabase.LoadAssetAtPath<TerrainMeshBank>(BankPath);
                if(!bank)
                {
                    if(AssetDatabase.LoadMainAssetAtPath(BankPath)) throw new InvalidOperationException("Unexpected asset at "+BankPath);
                    bank=ScriptableObject.CreateInstance<TerrainMeshBank>();
                    AssetDatabase.CreateAsset(bank,BankPath);
                }
                var old=AssetDatabase.LoadAllAssetsAtPath(BankPath).OfType<Mesh>().ToDictionary(m=>m.name);
                var root=previous ? previous : new GameObject(RootName).transform;
                if(!previous) root.SetParent(parent,false);
                if(root.position!=Vector3.zero || root.rotation!=Quaternion.identity || root.lossyScale!=Vector3.one)
                    throw new InvalidOperationException("Generated nature root must have identity world transform.");
                var keep=new List<Mesh>();
                foreach(var item in staged)
                {
                    var mesh=item.mesh;
                    if(old.TryGetValue(item.name,out var persistent))
                    {
                        persistent.Clear();
                        persistent.indexFormat=mesh.indexFormat;
                        persistent.vertices=mesh.vertices;
                        persistent.normals=mesh.normals;
                        persistent.subMeshCount=mesh.subMeshCount;
                        for(int i=0;i<mesh.subMeshCount;i++) persistent.SetTriangles(mesh.GetTriangles(i),i,false);
                        persistent.bounds=mesh.bounds;
                        EditorUtility.SetDirty(persistent);
                    }
                    else { persistent=mesh; AssetDatabase.AddObjectToAsset(persistent,bank); }
                    keep.Add(persistent);
                    var node=root.Find(item.name);
                    if(!node) { node=new GameObject(item.name).transform; node.SetParent(root,false); }
                    node.position=item.origin;
                    if(!node.TryGetComponent<MeshFilter>(out var filter)) filter=node.gameObject.AddComponent<MeshFilter>();
                    if(!node.TryGetComponent<MeshRenderer>(out var renderer)) renderer=node.gameObject.AddComponent<MeshRenderer>();
                    filter.sharedMesh=persistent;
                    renderer.sharedMaterials=item.ids.Select(id=>materials[id]).ToArray();
                    renderer.shadowCastingMode=item.bed ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    renderer.receiveShadows=true;
                }
                var keys=new HashSet<string>(staged.Select(x=>x.name));
                foreach(Transform child in root.Cast<Transform>().ToArray())
                    if(!keys.Contains(child.name)) Object.DestroyImmediate(child.gameObject);
                // Retain obsolete subassets (GUID/local ID safety on future iterations).
                bank.SaveTiles(keep.ToArray());
                EditorUtility.SetDirty(bank);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save F scene.");
                Debug.Log($"F-SW-NATURE02: {staged.Count} renderers, {keep.Sum(m=>m.vertexCount):N0} vertices / {keep.Sum(m=>m.triangles.Length/3):N0} triangles. Ground unchanged.");
            }
            finally
            {
                foreach(var item in staged) if(item.mesh && !EditorUtility.IsPersistent(item.mesh)) Object.DestroyImmediate(item.mesh);
            }
        }

        private static Dictionary<string,Buffer> Compose(NaturePlan plan,Surface surface,Protection guard,Specimens art)
        {
            var result=new Dictionary<string,Buffer>();
            var random=new System.Random(plan.seed);
            var trees=new List<Vector2>();
            var occupied=new List<Vector2>();
            float R()=> (float)random.NextDouble();
            bool Clear(Vector2 p,float spacing)=>occupied.All(q=>(q-p).sqrMagnitude>=spacing*spacing);
            bool Valid(Vector2 p,float slope,out float y)
            {
                y=0;
                return p.x>Area.xMin+12 && p.x<Area.xMax-12 && p.y>Area.yMin+12 && p.y<Area.yMax-12 &&
                    !guard.Excluded(p) && surface.Sample(p,out y,out var normal) && normal.y>=slope;
            }
            Buffer Tile(Vector2 p,bool bed)
            {
                int x=Mathf.FloorToInt((p.x-Area.xMin)/160f), z=Mathf.FloorToInt((p.y-Area.yMin)/160f);
                string key=$"{(bed?"Bed":"Nature")} {x:D2}-{z:D2}";
                if(!result.TryGetValue(key,out var b)) result.Add(key,b=new Buffer(new Vector3(Area.xMin+x*160,0,Area.yMin+z*160),bed));
                return b;
            }
            bool Spawn(string kind,Vector2 p,float scale,float yaw,float treeSpacing=5.5f)
            {
                bool tree=kind=="pine" || kind=="broadleaf";
                if(!Valid(p,tree ? .92f : .82f,out float y) || !Clear(p,tree ? treeSpacing : 2.7f)) return false;
                var model=art.Get(kind,random);
                float max=model.Max(f=>Mathf.Max(f.a.y,f.b.y,f.c.y));
                if(y+max*scale>50f) return false;
                var origin=new Vector3(p.x,y-.22f,p.y);
                var q=Quaternion.Euler(0,yaw,0);
                var buffer=Tile(p,false);
                foreach(var f in model) buffer.Add(origin+q*(f.a*scale),origin+q*(f.b*scale),origin+q*(f.c*scale),f.id);
                occupied.Add(p);
                if(tree) trees.Add(p);
                return true;
            }
            int explicitCount=0;
            foreach(var p in plan.props)
            {
                if(p.scale<=0 || p.scale>3) throw new InvalidDataException("Invalid prop scale.");
                if(Spawn(p.kind,new Vector2(p.x,p.z),p.scale,p.yaw)) explicitCount++;
                else Debug.Log($"SW nature: skipped {p.kind} at {p.x}, {p.z} (clearance, slope or height).");
            }
            // The manually positioned grove ellipses contain a tight core and an irregular fringe.
            // No independent per-pixel noise or scattering over the whole sector.
            foreach(var g in plan.groves)
            {
                if(g.width<=0 || g.length<=0 || g.count<0 || g.count>300) throw new InvalidDataException(g.name);
                int placed=0, shrubs=0;
                var rotation=Quaternion.Euler(0,g.yaw,0);
                for(int attempt=0;placed<g.count && attempt<g.count*45;attempt++)
                {
                    float angle=R()*Mathf.PI*2;
                    // Dense lobes have a compact canopy; satellite groves remain loose.
                    bool satellite=g.count<=12;
                    bool core=!satellite && R()<.84f;
                    float radius=core ? Mathf.Sqrt(R())*.58f : Mathf.Lerp(satellite?0f:.53f,1f,Mathf.Sqrt(R()));
                    radius*=.87f+.13f*Mathf.Sin(3*angle+g.phase);
                    var v=rotation*new Vector3(Mathf.Cos(angle)*g.width*radius,0,Mathf.Sin(angle)*g.length*radius);
                    var p=new Vector2(g.x+v.x,g.z+v.z);
                    // Leave occasional small openings on the edge; dense cores remain contiguous.
                    if(!core && Mathf.Sin(angle*2+g.phase)>.72f && R()<.65f) continue;
                    float spacing=core?4f:satellite?5.5f:8f;
                    if(!Valid(p,.92f,out float y) || y<g.minY || y>g.maxY || !Clear(p,spacing)) continue;
                    if(!Spawn(R()<g.broadleaf?"broadleaf":"pine",p,Mathf.Lerp(.82f,1.30f,R()),R()*360,spacing)) continue;
                    placed++;
                    if(!core && R()<.48f)
                    {
                        var s=p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*Mathf.Lerp(3.2f,6f,R());
                        if(Spawn("shrub",s,Mathf.Lerp(.9f,1.5f,R()),R()*360)) shrubs++;
                    }
                }
                Debug.Log($"SW nature / {g.name}: {placed}/{g.count} trees, {shrubs} edge shrubs.");
            }
            // Use exact baked triangles, lifted slightly to avoid coplanar depth fighting.
            // Actual tree density controls bed placement, not a solid ellipse/height mask.
            foreach(var f in surface.faces)
            {
                var center=(f.a+f.b+f.c)/3f;
                var p=new Vector2(center.x,center.z);
                if(guard.Excluded(p) || guard.Excluded(new Vector2(f.a.x,f.a.z)) ||
                   guard.Excluded(new Vector2(f.b.x,f.b.z)) || guard.Excluded(new Vector2(f.c.x,f.c.z))) continue;
                int close=0,core=0;
                foreach(var tree in trees)
                {
                    float d=(tree-p).sqrMagnitude;
                    if(d<18f*18f) close++;
                    if(d<12f*12f) core++;
                }
                if(close<4 || core<2) continue;
                var lift=Vector3.up*.16f;
                Tile(p,true).Add(f.a+lift,f.b+lift,f.c+lift,core>=7?13:12);
            }
            Debug.Log($"SW nature: {trees.Count} total trees; {explicitCount}/{plan.props.Length} explicit props placed.");
            return result;
        }

        [Serializable] private sealed class NaturePlan { public int seed; public Grove[] groves; public Prop[] props; }
        [Serializable] private sealed class Grove { public string name; public float x,z,width,length,yaw,phase,broadleaf,minY,maxY; public int count; }
        [Serializable] private sealed class Prop { public string kind; public float x,z,scale,yaw; }
        private readonly struct Face
        {
            internal readonly Vector3 a,b,c; internal readonly int id;
            internal Face(Vector3 a,Vector3 b,Vector3 c,int id=0) { this.a=a;this.b=b;this.c=c;this.id=id; }
        }
        private sealed class Specimens
        {
            private readonly List<Face[]> pine=new List<Face[]>(), broadleaf=new List<Face[]>();
            private readonly Face[] shrub,rock;
            internal Specimens(Mesh woodland,Mesh props)
            {
                // Same specimen extraction as the successful M01LandscapeStudy A/B/C bake.
                var bark=woodland.GetTriangles(5).Distinct().OrderBy(i=>i).ToArray();
                var starts=new List<int>{bark[0]};
                for(int i=1;i<bark.Length;i++) if(bark[i]!=bark[i-1]+1) starts.Add(bark[i]);
                starts.Add(woodland.vertexCount);
                for(int i=0;i<starts.Count-1 && (pine.Count<3 || broadleaf.Count<3);i++)
                {
                    var faces=Extract(woodland,starts[i],starts[i+1],0);
                    var pool=faces.Any(f=>f.id==3 || f.id==4)?broadleaf:pine;
                    if(pool.Count<3 && faces.Length>=30) pool.Add(faces);
                }
                shrub=Extract(props,30,60,26); rock=Extract(props,3930,3980,26);
                if(pine.Count!=3 || broadleaf.Count!=3 || shrub.Length==0 || rock.Length==0)
                    throw new InvalidOperationException("Locked specimen layout changed.");
            }
            internal Face[] Get(string kind,System.Random r)
            {
                switch(kind) { case "pine":return pine[r.Next(pine.Count)]; case "broadleaf":return broadleaf[r.Next(broadleaf.Count)];
                    case "shrub":return shrub; case "rock":return rock; default:throw new InvalidDataException(kind); }
            }
            private static Face[] Extract(Mesh mesh,int begin,int end,int first)
            {
                var all=mesh.vertices;
                var range=all.Skip(begin).Take(end-begin).ToArray();
                var origin=new Vector3((range.Min(v=>v.x)+range.Max(v=>v.x))*.5f,range.Min(v=>v.y),(range.Min(v=>v.z)+range.Max(v=>v.z))*.5f);
                var result=new List<Face>();
                for(int slot=0;slot<mesh.subMeshCount;slot++)
                {
                    var t=mesh.GetTriangles(slot);
                    for(int i=0;i<t.Length;i+=3)
                        if(t[i]>=begin && t[i]<end && t[i+1]>=begin && t[i+1]<end && t[i+2]>=begin && t[i+2]<end)
                            result.Add(new Face(all[t[i]]-origin,all[t[i+1]]-origin,all[t[i+2]]-origin,first+slot));
                }
                return result.ToArray();
            }
        }
        private sealed class Surface
        {
            internal readonly List<Face> faces=new List<Face>();
            private readonly Dictionary<Vector2Int,List<Face>> bins=new Dictionary<Vector2Int,List<Face>>();
            private static Vector2Int Key(float x,float z)=>new Vector2Int(Mathf.FloorToInt(x/32f),Mathf.FloorToInt(z/32f));
            internal Surface(Transform land)
            {
                foreach(var f in land.GetComponentsInChildren<MeshFilter>())
                {
                    var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray(); var t=f.sharedMesh.triangles;
                    for(int i=0;i<t.Length;i+=3)
                    {
                        var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];
                        var face=new Face(a,b,c); faces.Add(face);
                        var min=Vector3.Min(a,Vector3.Min(b,c));var max=Vector3.Max(a,Vector3.Max(b,c));
                        var lo=Key(min.x,min.z);var hi=Key(max.x,max.z);
                        for(int z=lo.y;z<=hi.y;z++) for(int x=lo.x;x<=hi.x;x++)
                        { var k=new Vector2Int(x,z);if(!bins.TryGetValue(k,out var list)) bins.Add(k,list=new List<Face>());list.Add(face); }
                    }
                }
                if(faces.Count==0) throw new InvalidOperationException("SW terrain is empty.");
            }
            internal bool Sample(Vector2 p,out float y,out Vector3 normal)
            {
                y=0;normal=Vector3.up;
                if(!bins.TryGetValue(Key(p.x,p.y),out var list)) return false;
                foreach(var f in list)
                {
                    var u=f.b-f.a;var v=f.c-f.a;float d=u.x*v.z-u.z*v.x;
                    if(Mathf.Abs(d)<.00001f) continue;
                    float x=p.x-f.a.x,z=p.y-f.a.z;
                    float b=(x*v.z-z*v.x)/d,c=(u.x*z-u.z*x)/d;
                    if(b<-.00001f || c<-.00001f || b+c>1.00001f) continue;
                    y=f.a.y+b*u.y+c*v.y;normal=Vector3.Cross(u,v).normalized;return true;
                }
                return false;
            }
        }
        private sealed class Protection
        {
            private readonly Transform airfield; private readonly Rect field;
            private readonly List<Rect> excluded=new List<Rect>();
            internal Protection(GameObject[] roots)
            {
                airfield=roots.Single(r=>r.name=="Mission01 / Airfield").transform.GetChild(0);
                field=new GroundPads(roots).AirfieldLocalBounds;
                foreach(var root in roots.Where(r=>r.name.Contains("CL06") || r.name.Contains("massif extension") ||
                    r.name.Contains("ENV04") || r.name.Contains("Objectives")))
                    foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled))
                    {
                        var b=renderer.bounds;
                        var rect=Rect.MinMaxRect(b.min.x-10,b.min.z-10,b.max.x+10,b.max.z+10);
                        if(Area.Overlaps(rect)) excluded.Add(rect);
                    }
            }
            internal bool Excluded(Vector2 p)
            {
                var q=airfield.InverseTransformPoint(new Vector3(p.x,0,p.y));
                return (q.x>=field.xMin-30 && q.x<=field.xMax+30 && q.z>=field.yMin-100 && q.z<=field.yMax+100) ||
                    excluded.Any(r=>r.Contains(p));
            }
        }
        private sealed class Buffer
        {
            internal readonly Vector3 origin; internal readonly bool bed;
            private readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
            private readonly SortedDictionary<int,List<int>> sub=new SortedDictionary<int,List<int>>();
            internal Buffer(Vector3 origin,bool bed) { this.origin=origin;this.bed=bed; }
            internal void Add(Vector3 a,Vector3 b,Vector3 c,int id)
            {
                var normal=Vector3.Cross(b-a,c-a).normalized;
                if(!sub.TryGetValue(id,out var indices)) sub.Add(id,indices=new List<int>());
                indices.Add(v.Count);indices.Add(v.Count+1);indices.Add(v.Count+2);
                v.Add(a-origin);v.Add(b-origin);v.Add(c-origin);n.Add(normal);n.Add(normal);n.Add(normal);
            }
            internal (Mesh mesh,int[] ids) Build(string name)
            {
                var mesh=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(v);mesh.SetNormals(n);mesh.subMeshCount=sub.Count;
                int i=0;foreach(var list in sub.Values) mesh.SetTriangles(list,i++,false);
                mesh.RecalculateBounds();return (mesh,sub.Keys.ToArray());
            }
        }
    }
}
