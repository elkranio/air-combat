using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M01RidgeRework06CAuthoring
    {
        const string Base="Assets/_Project/", ScenePath=Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Source=Base+"Art/Environment/M01RidgeRework06/Layout_05_LongRidge.asset";
        const string Art=Base+"Art/Environment/M01RidgeRework06C", Target=Art+"/Layout_05_CoherentFlank.asset";
        const string SrcJson="Resources/Blender/M01_RIDGE_REWORK06/Layout_05_LongRidge_mesh.json";
        const string OutJson="Resources/Blender/M01_RIDGE_REWORK06C/Layout_05_CoherentFlank_mesh.json";
        const string Prior=Base+"Art/Environment/M01RidgeRework06B/Layout_05_FlightReadability.asset";
        const string PriorJson="Resources/Blender/M01_RIDGE_REWORK06B/Layout_05_FlightReadability_mesh.json";
        const string Menu="Air Combat/Authoring/Missions/M01 RIDGE_REWORK06C/";
        const float Y=78f;
        static readonly string[] FixedNames={"Layout_09","Layout_08","Layout_07","Layout_02G3","Layout_04","Layout_06"};
        static readonly string[] FixedMeshes={
            Base+"Art/Environment/M01RidgeRework01B/Layout_09_RazorRidge.asset",
            Base+"Art/Environment/M01RidgeRework02C/Layout_08_FlightPolish.asset",
            Base+"Art/Environment/M01RidgeRework03/Layout_07_DiagonalCrest.asset",
            Base+"Art/Environment/M01RidgeRework04/Layout_02G3_BendPolish.asset",
            Base+"Art/Environment/M01RidgeRework05D/Layout_04_CrestPolish.asset",
            Base+"Art/Environment/M01RidgeLayoutCorrect02/Layout_06.asset",
            Base+"Art/Environment/M01RidgeApex04D/A5_LeftRockyShoulder.asset"};
        static readonly string[] FixedJson={
            "Resources/Blender/M01_RIDGE_REWORK01/Layout_09_RazorRidge_mesh.json",
            "Resources/Blender/M01_RIDGE_REWORK02/Layout_08_FlightPolish_mesh.json",
            "Resources/Blender/M01_RIDGE_REWORK03/Layout_07_DiagonalCrest_mesh.json",
            "Resources/Blender/M01_RIDGE_REWORK04/Layout_02G3_BendPolish_mesh.json",
            "Resources/Blender/M01_RIDGE_REWORK05D/Layout_04_CrestPolish_mesh.json",
            "Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_06_mesh.json",
            "Resources/Blender/M01_RIDGE_APEX04/A5_LeftRockyShoulder_mesh.json"};
        [Serializable] sealed class Face { public int a,b,c,slot,parent,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene Scene; public GameObject Ridge,Study; public MeshFilter Filter,North,South;
            public TacticalMapView View; public MissionGroundSurface Ground; public Transform Player;
            public M01ChunkLayoutCorrect02Review Review; public Material[] Atlas; public Rect Bounds;
            public Camera Camera; public string MapPath,Guid;
        }
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("RIDGE_REWORK06C: "+message);}
        static T[] Active<T>(Scene s) where T:Behaviour=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(x=>x&&x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        static string Hash(string path){using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(stream));}
        static Data Read(string path)
        {
            Need(File.Exists(path),"missing export: "+path);var d=JsonUtility.FromJson<Data>(File.ReadAllText(path));
            Need(d!=null&&d.version==1&&d.vertices!=null&&d.faces!=null&&d.rim!=null&&d.cornerUV?.Length==d.faces.Length*3,"invalid export: "+path);return d;
        }
        static void Match(Mesh mesh,Data d)
        {
            Need(mesh&&mesh.isReadable&&mesh.vertexCount==d.faces.Length*3&&mesh.uv.SequenceEqual(d.cornerUV),"native/JSON mismatch");
            var vertices=mesh.vertices;var slots=Enumerable.Range(0,mesh.subMeshCount).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];int[] ids={f.a,f.b,f.c};Need(f.slot>=0&&f.slot<slots.Length&&ids.All(k=>k>=0&&k<d.vertices.Length),"bad face "+i);
                for(int j=0;j<3;j++){int k=i*3+j;Need(Vector3.Distance(vertices[k],d.vertices[ids[j]])<.001f,"native positions differ at face "+i);slots[f.slot].Add(k);}
            }
            for(int k=0;k<slots.Length;k++)Need(mesh.GetTriangles(k).SequenceEqual(slots[k]),"native indices differ");
        }
        static string BoundJson(string path)=>path==Target?OutJson:path==Source?SrcJson:path==Prior?PriorJson:null;
        static Context Open()
        {
            var s=SceneManager.GetActiveScene();Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&SceneManager.sceneCount==1&&s.isLoaded&&!s.isDirty&&s.path==ScenePath,"open one clean saved M01MountainAuthoringSandbox in idle Edit Mode");
            var roots=s.GetRootGameObjects();var ridge=roots.Single(r=>r.name=="M01 / RIDGE_LAYOUT_CORRECT02");var study=roots.Single(r=>r.name=="M01 / RIDGE_APEX03");
            Need(ridge.activeInHierarchy&&study.activeInHierarchy&&!ridge.transform.Find("Layout_10").gameObject.activeSelf&&!ridge.transform.Find("Layout_11").gameObject.activeSelf,"unexpected ridge/crown state");
            var fixedFilters=FixedNames.Select(n=>ridge.transform.Find(n).GetComponent<MeshFilter>()).Append(study.GetComponent<MeshFilter>()).ToArray();
            for(int i=0;i<fixedFilters.Length;i++)
            {
                var f=fixedFilters[i];Need(f&&f.gameObject.activeInHierarchy&&f.transform.localToWorldMatrix.Equals(Matrix4x4.identity)&&AssetDatabase.GetAssetPath(f.sharedMesh)==FixedMeshes[i],"select expected fixed reference: "+FixedMeshes[i]);Match(f.sharedMesh,Read(FixedJson[i]));
            }
            var filter=ridge.transform.Find("Layout_05").GetComponent<MeshFilter>();Need(filter&&filter.gameObject.activeInHierarchy&&filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"unexpected Layout_05 placement");
            var path=AssetDatabase.GetAssetPath(filter.sharedMesh);Need(BoundJson(path)!=null,"unexpected Layout_05 binding: "+path);Match(filter.sharedMesh,Read(BoundJson(path)));
            var obstacles=Active<RadarTerrainObstacle>(s);Need(obstacles.Length==14&&obstacles.Count(o=>o.transform.IsChildOf(ridge.transform))==13&&obstacles.Any(o=>o.gameObject==study)&&obstacles.Any(o=>o.gameObject==filter.gameObject),"unexpected obstacle hierarchy");
            Need(!filter.GetComponentsInChildren<MeshCollider>(true).Any(m=>m.enabled),"unexpected enabled mesh collider");
            var view=Active<TacticalMapView>(s).Single();var geo=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(s.path);var mapPath=AssetDatabase.GetAssetPath(geo);
            Need(geo&&!string.IsNullOrEmpty(guid)&&geo.SourceSceneGuid==guid&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&geo.ObstacleCount==14&&geo.HasBakedTerrainSection&&geo.SectionAltitude==Y,"missing isolated Y78 map");
            var review=ridge.GetComponent<M01ChunkLayoutCorrect02Review>();var atlas="ABC".Select(c=>AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Environment/M01MountainChunk02E/Faces_"+c+".mat")).ToArray();
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;var ground=Active<MissionGroundSurface>(s).Single();var cam=Active<ArcadeCameraFollow>(s).Single().GetComponent<Camera>();
            Need(review&&review.enabled&&atlas.All(m=>m)&&player&&ground.Data&&ground.Data.IsValid&&cam&&cam.orthographic,"missing review/camera/player/ground");
            var bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds;
            Need(Mathf.Abs(bounds.xMin+1100)<.01f&&Mathf.Abs(bounds.xMax-2200)<.01f&&Mathf.Abs(bounds.yMin+1400)<.01f&&Mathf.Abs(bounds.yMax-2550)<.01f,"operation bounds changed");
            return new Context{Scene=s,Ridge=ridge,Study=study,Filter=filter,North=fixedFilters[4],South=fixedFilters[5],View=view,Ground=ground,Player=player,Review=review,Atlas=atlas,Camera=cam,Bounds=bounds,MapPath=mapPath,Guid=guid};
        }
        static Mesh Build(Context c)
        {
            var src=AssetDatabase.LoadAssetAtPath<Mesh>(Source);var a=Read(SrcJson);var d=Read(OutJson);Match(src,a);
            Need(a.vertices.Length==2106&&a.faces.Length==4208&&d.vertices.Length>a.vertices.Length&&d.faces.Length>a.faces.Length&&a.rim.SequenceEqual(d.rim),"unexpected topology");
            for(int i=0;i<a.vertices.Length;i++)
            {
                var p=a.vertices[i];var q=d.vertices[i];
                Need(p.x==q.x&&p.z==q.z,"source XZ moved at "+i);
                Need((p.y>78.001f)==(q.y>78.001f),"source section sign changed at "+i);
                if((i>=1012&&i<2024)||(i<1012&&(i/23<=7||i/23>=34||i%23==0||i%23==22)))
                    Need(p.Equals(q),"protected vertex moved at "+i);
            }
            for(int i=0;i<d.rim.Length;i++)
            {
                int k=d.rim[i];Need(a.vertices[k].Equals(d.vertices[k]),"rim moved at "+k);
                var p=d.vertices[k];var q=d.vertices[d.rim[(i+1)%d.rim.Length]];int steps=Mathf.Max(1,Mathf.CeilToInt(new Vector2(q.x-p.x,q.z-p.z).magnitude/3f));
                for(int j=0;j<=steps;j++){var v=Vector3.Lerp(p,q,j/(float)steps);Need(c.Ground.Data.TrySample(v,out float h,out _,out _)&&v.y<h-2f,"rim not buried: "+v);}
            }
            var flat=new Vector3[d.faces.Length*3];var slots=Enumerable.Range(0,src.subMeshCount).Select(_=>new List<int>()).ToArray();
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];Need(f.slot>=0&&f.slot<slots.Length&&f.label>=0&&f.label<=2,"bad face slot or label");int[] ids={f.a,f.b,f.c};Need(ids.All(k=>k>=0&&k<d.vertices.Length),"bad face index");
                for(int j=0;j<3;j++){int k=i*3+j;flat[k]=d.vertices[ids[j]];slots[f.slot].Add(k);}
                Need(Vector3.Cross(flat[i*3+1]-flat[i*3],flat[i*3+2]-flat[i*3]).sqrMagnitude>1e-10f,"collapsed face "+i);
            }
            var m=new Mesh{name="Layout_05_CoherentFlank",indexFormat=flat.Length>65535?UnityEngine.Rendering.IndexFormat.UInt32:src.indexFormat};
            try
            {
                m.vertices=flat;m.uv=d.cornerUV;m.subMeshCount=slots.Length;for(int i=0;i<slots.Length;i++)m.SetTriangles(slots[i],i,false);
                m.RecalculateNormals();if(src.tangents.Length==src.vertexCount)m.RecalculateTangents();m.RecalculateBounds();Match(m,d);Need(Mathf.Abs(m.bounds.max.y-src.bounds.max.y)<.001f,"unexpected crest");return m;
            }
            catch{Object.DestroyImmediate(m);throw;}
        }
        static (Vector2[] edges,Vector2[] fill) Section(Context c)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(c.Scene,Y,out var edges,out var fill,out int n)&&n==14&&edges.Length>0&&fill.Length>0&&fill.Length%3==0,"Y78 union bake failed");return(edges,fill);
        }
        static void ValidateContour(Vector2[] before,Vector2[] after)
        {
            // TerrainSectionUnion emits pairs of boundary endpoints. The height cuts can
            // change tessellation/rounding, not the physical boundary. Test endpoints and
            // midpoints bidirectionally against the other set of segments.
            Need(before.Length%2==0&&after.Length%2==0,"unexpected section edge format");
            void Check(Vector2[] a,Vector2[] b)
            {
                const float tolerance=.05f;
                for(int i=0;i<a.Length;i+=2)
                {
                    foreach(var p in new[]{a[i],(a[i]+a[i+1])*.5f,a[i+1]})
                    {
                        bool found=false;
                        for(int j=0;j<b.Length;j+=2)
                        {
                            var u=b[j+1]-b[j];float den=u.sqrMagnitude;
                            float t=den>0?Mathf.Clamp01(Vector2.Dot(p-b[j],u)/den):0;
                            if((p-(b[j]+t*u)).sqrMagnitude<=tolerance*tolerance){found=true;break;}
                        }
                        Need(found,"Y78 contour moved near "+p);
                    }
                }
            }
            Check(before,after);Check(after,before);
        }
        static bool Same(SerializedProperty p,Vector2[] v){if(p==null||p.arraySize!=v.Length)return false;for(int i=0;i<v.Length;i++)if(!p.GetArrayElementAtIndex(i).vector2Value.Equals(v[i]))return false;return true;}
        static void Switch(Context c,Mesh mesh,bool refined)
        {
            Need(mesh,"missing target mesh");var selected=AssetDatabase.GetAssetPath(mesh);var selectedJson=BoundJson(selected);Need(selectedJson!=null,"unexpected selected asset");Match(mesh,Read(selectedJson));var before=Section(c);byte[] scene=File.ReadAllBytes(ScenePath),map=File.ReadAllBytes(c.MapPath);
            var pinned=FixedMeshes.Concat(FixedMeshes.Select(p=>p+".meta")).Concat(FixedJson).Concat(new[]{Source,Source+".meta",SrcJson,Prior,Prior+".meta",PriorJson}).ToArray();
            if(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Target)pinned=pinned.Concat(new[]{Target,Target+".meta",OutJson}).Distinct().ToArray();
            var otherBindings=Active<RadarTerrainObstacle>(c.Scene).Where(o=>o.gameObject!=c.Filter.gameObject).Select(o=>o.GetComponent<MeshFilter>()).Where(f=>f).ToDictionary(f=>f,f=>f.sharedMesh);
            var hashes=pinned.Select(Hash).ToArray();string backup="Library/TridentElite/RidgeRework06C/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            File.WriteAllLines(Path.Combine(backup,"PinnedSources.txt"),pinned.Select((p,i)=>hashes[i]+" "+p));
            try
            {
                c.Filter.sharedMesh=mesh;new Wall02MeshSculpt(c.Filter,c.Filter.transform).Validate("RIDGE_REWORK06C closed exterior");
                float down=-c.Camera.transform.forward.y;Need(down>.5f,"unexpected camera pitch");float depth=(c.Camera.transform.position.y-c.Player.position.y-mesh.bounds.max.y+Y-c.Camera.orthographicSize*c.Camera.transform.up.y)/down;
                Need(depth>c.Camera.nearClipPlane+5,"crest risks clipping; existing camera unchanged");
                var after=Section(c);ValidateContour(before.edges,after.edges);M01RidgeRework03Authoring.ValidateLayout05Macro(c.Scene,c.Bounds,before.fill,after.fill,c.Filter,c.North,c.South,c.View,c.Player,true);
                Need(otherBindings.All(k=>k.Key&&k.Key.sharedMesh==k.Value),"neighbor mesh binding changed");
                c.Review.Configure(c.Ridge.GetComponentsInChildren<MeshRenderer>().Append(c.Study.GetComponent<MeshRenderer>()).ToArray(),c.Atlas);
                c.Review.SetLayoutLabel(selected==Prior?"M01 / RIDGE_REWORK06B Layout_05 Flight Readability (14 solids)":refined?"M01 / RIDGE_REWORK06C Layout_05 Coherent Flank (14 solids)":"M01 / RIDGE_REWORK06 Layout_05 Long Ridge (14 solids)");EditorUtility.SetDirty(c.Review);
                EditorSceneManager.MarkSceneDirty(c.Scene);Need(EditorSceneManager.SaveScene(c.Scene),"scene save failed");MissionAutoMap.Refresh(c.View,true);
                var geo=c.View.GeographyData;var so=new SerializedObject(geo);
                Need(!c.Scene.isDirty&&AssetDatabase.GetAssetPath(geo)==c.MapPath&&geo.SourceSceneGuid==c.Guid&&geo.ObstacleCount==14&&geo.SectionAltitude==Y&&geo.HasBakedTerrainSection&&Same(so.FindProperty("terrainEdges"),after.edges)&&Same(so.FindProperty("terrainFill"),after.fill),"saved map differs from active section");
                Need(pinned.Select(Hash).SequenceEqual(hashes),"pinned source changed");Selection.activeGameObject=c.Filter.gameObject;Debug.Log("RIDGE_REWORK06C "+mesh.name+" selected; "+mesh.vertexCount/3+" facets; backup "+backup);
            }
            catch{File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(c.MapPath,map);AssetDatabase.ImportAsset(c.MapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);throw;}
        }
        [MenuItem(Menu+"Install Layout_05 coherent flank")] public static void Install()
        {
            var c=Open();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Target);if(existing){Match(existing,Read(OutJson));Switch(c,existing,true);return;}
            Need((AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Source||AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Prior)&&!AssetDatabase.IsValidFolder(Art),"partial outputs or wrong source; inspect before retry");
            var m=Build(c);bool folder=false;
            try{folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeRework06C"));Need(folder,"asset folder creation failed");AssetDatabase.CreateAsset(m,Target);AssetDatabase.SaveAssetIfDirty(m);Switch(c,m,true);}
            catch{if(folder)AssetDatabase.DeleteAsset(Art);if(m&&!AssetDatabase.Contains(m))Object.DestroyImmediate(m);throw;}
        }
        [MenuItem(Menu+"Previous Layout_05 (06)")] public static void Original()=>Switch(Open(),AssetDatabase.LoadAssetAtPath<Mesh>(Source),false);
        [MenuItem(Menu+"Previous 06B")] public static void PreviousB()=>Switch(Open(),AssetDatabase.LoadAssetAtPath<Mesh>(Prior),false);
        [MenuItem(Menu+"Refined Layout_05")] public static void Refined()=>Switch(Open(),AssetDatabase.LoadAssetAtPath<Mesh>(Target),true);
        [MenuItem(Menu+"Toggle Layout_05 end markers (Play Mode)")] public static void ToggleBounds()=>M01ChunkBoundsReview.Toggle("Layout_05");
        // A diagnostic X-ray of the raw target mesh section at the flight plane.
        // Not the live HUD, nor a prediction of the aircraft's collision radius.
        static void SaveSectionOverlay(string dir,string png,string output,MeshFilter target)
        {
            var fields=File.ReadAllLines(Path.Combine(dir,"index.csv"))[1].Split(',');
            Need(fields.Length>=13,"unexpected art capture index");
            float F(int i)=>float.Parse(fields[i],System.Globalization.CultureInfo.InvariantCulture);
            var center=new Vector3(F(1),F(2),F(3));var rot=Quaternion.Euler(F(7),F(8),0f);float size=F(9);
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                Need(tex.LoadImage(File.ReadAllBytes(png)),"cannot load captured PNG");
                Vector2 Project(Vector3 p)
                {
                    var d=Quaternion.Inverse(rot)*(p-center);
                    return new Vector2((.5f+d.x/(2*size*tex.width/tex.height))*tex.width-.5f,(.5f+d.y/(2*size))*tex.height-.5f);
                }
                void Dot(int x,int y,int radius,Color color)
                {
                    for(int dx=-radius;dx<=radius;dx++)for(int dy=-radius;dy<=radius;dy++)
                        if(dx*dx+dy*dy<=radius*radius&&x+dx>=0&&x+dx<tex.width&&y+dy>=0&&y+dy<tex.height)tex.SetPixel(x+dx,y+dy,color);
                }
                var vertices=target.sharedMesh.vertices.Select(target.transform.TransformPoint).ToArray();var tris=target.sharedMesh.triangles;
                const float h=78.001f;
                var lines=new List<Vector2>();
                for(int i=0;i<tris.Length;i+=3)
                {
                    var p=new[]{vertices[tris[i]],vertices[tris[i+1]],vertices[tris[i+2]]};var hit=new List<Vector3>(2);
                    for(int j=0;j<3;j++)
                    {
                        var u=p[j];var v=p[(j+1)%3];if((u.y>h)==(v.y>h))continue;
                        hit.Add(Vector3.LerpUnclamped(u,v,(h-u.y)/(v.y-u.y)));
                    }
                    if(hit.Count==2){lines.Add(Project(hit[0]));lines.Add(Project(hit[1]));}
                }
                foreach(int radius in new[]{3,1})for(int i=0;i<lines.Count;i+=2)
                {
                    var a=lines[i];var b=lines[i+1];int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)));
                    for(int k=0;k<=n;k++){var p=Vector2.Lerp(a,b,k/(float)n);Dot(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),radius,radius==3?new Color(.06f,.10f,.13f):Color.cyan);}
                }
                tex.Apply();File.WriteAllBytes(output,tex.EncodeToPNG());
            }
            finally{Object.DestroyImmediate(tex);}
        }
        [MenuItem(Menu+"Capture 06 / 06B / 06C comparison")] public static void CaptureComparison()
        {
            Open();string output="E:/Unity/air-combat-reviews/RIDGE_REWORK06C/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            try
            {
                foreach(int variant in new[]{0,1,2})
                {
                    if(variant==0)Original();else if(variant==1)PreviousB();else Refined();
                    var c=Open();string path=Path.Combine(output,new[]{"06_Original","06B","06C"}[variant]);Directory.CreateDirectory(path);
                    string[] dirs={ArtCapture.CaptureFit("Layout_05"),ArtCapture.CaptureTop("Layout_05"),ArtCapture.CapturePoint(-160,-750,1,1600,900,78),ArtCapture.CapturePoint(-210,-900,1,1600,900,78),ArtCapture.CapturePoint(-260,-1040,1,1600,900,78),ArtCapture.CapturePoint(-110,-640,1,1600,900,78)};
                    string[] names={"Overview","Top","NorthMass","SouthMass","SouthJoint","NorthJoint"};
                    for(int i=0;i<dirs.Length;i++)
                    {
                        var png=Directory.GetFiles(dirs[i],"*.png").Single();var file=Path.Combine(path,$"{i+1:D2}_{names[i]}.png");File.Copy(png,file);
                        if(i>=2)SaveSectionOverlay(dirs[i],png,Path.Combine(path,$"{i+1:D2}_{names[i]}_Y78.png"),c.Filter);
                    }
                }
            }
            finally{Refined();}
            Debug.Log("RIDGE_REWORK06C REVIEW: "+output);
        }
    }
}
