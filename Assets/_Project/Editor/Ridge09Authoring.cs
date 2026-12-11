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
    // Derive from the exact SAVED RIDGE08 Polish mesh. One local east-tip bevel;
    // all three snow studies have identical positions, normals and collision.
    public static class Ridge09Authoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Sandboxes/Ridge08GreenDividerSandbox.unity";
        const string Destination = Base + "Scenes/Sandboxes/Ridge09GreenDividerSandbox.unity";
        const string Parent = Base + "Art/Environment";
        const string Art = Parent + "/Ridge09GreenDivider";
        const float FlightY = 78f;
        static void Require(bool good, string why)
        { if (!good) throw new InvalidOperationException("RIDGE09: " + why); }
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
        // Canonical RIDGE05C vertex 50 is the untouched terminal north-east needle
        // at X200/Z95.2. Do not select by height, which varies with local ground.
        static List<Face> Tip(List<Face> source)
        {
            var candidates=source.SelectMany(f=>f.p).Where(p=>Mathf.Abs(p.x-200f)<.002f&&Mathf.Abs(p.z-95.2f)<.002f).Distinct().ToArray();
            Require(candidates.Length==1,"cannot uniquely locate east terminal apex (canonical vertex 50).");
            var apex=candidates[0];var key=Key(apex);
            var fan=source.Where(f=>f.p.Any(p=>Key(p)==key)).ToArray();
            var neighbors=fan.SelectMany(f=>f.p).Where(p=>Key(p)!=key).GroupBy(Key).Select(g=>g.First()).ToArray();
            Require(fan.Length==6&&neighbors.Length==6&&fan.All(f=>f.Normal.y>0&&f.slot==2),"east-tip fan differs from saved source.");
            float Tilt(Vector3 p)=>.24f*(p.x-apex.x)-.16f*(p.z-apex.z);
            float gap=neighbors.Min(p=>apex.y+Tilt(p)-p.y);
            float drop=Mathf.Min(12f,gap*.72f);
            Require(drop>=4f,"terminal summit has insufficient safe cut margin.");
            var center=apex;center.y-=drop;
            var ring=new Dictionary<(int,int,int),Vector3>();
            foreach(var p in neighbors)
            {
                float t=drop/(apex.y+Tilt(p)-p.y);Require(t>0&&t<1,"bad cut edge.");
                var q=Vector3.LerpUnclamped(apex,p,t);
                // The only removed volume is on the terminal end, outside the
                // central protected region; an end pass can open, never close.
                Require(q.x>180.5f&&q.y<apex.y,"cut escaped terminal apex.");ring.Add(Key(p),q);
            }
            var output=new List<Face>();
            void Emit(Vector3 a,Vector3 b,Vector3 c,Vector3 normal,int slot)
            {
                var cross=Vector3.Cross(b-a,c-a);Require(cross.sqrMagnitude>4e-10f&&cross.y>0,"invalid upper cut triangle.");
                output.Add(new Face(new[]{a,b,c},new[]{normal,normal,normal},slot));
            }
            foreach(var f in source)
            {
                int k=Array.FindIndex(f.p,p=>Key(p)==key);
                if(k<0){output.Add(f);continue;}
                var b=f.p[(k+1)%3];var c=f.p[(k+2)%3];var u=ring[Key(b)];var v=ring[Key(c)];
                Emit(u,b,c,f.n[0],f.slot);Emit(u,c,v,f.n[0],f.slot);
                Emit(center,u,v,Vector3.Cross(u-center,v-center).normalized,f.slot);
            }
            Debug.Log($"RIDGE09: terminal apex Y{apex.y:F2} -> Y{center.y:F2}, ring minimum Y{ring.Values.Min(p=>p.y):F2}. Six source faces split; {source.Count-6} untouched. End section may shrink if cut crosses Y78; central section unchanged.");
            return output;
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
        static bool[] Snow(List<Face> faces,List<int>[] adj,int mode)
        {
            if(mode==0)return faces.Select(f=>f.slot==3).ToArray();
            var eligible=faces.Select(f=>(f.slot==2||f.slot==3)&&f.Normal.y>0).ToArray();
            var center=faces.Select(f=>f.Center).ToArray();var normal=faces.Select(f=>f.Normal).ToArray();
            var line=new float[faces.Count];var hollow=new float[faces.Count];
            float G(float x,float c,float w)=>Mathf.Exp(-Mathf.Pow((x-c)/w,2f));
            for(int i=0;i<faces.Count;i++)if(eligible[i])
            {
                var p=center[i];
                // Highest western mass gets the largest cap; middle/eastern
                // main peaks smaller ones; low terminal needles stay bare.
                float summit=145f-5f*G(p.x,-8f,58f)-5f*G(p.x,150f,42f)+4f*G(p.x,-145f,48f);
                float lee=Mathf.Clamp(p.z/65f,-1f,1f);
                line[i]=summit-3f*lee;
                foreach(int j in adj[i])foreach(var q in faces[j].p)
                {
                    var d=q-p;float length=d.magnitude;
                    if(length>.01f)hollow[i]=Mathf.Max(hollow[i],Vector3.Dot(normal[i],d)/length);
                }
            }
            // Match coverage by actual surface area, not triangle count. A small
            // common snowline offset compensates for ground-dependent seating.
            // Every candidate still grows via adjacent faces and slope/hollows.
            var areas=faces.Select(f=>f.Area).ToArray();
            float target=faces.Where(f=>f.slot==3).Sum(f=>f.Area)*(mode==1?.68f:1.13f);
            bool[] Grow(float offset)
            {
                var snow=new bool[faces.Count];
                for(int i=0;i<faces.Count;i++)snow[i]=eligible[i]&&center[i].y>=line[i]+offset&&normal[i].y>=.26f;
                int rounds=mode==1?2:4;
                for(int k=0;k<rounds;k++)
                {
                    var next=(bool[])snow.Clone();
                    for(int i=0;i<faces.Count;i++)if(eligible[i]&&!snow[i]&&adj[i].Any(j=>snow[j]))
                    {
                        var p=center[i];float y=normal[i].y;
                        float valley=Mathf.Clamp01(hollow[i]*3.5f);
                        float allowance=mode==1?11f:13f+17f*valley+6f*Mathf.Clamp01(y);
                        float slope=mode==1?.40f:.33f;
                        if(y>=slope&&p.y>=Mathf.Max(105f,line[i]+offset-allowance))next[i]=true;
                    }
                    snow=next;
                }
                var visited=new HashSet<int>();
                for(int i=0;i<snow.Length;i++)if(snow[i]&&visited.Add(i))
                {
                    var component=new List<int>{i};var queue=new Queue<int>();queue.Enqueue(i);
                    while(queue.Count>0)foreach(int j in adj[queue.Dequeue()])if(snow[j]&&visited.Add(j)){component.Add(j);queue.Enqueue(j);}
                    if(component.Count<3)foreach(int j in component)snow[j]=false;
                }
                return snow;
            }
            float lo=-25f,hi=30f,bestError=float.PositiveInfinity;bool[] best=null;
            for(int k=0;k<14;k++)
            {
                float offset=(lo+hi)*.5f;var candidate=Grow(offset);
                float area=0f;for(int i=0;i<candidate.Length;i++)if(candidate[i])area+=areas[i];
                float error=Mathf.Abs(area-target);
                if(error<bestError){bestError=error;best=candidate;}
                if(area>target)lo=offset;else hi=offset;
            }
            Require(best!=null&&best.Count(v=>v)>=12&&bestError<target*.25f,"snow mask outside useful comparison area.");
            return best;
        }
        static Mesh Build(List<Face> faces,bool[] snow,int slots,string name)
        {
            var p=new List<Vector3>();var n=new List<Vector3>();var sub=Enumerable.Range(0,slots).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<faces.Count;i++)
            {
                var f=faces[i];int slot=f.slot;if(slot==2||slot==3)slot=snow[i]?3:2;
                for(int k=0;k<3;k++){sub[slot].Add(p.Count);p.Add(f.p[k]);n.Add(f.n[k]);}
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(p);mesh.SetNormals(n);mesh.subMeshCount=slots;
            for(int i=0;i<slots;i++)mesh.SetTriangles(sub[i],i,false);mesh.RecalculateBounds();return mesh;
        }
        [MenuItem("Air Combat/Authoring/Rocks/RIDGE09 - Terminal tip and snow comparison")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode first.");
            Require(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"wait for compile/import.");
            Require(SceneManager.sceneCount==1,"open exactly one scene.");
            Require(initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path),"open a saved scene.");
            Require(!initial.isDirty,"save current scene (Ctrl+S).");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)){EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"install RIDGE08 first.");
            Require(!File.Exists(Destination)&&!File.Exists(Destination+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial output exists; inspect first.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;
            try
            {
                Require(AssetDatabase.CopyAsset(Source,Destination),"scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);
                var controller=roots.Select(r=>r.GetComponent<Ridge08Comparison>()).Single(r=>r);
                var player=roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);var cheats=player.GetComponent<MissionCheats>();
                Require(cheats&&cheats.enabled&&player.gameObject.activeInHierarchy,"missing review cheats.");
                var oldRoots=new[]{roots.Single(r=>r.name=="RIDGE08 / Variant Control"),roots.Single(r=>r.name=="RIDGE08 / Variant Polish")};
                var old=oldRoots[1];var mf=old.GetComponent<MeshFilter>();var mr=old.GetComponent<MeshRenderer>();
                Require(mf&&mr&&mf.sharedMesh&&mf.sharedMesh.isReadable&&old.GetComponent<RadarTerrainObstacle>(),"missing saved RIDGE08 Polish.");
                Require(old.transform.position==Vector3.zero&&old.transform.rotation==Quaternion.identity&&old.transform.localScale==Vector3.one,"unexpected world transform.");
                var materials=mr.sharedMaterials;var source=mf.sharedMesh;
                Require(materials.Length>=4&&materials.Length==source.subMeshCount&&materials.All(m=>m)&&materials[2].name.Contains("B3")&&materials[3].name.Contains("Snow"),"expected saved B3 and snow slots; inspect saved RIDGE08.");
                var faces=Tip(Read(source));var adj=Adjacency(faces);
                var masks=Enumerable.Range(0,3).Select(i=>Snow(faces,adj,i)).ToArray();
                Require(masks[1].Where((v,i)=>v!=masks[2][i]).Count()>=5,"new snow studies too similar.");
                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"Ridge09GreenDivider")),"art folder creation failed.");folder=true;
                var labels=new[]{"OriginalSnow","SummitCaps","ValleyTongues"};
                var variants=new Ridge09Comparison.Variant[3];var filters=new MeshFilter[3];
                Object.DestroyImmediate(controller.gameObject);foreach(var r in oldRoots)Object.DestroyImmediate(r);
                for(int i=0;i<3;i++)
                {
                    var mesh=Build(faces,masks[i],materials.Length,"RIDGE09 / "+labels[i]);AssetDatabase.CreateAsset(mesh,Art+"/RIDGE09_"+labels[i]+".asset");
                    var ridge=new GameObject("RIDGE09 / Variant "+labels[i]);var filter=ridge.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                    var renderer=ridge.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;renderer.receiveShadows=true;
                    ridge.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(filter,ridge.transform).Validate("RIDGE09 exterior "+labels[i]);
                    variants[i]=new Ridge09Comparison.Variant{root=ridge,renderer=renderer,baseMaterials=materials};filters[i]=filter;ridge.SetActive(false);
                    float area=faces.Where((f,j)=>masks[i][j]).Sum(f=>f.Area);
                    Debug.Log($"RIDGE09: {labels[i]} {masks[i].Count(v=>v)} snow triangles; area {area:F0}; {faces.Count} total triangles.");
                }
                // All positions and normals identical; only slots 2/3 differ.
                for(int i=1;i<3;i++)Require(filters[0].sharedMesh.vertices.SequenceEqual(filters[i].sharedMesh.vertices)&&filters[0].sharedMesh.normals.SequenceEqual(filters[i].sharedMesh.normals),"snow changed geometry.");
                AssetDatabase.SaveAssets();
                for(int i=0;i<3;i++)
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
                flight.ConfigureReviewName("RIDGE09 / TIP AND SNOW");flight.gameObject.name="RIDGE09 flight session";EditorUtility.SetDirty(flight);
                variants[2].root.SetActive(true);var comparison=new GameObject("RIDGE09 / Comparison controls").AddComponent<Ridge09Comparison>();comparison.Configure(variants,cheats);EditorUtility.SetDirty(comparison);
                Require(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count(r=>r.enabled&&r.gameObject.activeInHierarchy)==1,"expected one live obstacle.");
                Require(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save isolated review.");saved=true;
                Selection.activeGameObject=variants[2].root;
                Debug.Log("RIDGE09: F6 original snow, F7 summit caps, F8 valley tongues; identical tip-fixed geometry. 4 bare, F9/F10 collision. Sources unchanged.");
            }
            catch
            {
                if(!saved){if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);if(copied)AssetDatabase.DeleteAsset(Destination);if(folder)AssetDatabase.DeleteAsset(Art);}
                throw;
            }
        }
    }
}
