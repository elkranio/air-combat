using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Disposable visual comparison. Never edit the accepted reference or F banks.
    public static partial class RidgeTreesAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Sandboxes/RidgeAcceptedGreenDividerSandbox.unity";
        const string Destination = Base + "Scenes/Sandboxes/RidgePolishTreesSandbox.unity";
        const string Parent = Base + "Art/Environment";
        const string Art = Parent + "/RidgePolishTrees";
        const string Locked = Base + "Art/Phase01VisualLock/";
        static void Require(bool good, string why)
        { if (!good) throw new InvalidOperationException("RIDGE_POLISH01: " + why); }

        struct Face
        {
            public Vector3 a,b,c,n;
            public bool green, ridge;
            public int slot;
            public Face(Vector3 a,Vector3 b,Vector3 c,bool green,bool ridge,int slot=0)
            { this.a=a;this.b=b;this.c=c;this.green=green;this.ridge=ridge;this.slot=slot;n=Vector3.Cross(b-a,c-a).normalized; }
        }
        sealed class Surface
        {
            readonly Dictionary<Vector2Int,List<Face>> bins = new Dictionary<Vector2Int,List<Face>>();
            static Vector2Int Key(float x,float z) => new Vector2Int(Mathf.FloorToInt(x/20f),Mathf.FloorToInt(z/20f));
            public void Add(MeshFilter f,bool ridge)
            {
                var mesh=f.sharedMesh;var mr=f.GetComponent<MeshRenderer>();
                Require(mesh&&mesh.isReadable&&mr&&mesh.subMeshCount==mr.sharedMaterials.Length,"invalid saved surface "+f.name);
                var p=mesh.vertices.Select(f.transform.TransformPoint).ToArray();var mats=mr.sharedMaterials;
                for(int s=0;s<mesh.subMeshCount;s++)
                {
                    bool green=ridge?s!=2&&s!=3:(mats[s]&&(mats[s].name.IndexOf("Meadow",StringComparison.OrdinalIgnoreCase)>=0||mats[s].name.IndexOf("Grass",StringComparison.OrdinalIgnoreCase)>=0));
                    var t=mesh.GetTriangles(s);
                    for(int i=0;i<t.Length;i+=3)
                    {
                        var face=new Face(p[t[i]],p[t[i+1]],p[t[i+2]],green,ridge);
                        if(face.n.y<=.00001f)continue;
                        var lo=Vector3.Min(face.a,Vector3.Min(face.b,face.c));var hi=Vector3.Max(face.a,Vector3.Max(face.b,face.c));
                        if(hi.x< -290||lo.x>290||hi.z< -210||lo.z>210)continue;
                        var l=Key(lo.x,lo.z);var h=Key(hi.x,hi.z);
                        for(int x=l.x;x<=h.x;x++)for(int z=l.y;z<=h.y;z++)
                        {var k=new Vector2Int(x,z);if(!bins.TryGetValue(k,out var list))bins.Add(k,list=new List<Face>());list.Add(face);}
                    }
                }
            }
            public bool Sample(Vector2 p,out float y,out Face selected)
            {
                y=float.NegativeInfinity;selected=default;
                if(!bins.TryGetValue(Key(p.x,p.y),out var list))return false;
                foreach(var f in list)
                {
                    var u=f.b-f.a;var v=f.c-f.a;float d=u.x*v.z-u.z*v.x;
                    if(Mathf.Abs(d)<1e-6f)continue;
                    float x=p.x-f.a.x,z=p.y-f.a.z,b=(x*v.z-z*v.x)/d,c=(u.x*z-u.z*x)/d;
                    if(b<-.00001f||c<-.00001f||b+c>1.00001f)continue;
                    float h=f.a.y+b*u.y+c*v.y;
                    if(h>y+1e-4f||(Mathf.Abs(h-y)<=1e-4f&&!f.green)){y=h;selected=f;}
                }
                return !float.IsNegativeInfinity(y);
            }
            public bool Seat(Vector2 p,float radius,out float y,out bool onRidge)
            {
                onRidge=false;
                if(!Sample(p,out y,out var f)||!f.green||f.n.y<.85f||y>47f)return false;
                onRidge=f.ridge;
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.PI/4f;var q=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                    if(!Sample(q,out float h,out var g)||!g.green||g.n.y<.70f||Mathf.Abs(h-y)>radius*.75f+.3f)return false;
                }
                return true;
            }
        }
        sealed class Specimen
        {
            public Face[] faces;public float height,radius;
        }
        static Specimen[] Pines()
        {
            // Same bark-run extraction as the production F SectorNatureAuthoring.
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Locked+"Meshes/North_ridge_woodland.asset");
            Require(mesh&&mesh.isReadable&&mesh.subMeshCount==6,"locked woodland source missing or changed.");
            var bark=mesh.GetTriangles(5).Distinct().OrderBy(i=>i).ToArray();Require(bark.Length>0,"no bark indices.");
            var starts=new List<int>{bark[0]};for(int i=1;i<bark.Length;i++)if(bark[i]!=bark[i-1]+1)starts.Add(bark[i]);starts.Add(mesh.vertexCount);
            var verts=mesh.vertices;var sub=Enumerable.Range(0,6).Select(i=>mesh.GetTriangles(i)).ToArray();var result=new List<Specimen>();
            for(int i=0;i+1<starts.Count&&result.Count<3;i++)
            {
                int lo=starts[i],hi=starts[i+1];var v=verts.Skip(lo).Take(hi-lo).ToArray();
                var origin=new Vector3((v.Min(p=>p.x)+v.Max(p=>p.x))*.5f,v.Min(p=>p.y),(v.Min(p=>p.z)+v.Max(p=>p.z))*.5f);
                var faces=new List<Face>();var counts=new int[6];
                for(int s=0;s<6;s++)for(int j=0;j<sub[s].Length;j+=3)
                {
                    int a=sub[s][j],b=sub[s][j+1],c=sub[s][j+2];if(a<lo||a>=hi||b<lo||b>=hi||c<lo||c>=hi)continue;
                    faces.Add(new Face(verts[a]-origin,verts[b]-origin,verts[c]-origin,false,false,s));counts[s]++;
                }
                if(!counts.SequenceEqual(new[]{12,30,18,0,0,16}))continue;
                float height=faces.Max(f=>Mathf.Max(f.a.y,Mathf.Max(f.b.y,f.c.y)));
                float radius=faces.SelectMany(f=>new[]{f.a,f.b,f.c}).Max(p=>new Vector2(p.x,p.z).magnitude);
                Require(height>0&&radius>0,"invalid tree bounds.");result.Add(new Specimen{faces=faces.ToArray(),height=height,radius=radius});
            }
            Require(result.Count==3,"could not extract three approved F pine specimens.");return result.ToArray();
        }
        struct Candidate { public Vector2 p;public float y,score;public bool ridge; }
        struct Tree { public Vector2 p;public float y,scale,yaw;public Specimen art; }
        static List<Tree>[] Place(Surface surface,Specimen[] art)
        {
            // Five south groups, two north groups. Keep X ends free of decoration.
            float[] xs={-178,-91,-9,80,169,-112,96};int[] counts={4,5,4,5,4,5,5};
            var random=new System.Random(71031);var all=new List<Tree>();var groups=new List<Tree>[xs.Length];
            // Conservative footprint derived from the tallest allowed specimen scale.
            float clearance=art.Max(a=>a.radius*10.5f/a.height)+.4f;
            Require(clearance<8f,"unexpectedly wide pine specimen.");
            float spacing=Mathf.Max(6f,clearance*1.6f);
            for(int k=0;k<xs.Length;k++)
            {
                int side=k<5?-1:1;var candidates=new List<Candidate>();
                for(int dx=-29;dx<=29;dx+=3)for(int z=45;z<=159;z+=3)
                {
                    var p=new Vector2(xs[k]+dx,side*z);
                    if(!surface.Seat(p,clearance,out float y,out bool ridge))continue;
                    // Prefer actual foothills, then nearby safe meadow. Avoid a uniform row.
                    float target=98+new[]{-5,11,-11,13,-4,9,-12}[k];
                    candidates.Add(new Candidate{p=p,y=y,ridge=ridge,score=(ridge?20:0)-Mathf.Abs(dx)*.42f-Mathf.Abs(z-target)*.25f+(float)random.NextDouble()*4f});
                }
                List<Candidate> chosen=null;
                foreach(var center in candidates.OrderByDescending(c=>c.score).Take(100))
                {
                    var trial=new List<Candidate>{center};
                    if(all.Any(t=>(t.p-center.p).magnitude<spacing))continue;
                    foreach(var c in candidates.Where(c=>(c.p-center.p).magnitude<19f).OrderByDescending(c=>c.score+(float)random.NextDouble()*12f))
                    {
                        if(trial.Any(t=>(t.p-c.p).magnitude<spacing)||all.Any(t=>(t.p-c.p).magnitude<spacing))continue;
                        trial.Add(c);if(trial.Count==counts[k])break;
                    }
                    if(trial.Count==counts[k]){chosen=trial;break;}
                }
                Require(chosen!=null,"no safe cluster "+(k+1)+"; source unchanged. Inspect the saved surface.");
                var group=new List<Tree>();foreach(var c in chosen)
                {
                    var model=art[random.Next(art.Length)];
                    float height=(random.NextDouble()<.2?9f:6.8f)*Mathf.Lerp(.85f,1.15f,(float)random.NextDouble());
                    Require(c.y+height<60f,"tree exceeds decorative altitude cap.");
                    group.Add(new Tree{p=c.p,y=c.y-.22f,scale=height/model.height,yaw=(float)random.NextDouble()*360f,art=model});
                }
                groups[k]=group;all.AddRange(group);
                Debug.Log($"RIDGE_POLISH01 group {k+1}: {group.Count} trees; {chosen.Count(c=>c.ridge)} on ridge surface; roots Y {group.Min(t=>t.y):F1}..{group.Max(t=>t.y):F1}");
            }
            Require(all.Count==32,"unexpected tree count.");return groups;
        }
        static Mesh Build(List<Tree> group,Vector3 origin,string name)
        {
            var p=new List<Vector3>();var n=new List<Vector3>();var slots=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            foreach(var tree in group)
            {
                var q=Quaternion.Euler(0,tree.yaw,0);var root=new Vector3(tree.p.x,tree.y,tree.p.y)-origin;
                foreach(var f in tree.art.faces)
                {
                    int s=f.slot==5?3:f.slot;int start=p.Count;slots[s].AddRange(new[]{start,start+1,start+2});
                    p.Add(root+q*(f.a*tree.scale));p.Add(root+q*(f.b*tree.scale));p.Add(root+q*(f.c*tree.scale));var normal=q*f.n;n.Add(normal);n.Add(normal);n.Add(normal);
                }
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(p);mesh.SetNormals(n);mesh.subMeshCount=4;
            for(int s=0;s<4;s++)mesh.SetTriangles(slots[s],s,false);mesh.RecalculateBounds();return mesh;
        }
        [MenuItem("Air Combat/Authoring/Rocks/RIDGE_POLISH01 - Pine clusters")]
        public static void Install()
        {
            var initial=SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode,"exit Play Mode first.");
            Require(!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"compile/import in progress.");
            Require(SceneManager.sceneCount==1&&initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path)&&!initial.isDirty,"open one clean saved scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination)){EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);return;}
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source),"install RIDGE_ACCEPT01 first.");
            Require(!File.Exists(Destination)&&!File.Exists(Destination+".meta")&&!Directory.Exists(Art)&&!File.Exists(Art+".meta"),"partial output exists; inspect first.");
            bool copied=false,folder=false,saved=false;string previous=initial.path;
            try
            {
                Require(AssetDatabase.CopyAsset(Source,Destination),"scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();
                var ridge=roots.Single(r=>r.name=="RIDGE / Accepted 09A");var mf=ridge.GetComponent<MeshFilter>();var mr=ridge.GetComponent<MeshRenderer>();var rock=ridge.GetComponent<RadarTerrainObstacle>();
                Require(mf&&mr&&rock&&mf.sharedMesh&&mf.sharedMesh.vertexCount==2304&&mf.sharedMesh.subMeshCount==5,"unexpected accepted ridge.");
                var floor=roots.Single(r=>r.name.EndsWith(" / Saved M01 F ground excerpt",StringComparison.Ordinal));
                var surface=new Surface();foreach(var f in floor.GetComponentsInChildren<MeshFilter>(false))surface.Add(f,false);surface.Add(mf,true);
                var specimens=Pines();var groups=Place(surface,specimens);
                Require(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"RidgePolishTrees")),"art folder creation failed.");folder=true;
                // Independent mutable ridge assets; the original snapshot is rebound below.
                var mesh=mf.sharedMesh;string meshPath=Art+"/Ridge.asset";
                Require(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(mesh),meshPath),"ridge copy failed.");
                mf.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                Require(mf.sharedMesh&&mf.sharedMesh.vertices.SequenceEqual(mesh.vertices)&&mf.sharedMesh.normals.SequenceEqual(mesh.normals),"ridge copy mismatch.");
                for(int s=0;s<5;s++)Require(mf.sharedMesh.GetTriangles(s).SequenceEqual(mesh.GetTriangles(s)),"ridge index mismatch.");
                var materials=mr.sharedMaterials;for(int s=0;s<materials.Length;s++)
                {string path=Art+"/RidgeSlot_"+s+".mat";Require(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(materials[s]),path),"ridge material copy failed.");materials[s]=AssetDatabase.LoadAssetAtPath<Material>(path);}
                mr.sharedMaterials=materials;
                var names=new[]{"000_PineDeep__VISUAL02_.mat","001_Pine__VISUAL02_.mat","002_PineTip__VISUAL02_.mat","005_Bark__VISUAL02_.mat"};
                var palette=names.Select(n=>AssetDatabase.LoadAssetAtPath<Material>(Locked+"Materials/"+n)).ToArray();Require(palette.All(m=>m),"missing locked pine palette.");
                var grove=new GameObject("RIDGE_POLISH01 / Pine groups (visual only)");
                for(int i=0;i<groups.Length;i++)
                {
                    var group=groups[i];var origin=new Vector3(group.Average(t=>t.p.x),0,group.Average(t=>t.p.y));string label="PineGroup_"+(i+1).ToString("D2");
                    var baked=Build(group,origin,label);AssetDatabase.CreateAsset(baked,Art+"/"+label+".asset");
                    var g=new GameObject(label);g.transform.SetParent(grove.transform,false);g.transform.position=origin;
                    g.AddComponent<MeshFilter>().sharedMesh=baked;var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterials=palette;renderer.receiveShadows=true;renderer.shadowCastingMode=ShadowCastingMode.On;
                }
                Require(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count()==1,"unexpected obstacle count.");
                AssetDatabase.SaveAssets();
                var snap=roots.SelectMany(r=>r.GetComponentsInChildren<WallRadarSnapshot>(true)).Single();
                Require(TerrainSectionUnion.TryBakeForAuthoring(scene,78f,out var edges,out var fill,out int count)&&count==1,"exact radar rebake failed.");
                using(var old=new SerializedObject(snap))
                {
                    // Source geometry is identical: do not accept a changed outline/fill count.
                    Require(old.FindProperty("edges").arraySize==edges.Length&&old.FindProperty("fill").arraySize==fill.Length,"radar count changed.");
                }
                snap.Configure(78f,edges,fill,new[]{rock},new[]{mf},false);EditorUtility.SetDirty(snap);
                var review=new GameObject("RIDGE_POLISH01 / Trees comparison").AddComponent<RidgeTreesReview>();review.Configure(grove);
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);flight.ConfigureReviewName("RIDGE / TREES ONLY");EditorUtility.SetDirty(flight);
                Require(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save derived scene.");saved=true;
                Selection.activeGameObject=grove;Debug.Log("RIDGE_POLISH01: 7 groups / 32 approved pine specimens / 2432 tree triangles. F6 bare, F8 trees. No tree gameplay collision; accepted source unchanged.");
            }
            catch
            {
                if(!saved){if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);if(copied)AssetDatabase.DeleteAsset(Destination);if(folder)AssetDatabase.DeleteAsset(Art);}
                throw;
            }
        }
    }
}
