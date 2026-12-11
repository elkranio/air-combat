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
    // Compare the saved original-snow RIDGE09A against a local foothill-only pass.
    public static class Ridge10Authoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Sandboxes/Ridge09GreenDividerSandbox.unity";
        const string Destination = Base + "Scenes/Sandboxes/Ridge10GreenDividerSandbox.unity";
        const string Parent = Base + "Art/Environment";
        const string Art = Parent + "/Ridge10GreenDivider";
        const float FlightY = 78f;
        static void Require(bool good, string why)
        { if (!good) throw new InvalidOperationException("RIDGE10: " + why); }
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
            public GroundChunk(MeshFilter mf)
            {
                var mr=mf.GetComponent<MeshRenderer>();var mesh=mf.sharedMesh;
                Require(mr&&mesh&&mesh.isReadable,"missing readable saved F chunk.");
                bounds=mr.bounds;p=mesh.vertices;
                for(int i=0;i<p.Length;i++)p[i]=mf.transform.TransformPoint(p[i]);
                triangles=new int[mesh.subMeshCount][];
                for(int i=0;i<triangles.Length;i++)
                {Require(mesh.GetTopology(i)==MeshTopology.Triangles,"nontriangular F tile.");triangles[i]=mesh.GetTriangles(i);}
            }
            public void Sample(float x,float z,ref float height)
            {
                if(x<bounds.min.x-.01f||x>bounds.max.x+.01f||z<bounds.min.z-.01f||z>bounds.max.z+.01f)return;
                foreach(var t in triangles)for(int i=0;i<t.Length;i+=3)
                {
                    Vector3 a=p[t[i]],b=p[t[i+1]],c=p[t[i+2]];
                    if(x<Mathf.Min(a.x,Mathf.Min(b.x,c.x))-.001f||x>Mathf.Max(a.x,Mathf.Max(b.x,c.x))+.001f||
                       z<Mathf.Min(a.z,Mathf.Min(b.z,c.z))-.001f||z>Mathf.Max(a.z,Mathf.Max(b.z,c.z))+.001f)continue;
                    float ux=b.x-a.x,uz=b.z-a.z,vx=c.x-a.x,vz=c.z-a.z,dx=x-a.x,dz=z-a.z;
                    float den=ux*vz-uz*vx;if(Mathf.Abs(den)<1e-8f)continue;
                    float u=(dx*vz-dz*vx)/den,v=(ux*dz-uz*dx)/den;
                    if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                    height=Mathf.Max(height,a.y+(b.y-a.y)*u+(c.y-a.y)*v);
                }
            }
        }
        // Broad, nonperiodic green lobes. Never touch a vertex shared with
        // stone, snow, a buried wall, or any face reaching the flight band.
        static readonly float[,] Lobes = {
            {-121,-110,28,52,29,25},{-21,-120,-17,48,29,29},{61,-116,28,55,31,23},
            {-180,91,-40,48,32,24},{-60,115,17,50,31,30},{99,113,-32,53,32,27}
        };
        static List<Face> Foothills(List<Face> source,GroundChunk[] ground)
        {
            var incident=new Dictionary<(int,int,int),List<int>>();
            var points=new Dictionary<(int,int,int),Vector3>();
            for(int i=0;i<source.Count;i++)foreach(var p in source[i].p)
            {
                var key=Key(p);if(!incident.TryGetValue(key,out var list)){list=new List<int>();incident.Add(key,list);points.Add(key,p);}
                list.Add(i);
            }
            var eligible=source.Select(f=>f.slot!=2&&f.slot!=3&&f.Normal.y>0&&f.p.All(p=>p.y<70f)).ToArray();
            var moves=new Dictionary<(int,int,int),Vector3>();float maxLift=0f;
            foreach(var pair in incident)
            {
                if(pair.Value.Any(i=>!eligible[i]))continue;
                var p=points[pair.Key];float h=float.NegativeInfinity;
                foreach(var chunk in ground)chunk.Sample(p.x,p.z,ref h);
                Require(!float.IsNaN(h)&&!float.IsInfinity(h)&&h<68f,"missing/unsafe ground sample at "+p);
                float lift=0f;
                for(int j=0;j<Lobes.GetLength(0);j++)
                {
                    float x=p.x-Lobes[j,0],z=p.z-Lobes[j,1],a=Lobes[j,2]*Mathf.Deg2Rad;
                    float u=x*Mathf.Cos(a)+z*Mathf.Sin(a),v=-x*Mathf.Sin(a)+z*Mathf.Cos(a);
                    float w=Mathf.Pow(Mathf.Max(0,1-Mathf.Pow(u/Lobes[j,3],2)-Mathf.Pow(v/Lobes[j,4],2)),1.25f);
                    lift=Mathf.Max(lift,w*Mathf.Min(17f,Mathf.Max(0,h+Lobes[j,5]-p.y)));
                }
                float target=Mathf.Min(68f,p.y+lift);
                if(target-p.y<.75f)continue;
                maxLift=Mathf.Max(maxLift,target-p.y);p.y=target;moves.Add(pair.Key,p);
            }
            Require(moves.Count>=4,"too few safe foothill control points.");
            var output=new List<Face>();int changed=0;
            for(int i=0;i<source.Count;i++)
            {
                var f=source[i];var p=f.p.Select(v=>moves.TryGetValue(Key(v),out var q)?q:v).ToArray();
                if(p.SequenceEqual(f.p)){output.Add(f);continue;}
                Require(eligible[i]&&p.All(v=>v.y<70f),"foothill edit reached protected face.");
                var n=Vector3.Cross(p[1]-p[0],p[2]-p[0]);Require(n.y>0&&n.sqrMagnitude>1e-10f,"invalid foothill triangle.");n.Normalize();
                output.Add(new Face(p,new[]{n,n,n},f.slot));changed++;
            }
            Debug.Log($"RIDGE10: {moves.Count} moved green vertices, {changed}/{source.Count} affected faces, max lift {maxLift:F2}; all changed faces below Y70. XZ, rock, snow, toe and Y78 section unchanged.");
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
        [MenuItem("Air Combat/Authoring/Rocks/RIDGE10 - Green foothill relief comparison")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode first.");
            Require(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compile/import.");
            Require(SceneManager.sceneCount==1,"open exactly one scene.");
            Require(initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path),"open a saved scene.");
            Require(!initial.isDirty,"save current scene (Ctrl+S).");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)){EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"install RIDGE09 first.");
            Require(!File.Exists(Destination)&&!File.Exists(Destination+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial output exists; inspect first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;
            try
            {
                Require(AssetDatabase.CopyAsset(Source,Destination),"scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var controller=roots.Select(r=>r.GetComponent<Ridge09Comparison>()).Single(r=>r);
                var player=roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);var cheats=player.GetComponent<MissionCheats>();
                Require(cheats&&cheats.enabled&&player.gameObject.activeInHierarchy,"missing review cheats.");
                var oldRoots=new[]{roots.Single(r=>r.name=="RIDGE09 / Variant OriginalSnow"),roots.Single(r=>r.name=="RIDGE09 / Variant SummitCaps"),roots.Single(r=>r.name=="RIDGE09 / Variant ValleyTongues")};
                var old=oldRoots[0];var mf=old.GetComponent<MeshFilter>();var mr=old.GetComponent<MeshRenderer>();
                Require(mf&&mr&&mf.sharedMesh&&mf.sharedMesh.isReadable&&old.GetComponent<RadarTerrainObstacle>(),"missing saved RIDGE09A.");
                Require(old.transform.position==Vector3.zero&&old.transform.rotation==Quaternion.identity&&old.transform.localScale==Vector3.one,"unexpected world transform.");
                var materials=mr.sharedMaterials;var source=mf.sharedMesh;
                Require(materials.Length>=4&&materials.Length==source.subMeshCount&&materials.All(m=>m)&&materials[2].name.Contains("B3")&&materials[3].name.Contains("Snow"),"expected saved B3 and snow slots; inspect saved RIDGE09A.");
                var floor=roots.Single(r=>r.name=="RIDGE08 / Saved M01 F ground excerpt");
                var ground=floor.GetComponentsInChildren<MeshFilter>(false).Select(f=>new GroundChunk(f)).ToArray();
                Require(ground.Length>0,"no saved ground chunks.");
                var original=Read(source);Adjacency(original);
                var relief=Foothills(original,ground);Adjacency(relief);
                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"Ridge10GreenDivider")),"art folder creation failed.");folder=true;
                var labels=new[]{"Control","Foothills"};var shapes=new[]{original,relief};
                var variants=new Ridge10Comparison.Variant[2];var filters=new MeshFilter[2];
                Object.DestroyImmediate(controller.gameObject);foreach(var r in oldRoots)Object.DestroyImmediate(r);
                for(int i=0;i<2;i++)
                {
                    var mesh=i==0?source:Build(shapes[i],materials.Length,"RIDGE10 / "+labels[i]);
                    if(i!=0)AssetDatabase.CreateAsset(mesh,Art+"/RIDGE10_"+labels[i]+".asset");
                    var ridge=new GameObject("RIDGE10 / Variant "+labels[i]);var filter=ridge.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                    var renderer=ridge.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;renderer.receiveShadows=true;
                    ridge.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(filter,ridge.transform).Validate("RIDGE10 exterior "+labels[i]);
                    variants[i]=new Ridge10Comparison.Variant{root=ridge,renderer=renderer,baseMaterials=materials};filters[i]=filter;ridge.SetActive(false);
                }
                Require(filters[0].sharedMesh.vertexCount==filters[1].sharedMesh.vertexCount,"vertex count changed.");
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
                flight.ConfigureReviewName("RIDGE10 / GREEN FOOTHILLS");flight.gameObject.name="RIDGE10 flight session";EditorUtility.SetDirty(flight);
                variants[1].root.SetActive(true);var comparison=new GameObject("RIDGE10 / Comparison controls").AddComponent<Ridge10Comparison>();comparison.Configure(variants,cheats);EditorUtility.SetDirty(comparison);
                Require(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count(r=>r.enabled&&r.gameObject.activeInHierarchy)==1,"expected one live obstacle.");
                Require(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save isolated review.");saved=true;
                Selection.activeGameObject=variants[1].root;
                Debug.Log("RIDGE10: F6 exact RIDGE09A, F8 foothill relief; same Y78 geometry. 4 bare, F9/F10 collision. Sources unchanged.");
            }
            catch
            {
                if(!saved){if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);if(copied)AssetDatabase.DeleteAsset(Destination);if(folder)AssetDatabase.DeleteAsset(Art);}
                throw;
            }
        }
    }
}
