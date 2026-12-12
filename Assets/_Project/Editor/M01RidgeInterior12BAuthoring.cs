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
    // Local conforming retopology and rock relief of 12A; A7 and the Y78 section stay fixed.
    // Never edit source assets, the external east slope, or the rest of the massif.
    public static class M01RidgeInterior12BAuthoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string MapPath = Base + "Generated/MissionMaps/M01MountainAuthoringSandbox_f5b06ad1.asset";
        const string Source = Base + "Art/Environment/M01RidgeInterior12A/Layout_12_InnerShoulder.asset";
        const string SourceJson = "Resources/Blender/M01_RIDGE_INTERIOR12A/Layout_12_mesh.json";
        const string Crown = Base + "Art/Environment/M01RidgeApex05B/A7_InnerRidges.asset";
        const string Art = Base + "Art/Environment/M01RidgeInterior12B";
        const string Target = Art + "/Layout_12_InnerRidges.asset";
        const string ExportDir = "Resources/Blender/M01_RIDGE_INTERIOR12B";
        const string Export = ExportDir + "/Layout_12_mesh.json";
        const string Menu = "Air Combat/Authoring/Missions/M01 RIDGE_INTERIOR12B/";
        const float Y = 78f;
        const double AreaEps = .002;
        [Serializable] sealed class Face { public int a,b,c,slot,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene Scene; public MeshFilter Filter, Apex, South;
            public TacticalMapView View; public BakedGroundSurface Ground;
            public M01ChunkLayoutCorrect02Review Review; public Transform Player;
            public Camera Camera; public Rect Bounds;
        }
        // Measured ridge crest stations (Z,X). The existing outside/east side is pinned.
        static readonly float[,] Crest = {
            {500,930},{550,930},{600,913},{650,890},{700,882},
            {750,852},{800,815},{850,784},{900,787},{975,776}
        };
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("RIDGE_INTERIOR12B: "+msg);}
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(x=>x&&x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        static Context Open()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&PrefabStageUtility.GetCurrentPrefabStage()==null&&SceneManager.sceneCount==1&&s.isLoaded&&!s.isDirty&&s.path==ScenePath,"open one clean saved mountain sandbox in idle Edit Mode");
            var rocks=Active<RadarTerrainObstacle>(s);Need(rocks.Length==14,"expected 14 active terrain solids");
            MeshFilter Find(string name)
            {
                var f=rocks.Single(r=>r.name==name).GetComponent<MeshFilter>();
                Need(f&&f.sharedMesh&&f.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"missing world-coordinate mesh "+name);
                return f;
            }
            var f12=Find("Layout_12");var apex=Find("M01 / RIDGE_APEX03");var south=Find("Layout_13");
            string path=AssetDatabase.GetAssetPath(f12.sharedMesh);
            Need(path==Source||path==Target,"expected 12A or its 12B derivative");
            Need(AssetDatabase.GetAssetPath(apex.sharedMesh)==Crown,"select accepted A7 first");
            for(int i=13;i<=17;i++)Need(AssetDatabase.GetAssetPath(Find("Layout_"+i).sharedMesh)==Base+"Art/Environment/M01EastRidgePolish01/Layout_"+i+".asset","neighbor changed: Layout_"+i);
            var view=Active<TacticalMapView>(s).Single();var geo=view.GeographyData;
            Need(geo&&AssetDatabase.GetAssetPath(geo)==MapPath&&geo.SourceSceneGuid==AssetDatabase.AssetPathToGUID(ScenePath)&&geo.ObstacleCount==14&&geo.SectionAltitude==Y&&geo.HasBakedTerrainSection,"missing isolated Y78 map");
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            var ground=Active<MissionGroundSurface>(s).Single().Data;
            var camera=Active<ArcadeCameraFollow>(s).Single().GetComponent<Camera>();
            var mission=Active<Mission01LaunchSequence>(s).Single();
            Need(player&&ground&&ground.IsValid&&camera&&camera.orthographic&&mission.OperationBounds==Rect.MinMaxRect(-1100,-1400,2200,2550)&&new SerializedObject(mission).FindProperty("cruiseAltitude").floatValue==Y,"unexpected ground/player/camera/flight bounds");
            return new Context{Scene=s,Filter=f12,Apex=apex,South=south,View=view,Ground=ground,Camera=camera,Player=player,Review=Active<M01ChunkLayoutCorrect02Review>(s).Single(),Bounds=mission.OperationBounds};
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        static double Area(Vector3 a,Vector3 b,Vector3 c)=>(double)(b.z-a.z)*(c.x-a.x)-(double)(b.x-a.x)*(c.z-a.z);
        static float CrestX(float z)
        {
            for(int i=1;i<Crest.GetLength(0);i++)if(z<=Crest[i,0])return Mathf.Lerp(Crest[i-1,1],Crest[i,1],Mathf.InverseLerp(Crest[i-1,0],Crest[i,0],z));
            return Crest[Crest.GetLength(0)-1,1];
        }
        // Local rock-only patch: all faces crossing Y78 and all faces outside
        // the review domain stay bit-identical. Shared edge splits are conforming.
        sealed class Tri
        {
            public readonly int[] Id;
            public readonly Vector2[] UV;
            public readonly int Label;
            public readonly bool Interior;
            public Tri(int a,int b,int c,Vector2 u,Vector2 v,Vector2 w,int label,bool interior)
            {Id=new[]{a,b,c};UV=new[]{u,v,w};Label=label;Interior=interior;}
        }
        sealed class Edge
        {
            public int A,B;
            public readonly List<(int face,int corner)> Uses=new List<(int,int)>();
        }
        static (int,int) Key(int a,int b)=>a<b?(a,b):(b,a);
        static Dictionary<(int,int),Edge> Edges(List<Tri> faces)
        {
            var edges=new Dictionary<(int,int),Edge>();
            for(int i=0;i<faces.Count;i++)for(int k=0;k<3;k++)
            {
                var f=faces[i];var key=Key(f.Id[k],f.Id[(k+1)%3]);
                if(!edges.TryGetValue(key,out var e)){e=new Edge{A=key.Item1,B=key.Item2};edges.Add(key,e);}
                e.Uses.Add((i,k));
            }
            return edges;
        }
        static double Length(Vector3 a,Vector3 b)
        {
            double x=(a.x-b.x)/17.0,z=(a.z-b.z)/24.0;
            return Math.Sqrt(x*x+z*z);
        }
        static double Quality(List<Vector3> v,int a,int b,int c)
        {
            double u=Length(v[a],v[b]),w=Length(v[b],v[c]),q=Length(v[c],v[a]);
            return Area(v[a],v[b],v[c])/408.0/(u*u+w*w+q*q);
        }
        static bool Eligible(Vector3 p)=>p.y>80&&p.z>550&&p.z<890&&CrestX(p.z)-p.x>12;
        // x,z, major/minor projected radii, angle, signed local relief. The
        // diagonals are individually placed, not periodic noise or a broad lift.
        static readonly float[,] Ribs={
            {744,631,34,65,-32,37},{713,702,30,57,25,42},
            {672,770,27,49,-18,40},{748,793,22,47,45,31},{690,840,25,38,-30,29}
        };
        static readonly float[,] Gullies={
            {760,684,24,61,30,19},{701,751,23,41,-25,19},{721,818,23,43,15,16}
        };
        static float Relief(float x,float z,float[,] controls)
        {
            float best=0;
            for(int i=0;i<controls.GetLength(0);i++)
            {
                float angle=controls[i,4]*Mathf.Deg2Rad,c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                float dx=x-controls[i,0],dz=z-controls[i,1];
                float a=(dx*c+dz*s)/controls[i,2],b=(-dx*s+dz*c)/controls[i,3];
                best=Mathf.Max(best,controls[i,5]*Mathf.Max(0,1-Mathf.Sqrt(a*a+b*b)));
            }
            return best;
        }
        static float DistanceXZ(Vector3 p,Vector3 a,Vector3 b)
        {
            var q=new Vector2(p.x,p.z);var x=new Vector2(a.x,a.z);var delta=new Vector2(b.x-a.x,b.z-a.z);
            float t=delta.sqrMagnitude>0?Mathf.Clamp01(Vector2.Dot(q-x,delta)/delta.sqrMagnitude):0;
            return Vector2.Distance(q,x+t*delta);
        }
        static Mesh Build(Context c,out Data d)
        {
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(Source);Need(source&&source.isReadable&&source.subMeshCount==1,"missing 12A mesh");
            d=JsonUtility.FromJson<Data>(File.ReadAllText(SourceJson));
            Need(d!=null&&d.version==1&&d.vertices.Length==1490&&d.faces.Length==2976&&d.rim.Length==106&&d.cornerUV.Length==8928,"unexpected 12A export");
            var flat=source.vertices;var indices=source.triangles;
            Need(flat.Length==8928&&indices.SequenceEqual(Enumerable.Range(0,flat.Length))&&source.uv.SequenceEqual(d.cornerUV),"source topology/UV differs from export");
            var v=d.vertices.ToList();var faces=new List<Tri>();var protectedVertices=new HashSet<int>();
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];var a=v[f.a];var b=v[f.b];var e=v[f.c];
                Need(f.slot==0&&f.label>=0&&f.label<=2&&flat[3*i].Equals(a)&&flat[3*i+1].Equals(b)&&flat[3*i+2].Equals(e),"source face mismatch "+i);
                bool inside=f.label==1&&Area(a,b,e)>AreaEps&&Eligible(a)&&Eligible(b)&&Eligible(e);
                faces.Add(new Tri(f.a,f.b,f.c,d.cornerUV[3*i],d.cornerUV[3*i+1],d.cornerUV[3*i+2],f.label,inside));
                if(!inside){protectedVertices.Add(f.a);protectedVertices.Add(f.b);protectedVertices.Add(f.c);}
            }
            int selected=faces.Count(f=>f.Interior);Need(selected>150&&selected<350,"unexpected retopology domain");
            var originalProtected=faces.Where(f=>!f.Interior).ToArray();
            int splits=0,flips=0;
            for(int pass=0;pass<3;pass++)
            {
                var edges=Edges(faces);
                var candidates=edges.Values.Where(e=>e.Uses.Count==2&&e.Uses.All(u=>{
                    var f=faces[u.face];return f.Interior&&Area(v[f.Id[0]],v[f.Id[1]],v[f.Id[2]])>12;
                })&&Length(v[e.A],v[e.B])>1.3).OrderByDescending(e=>Length(v[e.A],v[e.B])).ThenBy(e=>e.A).ThenBy(e=>e.B).ToArray();
                var used=new HashSet<int>();
                foreach(var e in candidates)
                {
                    if(e.Uses.Any(u=>used.Contains(u.face)))continue;
                    int n=v.Count;v.Add((v[e.A]+v[e.B])*.5f);
                    foreach(var u in e.Uses)
                    {
                        var f=faces[u.face];int j=u.corner,k=(j+1)%3,l=(j+2)%3;
                        var mid=(f.UV[j]+f.UV[k])*.5f;
                        faces[u.face]=new Tri(f.Id[j],n,f.Id[l],f.UV[j],mid,f.UV[l],1,true);
                        faces.Add(new Tri(n,f.Id[k],f.Id[l],mid,f.UV[k],f.UV[l],1,true));used.Add(u.face);
                    }
                    splits++;
                }
                // Improve the minimum projected angle in anisotropic coordinates.
                // A replacement diagonal is allowed only in a convex quad and
                // never if it is already present elsewhere in the closed solid.
                for(int sweep=0;sweep<3;sweep++)
                {
                    edges=Edges(faces);var keys=new HashSet<(int,int)>(edges.Keys);used.Clear();
                    foreach(var e in edges.Values)
                    {
                        if(e.Uses.Count!=2||e.Uses.Any(u=>used.Contains(u.face)||!faces[u.face].Interior))continue;
                        var u=e.Uses[0];var w=e.Uses[1];var f=faces[u.face];var g=faces[w.face];
                        int j=u.corner,k=w.corner;
                        int a=f.Id[j],b=f.Id[(j+1)%3],h=f.Id[(j+2)%3],i=g.Id[(k+2)%3];
                        if(g.Id[k]!=b||g.Id[(k+1)%3]!=a||h==i||keys.Contains(Key(h,i))||Length(v[h],v[i])>1.7)continue;
                        double before=Math.Min(Quality(v,a,b,h),Quality(v,b,a,i));
                        double after=Math.Min(Quality(v,h,a,i),Quality(v,i,b,h));
                        if(after<=0||after<=before*1.12+.004)continue;
                        faces[u.face]=new Tri(h,a,i,f.UV[(j+2)%3],f.UV[j],g.UV[(k+2)%3],1,true);
                        faces[w.face]=new Tri(i,b,h,g.UV[(k+2)%3],g.UV[k],f.UV[(j+2)%3],1,true);
                        used.Add(u.face);used.Add(w.face);keys.Add(Key(h,i));flips++;
                    }
                }
            }
            Need(splits>60&&splits<240&&flips>40&&faces.Count==d.faces.Length+2*splits,"unexpected remesh density");
            var finalEdges=Edges(faces);
            Need(finalEdges.Values.All(e=>e.Uses.Count==2),"non-manifold edge after remesh");
            var border=finalEdges.Values.Where(e=>e.Uses.Any(u=>faces[u.face].Interior)&&e.Uses.Any(u=>!faces[u.face].Interior)).ToArray();
            Need(border.Length>0,"missing local patch boundary");
            var editable=faces.Where(f=>f.Interior).SelectMany(f=>f.Id).Distinct().Where(i=>!protectedVertices.Contains(i)).ToArray();
            int raised=0,lowered=0;float maxRise=0,maxCut=0;
            foreach(int i in editable)
            {
                var p=v[i];float dist=float.MaxValue;
                foreach(var edge in border)dist=Mathf.Min(dist,DistanceXZ(p,v[edge.A],v[edge.B]));
                float mask=Smooth(dist/25)*Smooth((880-p.z)/35);
                float delta=(Relief(p.x,p.z,Ribs)-Relief(p.x,p.z,Gullies))*mask;
                float y=Mathf.Clamp(p.y+delta,Mathf.Min(82,p.y),Mathf.Max(156,p.y));
                if(y>p.y+.001f){raised++;maxRise=Mathf.Max(maxRise,y-p.y);}if(y<p.y-.001f){lowered++;maxCut=Mathf.Max(maxCut,p.y-y);}
                v[i]=new Vector3(p.x,y,p.z);
            }
            Need(raised>15&&lowered>5,"insufficient local relief");
            foreach(int i in protectedVertices)Need(v[i].Equals(d.vertices[i]),"protected vertex moved "+i);
            Need(faces.Where(f=>!f.Interior).SequenceEqual(originalProtected),"protected faces changed");
            var output=new List<Vector3>(faces.Count*3);var uv=new List<Vector2>(faces.Count*3);var records=new List<Face>(faces.Count);
            foreach(var f in faces)
            {
                var a=v[f.Id[0]];var b=v[f.Id[1]];var e=v[f.Id[2]];
                Need(Vector3.Cross(b-a,e-a).sqrMagnitude>1e-8f,"collapsed triangle");
                if(f.Interior)Need(Area(a,b,e)>AreaEps&&Mathf.Min(a.y,b.y,e.y)>80,"new face inverted or crosses flight slice");
                float lo=Mathf.Min(a.y,b.y,e.y),hi=Mathf.Max(a.y,b.y,e.y);Need(!(lo<=Y+.001f&&hi>=Y)||f.Label==1,"Y78 crosses non-rock face");
                float minX=f.Label%2*.5f,minY=f.Label==2?0:.5f;
                foreach(var t in f.UV)Need(t.x>minX&&t.x<minX+.5f&&t.y>minY&&t.y<minY+.5f,"atlas UV escaped quadrant");
                output.Add(a);output.Add(b);output.Add(e);uv.AddRange(f.UV);
                records.Add(new Face{a=f.Id[0],b=f.Id[1],c=f.Id[2],slot=0,label=f.Label});
            }
            d.vertices=v.ToArray();d.faces=records.ToArray();d.cornerUV=uv.ToArray();
            var mesh=new Mesh{name="Layout_12_InnerRidges",indexFormat=source.indexFormat,vertices=output.ToArray(),uv=d.cornerUV};
            mesh.triangles=Enumerable.Range(0,output.Count).ToArray();mesh.RecalculateNormals();if(source.tangents.Length==source.vertexCount)mesh.RecalculateTangents();mesh.RecalculateBounds();
            try{VerifyGeometry(c,mesh);}catch{Object.DestroyImmediate(mesh);throw;}
            Debug.Log($"RIDGE_INTERIOR12B: {selected} source faces, {splits} shared splits, {flips} diagonal flips, {raised}/{lowered} lifted/lowered, +{maxRise:F1}/-{maxCut:F1}u, {mesh.vertexCount/3} triangles.");
            return mesh;
        }
        // Compare both meshes' actual Y78.001 cuts over the combined section intervals.
        static List<(Vector2 a,Vector2 b)> Slice(Mesh m,List<int> faceIds=null)
        {
            var v=m.vertices;var t=m.triangles;var result=new List<(Vector2,Vector2)>();
            for(int i=0;i<t.Length;i+=3)
            {
                Vector2 a=default,b=default;int count=0;
                for(int j=0;j<3;j++)
                {
                    var p=v[t[i+j]];var q=v[t[i+(j+1)%3]];
                    if((p.y>Y+.001f)==(q.y>Y+.001f))continue;
                    if(p.y>q.y){var tmp=p;p=q;q=tmp;}
                    var h=Vector3.LerpUnclamped(p,q,(Y+.001f-p.y)/(q.y-p.y));
                    if(count++==0)a=new Vector2(h.x,h.z);else b=new Vector2(h.x,h.z);
                }
                if(count==2&&(a-b).sqrMagnitude>1e-10f){result.Add((a,b));faceIds?.Add(i/3);}
            }
            return result;
        }
        static List<double> Crossings(List<(Vector2 a,Vector2 b)> cut,double z)
        {
            var result=new List<double>();foreach(var e in cut)if((e.a.y>z)!=(e.b.y>z))result.Add(e.a.x+(e.b.x-e.a.x)*(z-e.a.y)/(e.b.y-e.a.y));result.Sort();return result;
        }
        static bool Contains(List<(Vector2 a,Vector2 b)> cut,float x,float z)=>Crossings(cut,z).Count(q=>q>x)%2==1;
        static void VerifyGeometry(Context c,Mesh mesh)
        {
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(Source);Need(source&&mesh&&mesh.isReadable,"missing source/target mesh");
            var old=Slice(source);var next=Slice(mesh);Need(old.Count>0&&next.Count>0,"empty Y78 cut");
            Need(old.SequenceEqual(next),"12A flight section changed; all crossing faces must be identical");
            var zs=old.Concat(next).SelectMany(e=>new[]{(double)e.a.y,(double)e.b.y}).Distinct().OrderBy(z=>z).ToArray();
            double maxDelta=0;int samples=0;
            for(int i=0;i+1<zs.Length;i++)
            {
                if(zs[i+1]-zs[i]<1e-6)continue;
                var a=Crossings(old,(zs[i]+zs[i+1])*.5);var b=Crossings(next,(zs[i]+zs[i+1])*.5);
                Need((a.Count==0)==(b.Count==0),"section appears/disappears outside original Z span");
                if(a.Count==0)continue;
                double delta=Math.Abs(a[a.Count-1]-b[b.Count-1]);maxDelta=Math.Max(maxDelta,delta);samples++;
                Need(delta<.02,"outer/east flight contour changed near Z="+((zs[i]+zs[i+1])*.5));
            }
            var apex=Slice(c.Apex.sharedMesh);var south=Slice(c.South.sharedMesh);
            foreach(var pair in new[]{(cut:apex,p:new Vector2(790,890)),(cut:south,p:new Vector2(920,580))})
                for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
                {
                    var p=pair.p+new Vector2(x*4,z*4);
                    Need(Contains(next,p.x,p.y)&&Contains(pair.cut,p.x,p.y),"lost real Y78 overlap at "+p);
                }
            Debug.Log($"RIDGE_INTERIOR12B: {samples} east contour interval samples; max delta {maxDelta:F6}; both 9-point joins retained.");
        }
        static (Vector2[] edges,Vector2[] fill) Section(Context c)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(c.Scene,Y,out var e,out var f,out int n)&&n==14&&e.Length>0&&f.Length>0,"14-solid exact Y78 union failed");return(e,f);
        }
        static bool Same(SerializedProperty p,Vector2[] v){if(p==null||p.arraySize!=v.Length)return false;for(int i=0;i<v.Length;i++)if(!p.GetArrayElementAtIndex(i).vector2Value.Equals(v[i]))return false;return true;}
        static void VerifyMap(Context c,(Vector2[] edges,Vector2[] fill) section)
        {
            var map=c.View.GeographyData;var so=new SerializedObject(map);
            Need(!c.Scene.isDirty&&AssetDatabase.GetAssetPath(map)==MapPath&&map.ObstacleCount==14&&map.HasBakedTerrainSection&&map.SectionAltitude==Y&&map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(ScenePath)&&Same(so.FindProperty("terrainEdges"),section.edges)&&Same(so.FindProperty("terrainFill"),section.fill),"saved map differs from exact geometry");
        }
        static void Switch(Context c,Mesh mesh,bool refined)
        {
            Need(mesh,"missing candidate");VerifyMap(c,Section(c));VerifyGeometry(c,mesh);
            byte[] scene=File.ReadAllBytes(ScenePath),map=File.ReadAllBytes(MapPath);
            string backup="Library/TridentElite/RidgeInterior12B/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            try
            {
                c.Filter.sharedMesh=mesh;new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("Layout_12 closed exterior");
                var after=Section(c);Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,after.fill,c.View);
                c.Review.SetLayoutLabel(refined?"M01 / INTERIOR12B + A7 (14 solids)":"M01 / INTERIOR12A + A7 (14 solids)");
                EditorUtility.SetDirty(c.Review);EditorUtility.SetDirty(c.Filter);EditorSceneManager.MarkSceneDirty(c.Scene);
                Need(EditorSceneManager.SaveScene(c.Scene),"scene save failed");MissionAutoMap.Refresh(c.View,true);VerifyMap(c,after);
                Selection.activeGameObject=c.Filter.gameObject;Debug.Log("RIDGE_INTERIOR12B selected "+mesh.name+"; exact map and retained routes checked. Backup: "+backup);
            }
            catch
            {
                File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(MapPath,map);AssetDatabase.ImportAsset(MapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);throw;
            }
        }
        [MenuItem(Menu+"Install")]
        public static void Install()
        {
            var c=Open();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Target);
            if(existing){if(c.Filter.sharedMesh!=existing)Switch(c,existing,true);VerifySaved();return;}
            Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Source&&!Directory.Exists(Art)&&!File.Exists(Art+".meta")&&!Directory.Exists(ExportDir),"partial outputs or wrong source; inspect before retry");
            M01RidgeInterior12AAuthoring.VerifySaved();
            var mesh=Build(c,out Data data);bool folder=false,export=false;
            try
            {
                folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeInterior12B"));Need(folder,"cannot create art folder");
                AssetDatabase.CreateAsset(mesh,Target);AssetDatabase.SaveAssetIfDirty(mesh);Directory.CreateDirectory(ExportDir);export=true;File.WriteAllText(Export,JsonUtility.ToJson(data));
                Switch(c,mesh,true);
            }
            catch{if(folder)AssetDatabase.DeleteAsset(Art);if(export)Directory.Delete(ExportDir,true);if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);throw;}
        }
        [MenuItem(Menu+"Original 12A")]
        public static void Original(){var c=Open();var m=AssetDatabase.LoadAssetAtPath<Mesh>(Source);if(c.Filter.sharedMesh!=m)Switch(c,m,false);M01RidgeInterior12AAuthoring.VerifySaved();}
        [MenuItem(Menu+"Refined 12B")]
        public static void Refined(){var c=Open();var m=AssetDatabase.LoadAssetAtPath<Mesh>(Target);Need(m,"install first");if(c.Filter.sharedMesh!=m)Switch(c,m,true);VerifySaved();}
        [MenuItem(Menu+"Verify saved")]
        public static void VerifySaved()
        {
            var c=Open();Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Target,"12B not selected");
            new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("Layout_12 saved closed exterior");VerifyGeometry(c,c.Filter.sharedMesh);
            var section=Section(c);VerifyMap(c,section);Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Bounds,section.fill,c.View);
        }
        [MenuItem(Menu+"Capture current Layout_12")]
        public static void Capture()
        {
            var c=Open();string output="Library/TridentElite/RidgeInterior12B/Review_"+c.Filter.sharedMesh.name+"_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(output);
            string[] dirs={ArtCapture.CaptureFit("Layout_12"),ArtCapture.CaptureTop("Layout_12"),ArtCapture.CapturePoint(870,850,1,1600,900,Y),ArtCapture.CapturePoint(965,690,1,1600,900,Y),ArtCapture.CapturePoint(990,580,1,1600,900,Y),ArtCapture.CapturePoint(755,715,1,1600,900,135)};
            string[] names={"01_Fit","02_Top","03_A7_Join","04_Outside","05_Layout13_Join","06_InnerRelief"};
            for(int i=0;i<dirs.Length;i++)File.Copy(Directory.GetFiles(dirs[i],"*.png").Single(),Path.Combine(output,names[i]+".png"));
            Debug.Log("RIDGE_INTERIOR12B CAPTURE: "+Path.GetFullPath(output));
        }
    }
}
