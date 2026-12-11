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
    // Expand the green footprint of the saved RIDGE10 relief; no new rock faces.
    public static class Ridge11Authoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Sandboxes/Ridge10GreenDividerSandbox.unity";
        const string Destination = Base + "Scenes/Sandboxes/Ridge11GreenDividerSandbox.unity";
        const string Parent = Base + "Art/Environment";
        const string Art = Parent + "/Ridge11GreenDivider";
        const float FlightY = 78f;
        static void Require(bool good, string why)
        { if (!good) throw new InvalidOperationException("RIDGE11: " + why); }
        sealed class Face
        {
            public Vector3[] p, n;
            public int slot;
            public Face(Vector3[] p, Vector3[] n, int slot) { this.p=p;this.n=n;this.slot=slot; }
            public Vector3 Center => (p[0]+p[1]+p[2])/3f;
            public Vector3 Normal => Vector3.Cross(p[1]-p[0],p[2]-p[0]).normalized;
            public float Area => Vector3.Cross(p[1]-p[0],p[2]-p[0]).magnitude*.5f;
        }
        static (int,int,int) Key(Vector3 p) => (Mathf.RoundToInt(p.x*1000),Mathf.RoundToInt(p.y*1000),Mathf.RoundToInt(p.z*1000));
        static List<Face> Read(Mesh mesh)
        {
            var p=mesh.vertices;var n=mesh.normals;
            Require(p.Length%3==0&&n.Length==p.Length,"expected saved flat triangle triplets.");
            var faces=new Face[p.Length/3];
            for(int s=0;s<mesh.subMeshCount;s++)
            {
                Require(mesh.GetTopology(s)==MeshTopology.Triangles,"nontriangle submesh.");
                var t=mesh.GetTriangles(s);
                for(int i=0;i<t.Length;i+=3)
                {
                    int a=t[i];Require(a%3==0&&t[i+1]==a+1&&t[i+2]==a+2&&faces[a/3]==null,"source face ordering changed.");
                    faces[a/3]=new Face(new[]{p[a],p[a+1],p[a+2]},new[]{n[a],n[a+1],n[a+2]},s);
                }
            }
            Require(faces.All(f=>f!=null),"missing source face.");return faces.ToList();
        }
        static List<int>[] Adjacency(List<Face> faces)
        {
            var ids=new Dictionary<(int,int,int),int>();int Id(Vector3 p){var k=Key(p);if(!ids.TryGetValue(k,out int id)){id=ids.Count;ids.Add(k,id);}return id;}
            var map=new Dictionary<(int,int),List<int>>();var adj=faces.Select(_=>new List<int>()).ToArray();
            for(int i=0;i<faces.Count;i++)for(int j=0;j<3;j++)
            {int a=Id(faces[i].p[j]),b=Id(faces[i].p[(j+1)%3]);var k=(Mathf.Min(a,b),Mathf.Max(a,b));if(!map.TryGetValue(k,out var v)){v=new List<int>();map.Add(k,v);}v.Add(i);}
            Require(map.Values.All(v=>v.Count==2),"open or nonmanifold welded edge.");
            foreach(var v in map.Values){adj[v[0]].Add(v[1]);adj[v[1]].Add(v[0]);}
            Require(ids.Count-map.Count+faces.Count==2,"unexpected surface genus.");
            var seen=new HashSet<int>{0};var queue=new Queue<int>();queue.Enqueue(0);
            while(queue.Count>0)foreach(int j in adj[queue.Dequeue()])if(seen.Add(j))queue.Enqueue(j);
            Require(seen.Count==faces.Count,"disconnected surface.");return adj;
        }
        sealed class GroundChunk
        {
            public Bounds bounds;
            public Vector3[] p;
            public int[][] triangles;
            public Material[] materials;
            public GroundChunk(MeshFilter mf)
            {
                var mr=mf.GetComponent<MeshRenderer>();var mesh=mf.sharedMesh;
                Require(mr&&mesh&&mesh.isReadable,"missing readable saved F chunk.");
                bounds=mr.bounds;p=mesh.vertices;materials=mr.sharedMaterials;
                Require(materials.Length==mesh.subMeshCount,"ground material count mismatch.");
                for(int i=0;i<p.Length;i++)p[i]=mf.transform.TransformPoint(p[i]);
                triangles=new int[mesh.subMeshCount][];
                for(int i=0;i<triangles.Length;i++)
                {Require(mesh.GetTopology(i)==MeshTopology.Triangles,"nontriangular F tile.");triangles[i]=mesh.GetTriangles(i);}
            }
            public void Sample(float x,float z,ref float height,ref Material material)
            {
                if(x<bounds.min.x-.01f||x>bounds.max.x+.01f||z<bounds.min.z-.01f||z>bounds.max.z+.01f)return;
                for(int slot=0;slot<triangles.Length;slot++)
                {var t=triangles[slot];for(int i=0;i<t.Length;i+=3)
                {
                    Vector3 a=p[t[i]],b=p[t[i+1]],c=p[t[i+2]];
                    if(x<Mathf.Min(a.x,Mathf.Min(b.x,c.x))-.001f||x>Mathf.Max(a.x,Mathf.Max(b.x,c.x))+.001f||
                       z<Mathf.Min(a.z,Mathf.Min(b.z,c.z))-.001f||z>Mathf.Max(a.z,Mathf.Max(b.z,c.z))+.001f)continue;
                    float ux=b.x-a.x,uz=b.z-a.z,vx=c.x-a.x,vz=c.z-a.z,dx=x-a.x,dz=z-a.z;
                    float den=ux*vz-uz*vx;if(Mathf.Abs(den)<1e-8f)continue;
                    float u=(dx*vz-dz*vx)/den,v=(ux*dz-uz*dx)/den;
                    if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                    float y=a.y+(b.y-a.y)*u+(c.y-a.y)*v;
                    if(y>height){height=y;material=materials[slot];}
                }
                }
            }
        }
        static (float,Material) Sample(GroundChunk[] ground,Vector3 p)
        {
            float h=float.NegativeInfinity;Material mat=null;
            foreach(var chunk in ground)chunk.Sample(p.x,p.z,ref h,ref mat);
            Require(mat&&!float.IsNaN(h)&&!float.IsInfinity(h)&&h<55f,"missing/unsafe ground at "+p);
            return (h,mat);
        }
        static bool Green(Material m) => m && (m.name.IndexOf("Meadow",StringComparison.OrdinalIgnoreCase)>=0 || m.name.IndexOf("Grass",StringComparison.OrdinalIgnoreCase)>=0);
        static bool IsTop(Face f) => f.Normal.y>0.00001f;
        static float CrossXZ(Vector3 a,Vector3 b,Vector3 c) => (b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);
        static List<Face> Foothills(List<Face> source,GroundChunk[] ground,List<Material> materials)
        {
            var top=source.Where(IsTop).ToList();
            Require(source.Where(f=>!IsTop(f)).All(f=>f.p.All(v=>v.y<70f)),"non-top source face reaches flight band; refuse replacement.");
            // Exactly one clockwise boundary of the existing height-field top.
            var edges=new Dictionary<((int,int,int),(int,int,int)),(Vector3,Vector3)>();
            var used=new HashSet<((int,int,int),(int,int,int))>();
            foreach(var f in top)for(int k=0;k<3;k++)
            {
                var a=f.p[k];var b=f.p[(k+1)%3];var u=Key(a);var v=Key(b);
                Require(used.Add((u,v)),"duplicate directed top edge.");
                if(!edges.Remove((v,u)))edges.Add((u,v),(a,b));
            }
            var next=edges.Values.ToDictionary(e=>Key(e.Item1),e=>e.Item2);
            var ring=new List<Vector3>{edges.Values.First().Item1};
            while(Key(next[Key(ring.Last())])!=Key(ring[0]))
            {ring.Add(next[Key(ring.Last())]);Require(ring.Count<=edges.Count,"invalid boundary loop.");}
            Require(ring.Count==edges.Count&&ring.Count==18,"expected one saved 18-point toe loop.");
            var inner=ring.ToArray();var middle=new Vector3[inner.Length];var outer=new Vector3[inner.Length];var lower=new Vector3[inner.Length];
            var moved=new Dictionary<(int,int,int),Vector3>();
            int Slot(Vector3 p)
            {
                var mat=Sample(ground,p).Item2;if(!Green(mat))return 0;
                int slot=materials.IndexOf(mat);if(slot<0){slot=materials.Count;materials.Add(mat);}return slot;
            }
            for(int i=0;i<inner.Length;i++)
            {
                var p=inner[i];var incident=top.Where(f=>f.p.Any(v=>Key(v)==Key(p))).ToArray();
                var h=Sample(ground,p).Item1;
                // Keep even the one stone-adjacent toe exactly fixed. Other
                // green-only toes may become the inner shoulder of the apron.
                if(incident.All(f=>f.slot!=2&&f.slot!=3&&f.p.All(v=>v.y<70f)))
                {
                    float bump=13f+4f*Mathf.Sin(p.x*.031f+p.z*.019f);
                    inner[i].y=Mathf.Min(65f,Mathf.Max(p.y,h+bump));moved.Add(Key(p),inner[i]);
                }
                // More width north/south, modest extension at the ends. Uneven
                // interior heights, not repeating corrugations. All XZ changes
                // are on new geometry below the flight band.
                outer[i]=new Vector3(p.x*1.12f,0,p.z*1.48f);
                middle[i]=Vector3.Lerp(p,outer[i],.52f);
                middle[i].y=Sample(ground,middle[i]).Item1+6f+3f*Mathf.Sin(p.x*.023f-p.z*.031f);
                outer[i].y=Sample(ground,outer[i]).Item1-4f;
            }
            for(int i=0;i<outer.Length;i++)
            {
                int j=(i+1)%outer.Length;float low=float.PositiveInfinity;
                int steps=Mathf.CeilToInt(Vector2.Distance(new Vector2(outer[i].x,outer[i].z),new Vector2(outer[j].x,outer[j].z))/3f);
                for(int k=0;k<=steps;k++)low=Mathf.Min(low,Sample(ground,Vector3.Lerp(outer[i],outer[j],(float)k/steps)).Item1);
                outer[i].y=Mathf.Min(outer[i].y,low-4f);outer[j].y=Mathf.Min(outer[j].y,low-4f);
            }
            var output=new List<Face>();
            void Emit(Vector3 a,Vector3 b,Vector3 c,int slot,bool upper)
            {
                var n=Vector3.Cross(b-a,c-a);Require(n.sqrMagnitude>1e-10f&&(!upper||n.y>0),"degenerate or reversed apron triangle.");n.Normalize();
                if(upper)Require(Mathf.Max(a.y,Mathf.Max(b.y,c.y))<70f,"apron reaches protected band.");
                output.Add(new Face(new[]{a,b,c},new[]{n,n,n},slot));
            }
            foreach(var f in top)
            {
                var p=f.p.Select(v=>moved.TryGetValue(Key(v),out var q)?q:v).ToArray();
                if(p.SequenceEqual(f.p)){output.Add(f);continue;}
                Require(f.slot!=2&&f.slot!=3&&f.p.All(v=>v.y<70f),"protected face changed.");Emit(p[0],p[1],p[2],f.slot,true);
            }
            void Strip(Vector3[] a,Vector3[] b)
            {
                for(int i=0;i<a.Length;i++)
                {
                    int j=(i+1)%a.Length;
                    Emit(a[j],a[i],b[i],Slot((a[j]+a[i]+b[i])/3f),true);
                    Emit(a[j],b[i],b[j],Slot((a[j]+b[i]+b[j])/3f),true);
                }
            }
            Strip(inner,middle);Strip(middle,outer);
            // Positive projected top triangles and equality with the convex
            // perimeter area provide an additional no-fold check. The original
            // top is unchanged in XZ; both annuli have consistent winding.
            double polygonArea=0,triangleArea=0;
            for(int i=0;i<outer.Length;i++)
            {
                int j=(i+1)%outer.Length;int k=(i+2)%outer.Length;
                Require(CrossXZ(outer[i],outer[j],outer[k])<-0.001f,"nonconvex expanded perimeter.");
                polygonArea+=outer[i].x*outer[j].z-outer[j].x*outer[i].z;
                lower[i]=new Vector3(outer[i].x,-70f,outer[i].z);
            }
            foreach(var f in output)triangleArea-=CrossXZ(f.p[0],f.p[1],f.p[2]);
            Require(Math.Abs(triangleArea+polygonArea)<.5,"projected top area mismatch.");
            var center=new Vector3(0,-70f,0);
            for(int i=0;i<outer.Length;i++)
            {
                int j=(i+1)%outer.Length;
                Require(outer[i].y>-69f,"outer toe below base.");
                Emit(outer[j],outer[i],lower[i],0,false);Emit(outer[j],lower[i],lower[j],0,false);
                Emit(lower[j],lower[i],center,0,false);
            }
            // Exact duplicate triangles are invalid even if material differs.
            var unique=new HashSet<string>();
            foreach(var f in output)Require(unique.Add(string.Join(";",f.p.Select(Key).OrderBy(k=>k).Select(k=>k.ToString()))),"duplicate triangle.");
            Debug.Log($"RIDGE11: {moved.Count} green toe shoulders, 72 new apron faces, expanded toe XZ 1.12/1.48; protected stone/snow and Y78 faces unchanged.");
            return output;
        }
        static Mesh Build(List<Face> faces,int slots,string name)
        {
            var p=new List<Vector3>();var n=new List<Vector3>();var sub=Enumerable.Range(0,slots).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<faces.Count;i++)
            {
                var f=faces[i];int slot=f.slot;
                for(int k=0;k<3;k++){sub[slot].Add(p.Count);p.Add(f.p[k]);n.Add(f.n[k]);}
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(p);mesh.SetNormals(n);mesh.subMeshCount=slots;
            for(int i=0;i<slots;i++)mesh.SetTriangles(sub[i],i,false);mesh.RecalculateBounds();return mesh;
        }
        [MenuItem("Air Combat/Authoring/Rocks/RIDGE11 - Wide green apron and artifact diagnostics")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode first.");
            Require(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compile/import.");
            Require(SceneManager.sceneCount==1,"open exactly one scene.");
            Require(initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path),"open a saved scene.");
            Require(!initial.isDirty,"save current scene (Ctrl+S).");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)){EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"install RIDGE10 first.");
            Require(!File.Exists(Destination)&&!File.Exists(Destination+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial output exists; inspect first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;
            try
            {
                Require(AssetDatabase.CopyAsset(Source,Destination),"scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var controller=roots.Select(r=>r.GetComponent<Ridge10Comparison>()).Single(r=>r);
                var player=roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);var cheats=player.GetComponent<MissionCheats>();
                Require(cheats&&cheats.enabled&&player.gameObject.activeInHierarchy,"missing review cheats.");
                var oldRoots=new[]{roots.Single(r=>r.name=="RIDGE10 / Variant Control"),roots.Single(r=>r.name=="RIDGE10 / Variant Foothills")};
                var old=oldRoots[1];var mf=old.GetComponent<MeshFilter>();var mr=old.GetComponent<MeshRenderer>();
                Require(mf&&mr&&mf.sharedMesh&&mf.sharedMesh.isReadable&&old.GetComponent<RadarTerrainObstacle>(),"missing saved RIDGE10B.");
                Require(old.transform.position==Vector3.zero&&old.transform.rotation==Quaternion.identity&&old.transform.localScale==Vector3.one,"unexpected world transform.");
                var materials=mr.sharedMaterials;var source=mf.sharedMesh;
                Require(materials.Length>=4&&materials.Length==source.subMeshCount&&materials.All(m=>m)&&materials[2].name.Contains("B3")&&materials[3].name.Contains("Snow"),"expected saved B3 and snow slots; inspect saved RIDGE10B.");
                var floor=roots.Single(r=>r.name=="RIDGE08 / Saved M01 F ground excerpt");
                var ground=floor.GetComponentsInChildren<MeshFilter>(false).Select(f=>new GroundChunk(f)).ToArray();
                Require(ground.Length>0,"no saved ground chunks.");
                var original=Read(source);Adjacency(original);
                var expandedMaterials=materials.ToList();
                var relief=Foothills(original,ground,expandedMaterials);Adjacency(relief);
                // Every source triangle intersecting Y78 must survive verbatim;
                // the new apron and cap must not introduce another intersection.
                bool Section(Face f)=>f.p.Min(v=>v.y)<=78.001f&&f.p.Max(v=>v.y)>78.001f;
                var before=original.Where(Section).ToArray();var after=relief.Where(Section).ToArray();
                Require(before.Length>0&&before.SequenceEqual(after),"Y78 section faces changed.");
                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"Ridge11GreenDivider")),"art folder creation failed.");folder=true;
                var labels=new[]{"Control","Foothills"};var shapes=new[]{original,relief};
                var variants=new Ridge11Comparison.Variant[2];var filters=new MeshFilter[2];
                Object.DestroyImmediate(controller.gameObject);foreach(var r in oldRoots)Object.DestroyImmediate(r);
                for(int i=0;i<2;i++)
                {
                    var palette=i==0?materials:expandedMaterials.ToArray();
                    var mesh=i==0?source:Build(shapes[i],palette.Length,"RIDGE11 / "+labels[i]);
                    if(i!=0)AssetDatabase.CreateAsset(mesh,Art+"/RIDGE11_"+labels[i]+".asset");
                    var ridge=new GameObject("RIDGE11 / Variant "+labels[i]);var filter=ridge.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                    var renderer=ridge.AddComponent<MeshRenderer>();renderer.sharedMaterials=palette;renderer.receiveShadows=true;
                    ridge.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(filter,ridge.transform).Validate("RIDGE11 exterior "+labels[i]);
                    variants[i]=new Ridge11Comparison.Variant{root=ridge,renderer=renderer,baseMaterials=palette};filters[i]=filter;ridge.SetActive(false);
                }
                Require(filters[1].sharedMesh.vertexCount>filters[0].sharedMesh.vertexCount,"no apron geometry added.");
                AssetDatabase.SaveAssets();
                for(int i=0;i<2;i++)
                {
                    var v=variants[i];v.root.SetActive(true);
                    bool exact=TerrainSectionUnion.TryBakeForAuthoring(scene,FlightY,out var edges,out var fill,out int count)&&count==1&&edges.Length>=6&&fill.Length>=3;
                    if(!exact)WallRadarGridBake.Bake(new[]{filters[i]},FlightY,out edges,out fill);
                    Require(edges.Length>=6&&edges.Length%2==0&&fill.Length>=3&&fill.Length%3==0,"invalid radar bake.");
                    v.edges=edges;v.fill=fill;v.radarOnly=!exact;v.root.SetActive(false);
                }
                var props=new SerializedObject(cheats);foreach(string key in new[]{"noClip","tripleSpeed","infiniteAfterburner"})
                {var prop=props.FindProperty(key);Require(prop!=null,"missing cheat "+key);prop.boolValue=true;}
                props.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
                flight.ConfigureReviewName("RIDGE11 / WIDE FOOTHILLS");flight.gameObject.name="RIDGE11 flight session";EditorUtility.SetDirty(flight);
                variants[1].root.SetActive(true);var comparison=new GameObject("RIDGE11 / Comparison controls").AddComponent<Ridge11Comparison>();comparison.Configure(variants,cheats,floor.GetComponentsInChildren<MeshRenderer>(false));EditorUtility.SetDirty(comparison);
                Require(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count(r=>r.enabled&&r.gameObject.activeInHierarchy)==1,"expected one live obstacle.");
                Require(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save isolated review.");saved=true;
                Selection.activeGameObject=variants[1].root;
                Debug.Log("RIDGE11: F6 RIDGE10B, F8 wide apron; same Y78 geometry. 4 bare, F9/F10 collision, F11/F12 diagnostics. Sources unchanged.");
            }
            catch
            {
                if(!saved){if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);if(copied)AssetDatabase.DeleteAsset(Destination);if(folder)AssetDatabase.DeleteAsset(Art);}
                throw;
            }
        }
    }
}
