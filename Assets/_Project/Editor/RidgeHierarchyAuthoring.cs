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
    // Reuse the actual POLISH01 surface query and approved pine specimens.
    // No changes to the earlier installer other than its partial declaration.
    public static partial class RidgeTreesAuthoring
    {
        const string HierarchyScene = Base + "Scenes/Sandboxes/RidgePolishHierarchySandbox.unity";
        const string HierarchyArt = Parent + "/RidgePolishHierarchy";
        const float ReliefLimit = 3.2f;
        static void HRequire(bool good,string why)
        { if(!good)throw new InvalidOperationException("RIDGE_POLISH02: "+why); }

        sealed class ReliefFace
        {
            public Vector3[] p,n;
            public int slot;
            public bool eligible;
        }
        sealed class ReliefEdge
        {
            public readonly List<(ReliefFace face,int edge)> uses = new List<(ReliefFace,int)>();
            public bool split;
            public Vector3 point;
            public float cut;
        }
        static Vector3Int RKey(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x*1000),Mathf.RoundToInt(p.y*1000),Mathf.RoundToInt(p.z*1000));
        static int RCompare(Vector3Int a,Vector3Int b)
        { int c=a.x.CompareTo(b.x);if(c!=0)return c;c=a.y.CompareTo(b.y);return c!=0?c:a.z.CompareTo(b.z); }
        static (Vector3Int,Vector3Int) REdge(Vector3 a,Vector3 b)
        { var u=RKey(a);var v=RKey(b);return RCompare(u,v)<0?(u,v):(v,u); }
        static float RArea(Vector3 a,Vector3 b,Vector3 c) => Mathf.Abs((b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x))*.5f;
        static float RSmooth(float a,float b,float v) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,v));
        static float RChannel(Vector3 p)
        {
            // Oblique, low-frequency drainage-like cuts. No independent vertex noise.
            float u=p.x*.105f+p.z*.073f+1.25f*Mathf.Sin(p.z*.045f);
            float v=p.x*.047f-p.z*.091f+1.1f*Mathf.Sin(p.x*.032f);
            float w=.62f*(.5f+.5f*Mathf.Sin(u))+.38f*(.5f+.5f*Mathf.Sin(v));
            return RSmooth(.30f,.87f,w);
        }
        static Mesh Incise(Mesh source, Surface ground)
        {
            var p=source.vertices;var n=source.normals;
            HRequire(source.vertexCount==2304&&source.subMeshCount==5&&n.Length==p.Length&&source.uv.Length==0&&source.colors.Length==0,"unexpected source channels/topology.");
            var faces=new List<ReliefFace>();var edges=new Dictionary<(Vector3Int,Vector3Int),ReliefEdge>();
            for(int s=0;s<source.subMeshCount;s++)
            {
                var t=source.GetTriangles(s);
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=p[t[i]];var b=p[t[i+1]];var c=p[t[i+2]];
                    var f=new ReliefFace{p=new[]{a,b,c},n=new[]{n[t[i]],n[t[i+1]],n[t[i+2]]},slot=s};
                    f.eligible=(s==0||s==1||s==4)&&Vector3.Cross(b-a,c-a).normalized.y>.35f&&f.p.Max(q=>q.y)<65f&&f.p.Min(q=>q.y)>=-10f&&RArea(a,b,c)>60f;
                    faces.Add(f);
                    for(int e=0;e<3;e++)
                    {
                        var key=REdge(f.p[e],f.p[(e+1)%3]);
                        if(!edges.TryGetValue(key,out var edge))edges.Add(key,edge=new ReliefEdge());
                        edge.uses.Add((f,e));
                    }
                }
            }
            HRequire(edges.Values.All(e=>e.uses.Count==2),"source not a closed welded shell.");
            int split=0;float maxCut=0;
            foreach(var e in edges.Values)
            {
                // No T junctions: an edge may split only when BOTH incident
                // triangles are editable green upper faces. Rock, snow, base,
                // original vertices, material boundaries and Y78 remain intact.
                if(e.uses.Any(u=>!u.face.eligible)||e.uses[0].face.slot!=e.uses[1].face.slot)continue;
                var f=e.uses[0].face;int k=e.uses[0].edge;
                var a=f.p[k];var b=f.p[(k+1)%3];if(RCompare(RKey(a),RKey(b))>0){var tmp=a;a=b;b=tmp;}
                float length=new Vector2(b.x-a.x,b.z-a.z).magnitude;if(length<12f)continue;
                var m=(a+b)*.5f;float t=.5f+.08f*Mathf.Sin(m.x*.071f+m.z*.043f);
                var q=Vector3.LerpUnclamped(a,b,t);
                if(!ground.Sample(new Vector2(q.x,q.z),out float floorY,out _))continue;
                float clearance=q.y-floorY;
                if(clearance<=3f)continue; // keep the existing ground seam and buried foot
                float minAltitude=e.uses.Min(u=>2f*RArea(u.face.p[0],u.face.p[1],u.face.p[2])/length);
                float cut=ReliefLimit*RChannel(q)*RSmooth(3f,15f,clearance)*(1f-RSmooth(46f,64f,q.y));
                // An incision only: never add volume, never break out of a thin face.
                cut=Mathf.Min(cut,Mathf.Min(.18f*minAltitude,clearance-2f));
                if(cut<.20f)continue;
                q.y-=cut;e.point=q;e.cut=cut;e.split=true;split++;maxCut=Mathf.Max(maxCut,cut);
            }
            HRequire(split>=8&&maxCut>.6f,"too few visible incision edges; inspect actual foothills rather than add bumps.");
            var vp=new List<Vector3>();var vn=new List<Vector3>();var sub=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();int altered=0;
            void Emit(Vector3 a,Vector3 b,Vector3 c,int slot,Vector3[] originalNormals=null)
            {
                var normal=Vector3.Cross(b-a,c-a);HRequire(normal.sqrMagnitude>1e-8f,"collapsed relief face.");
                if(originalNormals==null)HRequire(normal.y>0f,"relief reversed upper face.");
                int start=vp.Count;sub[slot].AddRange(new[]{start,start+1,start+2});vp.AddRange(new[]{a,b,c});
                normal.Normalize();vn.AddRange(originalNormals??new[]{normal,normal,normal});
            }
            foreach(var f in faces)
            {
                var e=Enumerable.Range(0,3).Select(i=>edges[REdge(f.p[i],f.p[(i+1)%3])]).ToArray();
                int count=e.Count(x=>x.split);int s=f.slot;
                if(count==0){Emit(f.p[0],f.p[1],f.p[2],s,f.n);continue;}
                HRequire(f.eligible,"split escaped eligible faces.");altered++;
                if(count==1)
                {
                    int k=Array.FindIndex(e,x=>x.split);var a=f.p[k];var b=f.p[(k+1)%3];var c=f.p[(k+2)%3];var q=e[k].point;
                    Emit(a,q,c,s);Emit(q,b,c,s);
                }
                else if(count==2)
                {
                    int k=Enumerable.Range(0,3).Single(i=>e[i].split&&e[(i+1)%3].split);
                    var a=f.p[k];var b=f.p[(k+1)%3];var c=f.p[(k+2)%3];var u=e[k].point;var v=e[(k+1)%3].point;
                    Emit(u,b,v,s);
                    if((a-v).sqrMagnitude<(u-c).sqrMagnitude){Emit(a,u,v,s);Emit(a,v,c,s);}
                    else {Emit(a,u,c,s);Emit(u,v,c,s);}
                }
                else
                {
                    var a=f.p[0];var b=f.p[1];var c=f.p[2];var u=e[0].point;var v=e[1].point;var w=e[2].point;
                    Emit(a,u,w,s);Emit(u,b,v,s);Emit(w,v,c,s);Emit(u,v,w,s);
                }
            }
            var mesh=new Mesh{name="RIDGE_POLISH02 / incised foothills"};mesh.SetVertices(vp);mesh.SetNormals(vn);mesh.subMeshCount=5;
            for(int i=0;i<5;i++)mesh.SetTriangles(sub[i],i,false);mesh.RecalculateBounds();
            HRequire((mesh.bounds.min-source.bounds.min).sqrMagnitude<.0001f&&(mesh.bounds.max-source.bounds.max).sqrMagnitude<.0001f,"silhouette bounds changed.");
            // Every non-green triangle must retain the exact positions and normals.
            foreach(int s in new[]{2,3})
            {
                var old=source.GetTriangles(s);var cur=mesh.GetTriangles(s);
                HRequire(old.Length==cur.Length&&old.Select(i=>p[i]).SequenceEqual(cur.Select(i=>vp[i]))&&old.Select(i=>n[i]).SequenceEqual(cur.Select(i=>vn[i])),"rock/snow changed.");
            }
            Debug.Log($"RIDGE_POLISH02 relief: {split} shared edges, {altered} green faces, {faces.Count} -> {vp.Count/3} triangles, maximum incision {maxCut:F2}u; no outward displacement.");
            return mesh;
        }

        static bool OrganicSeat(Surface surface,Vector2 p,float radius,out float y,out bool ridge)
        {
            ridge=false;
            if(!surface.Sample(p,out y,out var f)||!f.green||f.n.y<.68f||y>47f)return false;
            ridge=f.ridge;
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4f;var q=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                if(!surface.Sample(q,out float h,out var g)||!g.green||g.n.y<.50f||Mathf.Abs(h-y)>radius*1.10f+.25f)return false;
            }
            return true;
        }
        static List<Tree>[] Organic(Surface original,Surface incised,Specimen[] art)
        {
            // B and D share the exact same XZ, specimen, yaw and scale; both
            // surfaces must accept the position. 32 trees as in A/C, no density cheat.
            var rng=new System.Random(72031);var result=new List<List<Tree>>();var used=new List<Vector2>();
            float radius=art.Max(a=>a.radius*10.4f/a.height)+.2f;
            float spacing=Mathf.Max(5.5f,radius*1.55f);
            for(int side=-1;side<=1;side+=2)
            {
                var candidates=new List<Candidate>();
                for(int x=-215;x<=215;x+=4)for(int z=52;z<=166;z+=4)
                {
                    var p=new Vector2(x,side*z);
                    if(!OrganicSeat(original,p,radius,out float y,out bool a)||!OrganicSeat(incised,p,radius,out _,out bool b))continue;
                    float patch=.5f+.5f*Mathf.Sin(x*.044f+side*z*.058f+1.3f*Mathf.Sin(x*.018f));
                    float score=(a&&b?12f:a||b?5f:0f)+patch*5f-Mathf.Abs(z-112)*.065f+(float)rng.NextDouble()*4f;
                    candidates.Add(new Candidate{p=p,y=y,score=score,ridge=a&&b});
                }
                var seeds=new List<Vector2>();int[] counts=side<0?new[]{8,6,5,3}:new[]{7,3};
                foreach(int count in counts)
                {
                    List<Candidate> selected=null;Vector2 seed=default;
                    foreach(var center in candidates.OrderByDescending(c=>c.score))
                    {
                        if(seeds.Any(s=>(s-center.p).magnitude<42f)||used.Any(p=>(p-center.p).magnitude<spacing))continue;
                        var trial=new List<Candidate>{center};
                        foreach(var c in candidates.Where(c=>(c.p-center.p).magnitude<30f).OrderByDescending(c=>c.score-.10f*(c.p-center.p).magnitude+(float)rng.NextDouble()*6f))
                        {
                            if(trial.Any(t=>(t.p-c.p).magnitude<spacing)||used.Any(p=>(p-c.p).magnitude<spacing))continue;
                            trial.Add(c);if(trial.Count==count)break;
                        }
                        if(trial.Count==count){selected=trial;seed=center.p;break;}
                    }
                    HRequire(selected!=null,"could not fit organic group on both shapes; no unsafe fallback.");seeds.Add(seed);
                    var trees=new List<Tree>();
                    foreach(var c in selected)
                    {
                        var model=art[rng.Next(art.Length)];
                        float height=(rng.NextDouble()<.2?9f:6.8f)*Mathf.Lerp(.85f,1.15f,(float)rng.NextDouble());
                        trees.Add(new Tree{p=c.p,y=c.y-.26f,scale=height/model.height,yaw=(float)rng.NextDouble()*360f,art=model});used.Add(c.p);
                    }
                    result.Add(trees);
                }
            }
            HRequire(used.Count==32,"organic tree count changed.");
            Debug.Log("RIDGE_POLISH02 organic groups: "+string.Join(", ",result.Select(g=>g.Count))+"; common positions on both surfaces.");
            return result.ToArray();
        }
        static List<Tree>[] Reseat(List<Tree>[] groups,Surface surface,float sink)
        {
            return groups.Select(group=>group.Select(t=>
            {
                HRequire(surface.Sample(t.p,out float y,out var f)&&f.green,"tree root no longer on green surface.");
                HRequire(Mathf.Abs(y-(t.y+sink))<=ReliefLimit+.02f,"tree root height changed beyond incision bound.");
                HRequire(y+t.scale*t.art.height<60f,"decorative tree exceeds cap.");
                var copy=t;copy.y=y-sink;return copy;
            }).ToList()).ToArray();
        }
        static GameObject MakeGroves(string label,List<Tree>[] groups,Material[] palette)
        {
            var root=new GameObject("RIDGE_POLISH02 / "+label);
            for(int i=0;i<groups.Length;i++)
            {
                var group=groups[i];var origin=new Vector3(group.Average(t=>t.p.x),0,group.Average(t=>t.p.y));
                string name=label+"_"+(i+1).ToString("D2");var mesh=Build(group,origin,name);AssetDatabase.CreateAsset(mesh,HierarchyArt+"/"+name+".asset");
                var go=new GameObject(name);go.transform.SetParent(root.transform,false);go.transform.position=origin;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=palette;r.receiveShadows=true;r.shadowCastingMode=ShadowCastingMode.On;
            }
            return root;
        }
        static Mesh CopyHierarchyMesh(Mesh original,string name)
        {
            string path=HierarchyArt+"/"+name+".asset";HRequire(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original),path),"mesh copy failed "+name);
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);HRequire(m&&m.vertices.SequenceEqual(original.vertices)&&m.normals.SequenceEqual(original.normals),"mesh copy changed "+name);
            for(int i=0;i<m.subMeshCount;i++)HRequire(m.GetTriangles(i).SequenceEqual(original.GetTriangles(i)),"mesh copy indices changed "+name);return m;
        }
        static RidgeHierarchyReview.Shape BakeHierarchy(GameObject root,Scene scene)
        {
            root.SetActive(true);
            HRequire(TerrainSectionUnion.TryBakeForAuthoring(scene,78f,out var e,out var f,out int count)&&count==1&&e.Length>=6&&e.Length%2==0&&f.Length>=3&&f.Length%3==0,"exact Y78 bake failed.");
            root.SetActive(false);return new RidgeHierarchyReview.Shape{root=root,obstacle=root.GetComponent<RadarTerrainObstacle>(),edges=e,fill=f};
        }
        static string EdgePoint(Vector2 p) => Mathf.RoundToInt(p.x*1000)+":"+Mathf.RoundToInt(p.y*1000);
        static string[] EdgeSignature(Vector2[] p)
        {
            var keys=new List<string>();for(int i=0;i<p.Length;i+=2){var a=EdgePoint(p[i]);var b=EdgePoint(p[i+1]);keys.Add(string.CompareOrdinal(a,b)<=0?a+"/"+b:b+"/"+a);}
            keys.Sort(StringComparer.Ordinal);return keys.ToArray();
        }
        static double FillArea(Vector2[] p)
        { double area=0;for(int i=0;i<p.Length;i+=3){var a=p[i+1]-p[i];var b=p[i+2]-p[i];area+=Math.Abs((double)a.x*b.y-(double)a.y*b.x)*.5;}return area; }

        [MenuItem("Air Combat/Authoring/Rocks/RIDGE_POLISH02 - Scale hierarchy")]
        public static void InstallHierarchy()
        {
            var initial=SceneManager.GetActiveScene();
            HRequire(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating,"exit Play Mode and wait for compile/import.");
            HRequire(SceneManager.sceneCount==1&&initial.IsValid()&&initial.isLoaded&&!string.IsNullOrEmpty(initial.path)&&!initial.isDirty,"open one clean saved scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(HierarchyScene)){EditorSceneManager.OpenScene(HierarchyScene,OpenSceneMode.Single);return;}
            HRequire(AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination),"install and save RIDGE_POLISH01 first.");
            HRequire(!File.Exists(HierarchyScene)&&!File.Exists(HierarchyScene+".meta")&&!Directory.Exists(HierarchyArt)&&!File.Exists(HierarchyArt+".meta"),"partial hierarchy output exists.");
            string previous=initial.path;bool copied=false,folder=false,saved=false;
            try
            {
                HRequire(AssetDatabase.CopyAsset(Destination,HierarchyScene),"hierarchy scene copy failed.");copied=true;
                var scene=EditorSceneManager.OpenScene(HierarchyScene,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();
                var ridge=roots.Single(r=>r.name=="RIDGE / Accepted 09A");var mf=ridge.GetComponent<MeshFilter>();var mr=ridge.GetComponent<MeshRenderer>();
                HRequire(mf&&mr&&ridge.GetComponent<RadarTerrainObstacle>()&&ridge.transform.position==Vector3.zero&&ridge.transform.rotation==Quaternion.identity&&ridge.transform.localScale==Vector3.one,"unexpected POLISH01 ridge.");
                var originalGroves=roots.Single(r=>r.name=="RIDGE_POLISH01 / Pine groups (visual only)");
                var originalTrees=originalGroves.GetComponentsInChildren<MeshFilter>(true).OrderBy(t=>t.name).ToArray();HRequire(originalTrees.Length==7,"expected seven saved pine clusters.");
                var palette=originalTrees[0].GetComponent<MeshRenderer>().sharedMaterials;HRequire(palette.Length==4&&palette.All(m=>m),"missing pine palette.");
                var groundRoot=roots.Single(r=>r.name.EndsWith(" / Saved M01 F ground excerpt",StringComparison.Ordinal));
                Surface Ground(){var q=new Surface();foreach(var f in groundRoot.GetComponentsInChildren<MeshFilter>(false))q.Add(f,false);return q;}
                var ground=Ground();var originalSurface=Ground();originalSurface.Add(mf,true);
                var specimens=Pines();var baseline=Place(originalSurface,specimens);
                // A is copied from the saved scene. Reconstruct the original
                // deterministic positions only to reseat the identical trees in C.
                for(int i=0;i<baseline.Length;i++)
                {
                    var g=baseline[i];var origin=new Vector3(g.Average(t=>t.p.x),0,g.Average(t=>t.p.y));var temp=Build(g,origin,"baseline proof");
                    var old=originalTrees[i].sharedMesh;
                    bool same=old&&temp.vertexCount==old.vertexCount&&(originalTrees[i].transform.position-origin).sqrMagnitude<.0001f&&temp.vertices.Zip(old.vertices,(a,b)=>(a-b).sqrMagnitude).All(d=>d<.000001f);
                    Object.DestroyImmediate(temp);HRequire(same,"saved A trees differ from deterministic POLISH01 positions.");
                }
                HRequire(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Parent,"RidgePolishHierarchy")),"hierarchy art folder failed.");folder=true;
                mf.sharedMesh=CopyHierarchyMesh(mf.sharedMesh,"Ridge_Control");var mats=mr.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                { string path=HierarchyArt+"/RidgeSlot_"+i+".mat";HRequire(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(mats[i]),path),"ridge material copy failed.");mats[i]=AssetDatabase.LoadAssetAtPath<Material>(path); }
                mr.sharedMaterials=mats;ridge.name="RIDGE_POLISH02 / Control ridge";
                foreach(var f in originalTrees)f.sharedMesh=CopyHierarchyMesh(f.sharedMesh,"A_"+f.name);
                originalGroves.name="RIDGE_POLISH02 / A original trees";
                var relief=new GameObject("RIDGE_POLISH02 / Incised ridge");var reliefFilter=relief.AddComponent<MeshFilter>();
                reliefFilter.sharedMesh=Incise(mf.sharedMesh,ground);AssetDatabase.CreateAsset(reliefFilter.sharedMesh,HierarchyArt+"/Ridge_Incised.asset");
                var reliefRenderer=relief.AddComponent<MeshRenderer>();reliefRenderer.sharedMaterials=mats;reliefRenderer.receiveShadows=mr.receiveShadows;reliefRenderer.shadowCastingMode=mr.shadowCastingMode;
                relief.AddComponent<RadarTerrainObstacle>();new Wall02MeshSculpt(mf,ridge.transform).Validate("POLISH02 control");new Wall02MeshSculpt(reliefFilter,relief.transform).Validate("POLISH02 incised closed exterior");
                var modifiedSurface=Ground();modifiedSurface.Add(reliefFilter,true);
                var organic=Organic(originalSurface,modifiedSurface,specimens);
                var groves=new[]{originalGroves,MakeGroves("B_Organic",organic,palette),MakeGroves("C_Original",Reseat(baseline,modifiedSurface,.22f),palette),MakeGroves("D_Organic",Reseat(organic,modifiedSurface,.26f),palette)};
                // Resolve both old roots while every object in the cached array is alive.
                var oldReview=roots.Single(r=>r.GetComponent<RidgeTreesReview>());
                var oldSnapshot=roots.SelectMany(r=>r.GetComponentsInChildren<WallRadarSnapshot>(true)).Single();
                Object.DestroyImmediate(oldReview);
                Object.DestroyImmediate(oldSnapshot.gameObject);
                // DestroyImmediate invalidates the original root references.
                roots=scene.GetRootGameObjects();
                ridge.SetActive(false);relief.SetActive(false);AssetDatabase.SaveAssets();
                var shapes=new[]{BakeHierarchy(ridge,scene),BakeHierarchy(relief,scene)};
                HRequire(EdgeSignature(shapes[0].edges).SequenceEqual(EdgeSignature(shapes[1].edges)),"Y78 outline changed.");
                HRequire(Math.Abs(FillArea(shapes[0].fill)-FillArea(shapes[1].fill))<.05,"Y78 radar fill area changed.");
                HRequire(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count()==2,"unexpected ridge obstacle count.");
                var player=roots.Single(r=>r.GetComponent<JetAssembly>()).GetComponent<MissionCheats>();var probes=roots.Select(r=>r.GetComponent<RidgeAcceptedProbes>()).Single(r=>r);HRequire(player&&player.enabled&&probes,"missing flight diagnostics.");
                var flight=roots.Select(r=>r.GetComponent<Wall01Flight>()).Single(r=>r);flight.ConfigureReviewName("RIDGE / SCALE HIERARCHY");EditorUtility.SetDirty(flight);
                var props=new SerializedObject(player);var noClip=props.FindProperty("noClip");HRequire(noClip!=null&&!noClip.boolValue,"expected normal collision enabled.");
                ridge.SetActive(true);for(int i=0;i<groves.Length;i++)groves[i].SetActive(i==0);
                probes.Configure(shapes[0].obstacle,player);EditorUtility.SetDirty(probes);
                var review=new GameObject("RIDGE_POLISH02 / Comparison").AddComponent<RidgeHierarchyReview>();review.Configure(shapes,groves,probes,player);EditorUtility.SetDirty(review);
                HRequire(EditorSceneManager.MarkSceneDirty(scene)&&EditorSceneManager.SaveScene(scene),"cannot save hierarchy comparison.");saved=true;
                Selection.activeGameObject=ridge;Debug.Log("RIDGE_POLISH02: A/B/C/D saved; identical exact Y78 outline and fill area; F5/F6/F7/F8. Accepted and POLISH01 sources unchanged.");
            }
            catch
            {
                if(!saved){if(copied)EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);if(copied)AssetDatabase.DeleteAsset(HierarchyScene);if(folder)AssetDatabase.DeleteAsset(HierarchyArt);}
                throw;
            }
        }
    }
}
