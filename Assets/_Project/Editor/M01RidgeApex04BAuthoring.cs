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
    // Derived APEX04A art trial; no new scene, no new obstacle, no source changes.
    public static class M01RidgeApex04BAuthoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Source = Base + "Art/Environment/M01RidgeApex04/A2_CentralCascade.asset";
        const string Art = Base + "Art/Environment/M01RidgeApex04B";
        const string Target = Art + "/A3_TwinShoulderSaddle.asset";
        const string SourceExport = "Resources/Blender/M01_RIDGE_APEX04/A2_CentralCascade_mesh.json";
        const string Export = "Resources/Blender/M01_RIDGE_APEX04/A3_TwinShoulderSaddle_mesh.json";
        const string Menu = "Air Combat/Authoring/Missions/M01 RIDGE_APEX04B/";
        const string Root = "M01 / RIDGE_APEX03";
        const float Y = 78f;
        [Serializable] sealed class Face { public int a,b,c,slot,label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene Scene; public GameObject Ridge,Study; public MeshFilter Filter;
            public TacticalMapView View; public MissionGroundSurface Ground; public Transform Player;
            public M01ChunkLayoutCorrect02Review Review; public Material[] Atlas; public Rect Bounds;
            public Camera Camera; public string MapPath,Guid;
        }
        static void Need(bool b,string msg){if(!b)throw new InvalidOperationException("RIDGE_APEX04B: "+msg);}
        static T[] Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Where(x=>x&&x.enabled&&x.gameObject.activeInHierarchy).ToArray();
        static Context Open()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&SceneManager.sceneCount==1&&s.isLoaded&&!s.isDirty&&s.path==ScenePath,"open one clean saved M01MountainAuthoringSandbox in idle Edit Mode");
            var roots=s.GetRootGameObjects();var ridge=roots.Single(r=>r.name=="M01 / RIDGE_LAYOUT_CORRECT02");var study=roots.Single(r=>r.name==Root);
            Need(ridge.activeInHierarchy&&study.activeInHierarchy&&study.transform.localToWorldMatrix.Equals(Matrix4x4.identity),"select installed APEX04A first");
            Need(!ridge.transform.Find("Layout_10").gameObject.activeSelf&&!ridge.transform.Find("Layout_11").gameObject.activeSelf,"old crown enabled");
            var obstacles=Active<RadarTerrainObstacle>(s);Need(obstacles.Length==14&&obstacles.Count(o=>o.transform.IsChildOf(ridge.transform))==13&&obstacles.Any(o=>o.gameObject==study),"unexpected obstacle hierarchy");
            var filter=study.GetComponent<MeshFilter>();Need(filter&&filter.sharedMesh,"missing APEX03 mesh");
            var path=AssetDatabase.GetAssetPath(filter.sharedMesh);Need(path==Source||path==Target,"select APEX04A A2 first");
            var view=Active<TacticalMapView>(s).Single();var map=view.GeographyData;var guid=AssetDatabase.AssetPathToGUID(s.path);var mapPath=AssetDatabase.GetAssetPath(map);
            Need(map&&!string.IsNullOrEmpty(guid)&&map.SourceSceneGuid==guid&&mapPath==Base+"Generated/MissionMaps/"+s.name+"_"+guid.Substring(0,8)+".asset"&&map.ObstacleCount==14&&map.HasBakedTerrainSection&&map.SectionAltitude==Y,"missing isolated Y78 map");
            var review=ridge.GetComponent<M01ChunkLayoutCorrect02Review>();var atlas="ABC".Select(c=>AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Environment/M01MountainChunk02E/Faces_"+c+".mat")).ToArray();
            var player=new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;var ground=Active<MissionGroundSurface>(s).Single();var cam=Active<ArcadeCameraFollow>(s).Single().GetComponent<Camera>();
            Need(review&&review.enabled&&atlas.All(m=>m)&&player&&ground.Data&&ground.Data.IsValid&&cam&&cam.orthographic,"missing review/camera/player/ground");
            return new Context{Scene=s,Ridge=ridge,Study=study,Filter=filter,View=view,Ground=ground,Player=player,Review=review,Atlas=atlas,Camera=cam,Bounds=Active<Mission01LaunchSequence>(s).Single().OperationBounds,MapPath=mapPath,Guid=guid};
        }
        static Mesh Build(Context c)
        {
            Need(File.Exists(Export),"run the APEX04 refine_b.py generator first");
            var d=JsonUtility.FromJson<Data>(File.ReadAllText(Export));Need(d!=null&&d.version==1&&d.faces.Length==7364&&d.cornerUV.Length==d.faces.Length*3&&d.rim.Length==216,"unexpected APEX04B export");
            for(int i=0;i<d.rim.Length;i++)
            {
                var a=d.vertices[d.rim[i]];var b=d.vertices[d.rim[(i+1)%d.rim.Length]];int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z))/3f));
                for(int j=0;j<=steps;j++){var p=Vector3.Lerp(a,b,j/(float)steps);Need(c.Ground.Data.TrySample(p,out float g,out _,out _)&&p.y<g-2,"rim not buried: "+p);}
            }
            var vertices=new Vector3[d.faces.Length*3];
            for(int i=0;i<d.faces.Length;i++)
            {
                var f=d.faces[i];Need(f.slot==0&&f.label>=0&&f.label<=2,"wrong atlas label");vertices[i*3]=d.vertices[f.a];vertices[i*3+1]=d.vertices[f.b];vertices[i*3+2]=d.vertices[f.c];
                float minX=f.label%2*.5f,minY=f.label==2?0f:.5f;
                for(int j=0;j<3;j++){var uv=d.cornerUV[i*3+j];Need(uv.x>minX&&uv.x<minX+.5f&&uv.y>minY&&uv.y<minY+.5f,"atlas UV escaped quadrant");}
            }
            var m=new Mesh{name="A3_TwinShoulderSaddle",vertices=vertices,uv=d.cornerUV};m.triangles=Enumerable.Range(0,vertices.Length).ToArray();m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            var src=AssetDatabase.LoadAssetAtPath<Mesh>(Source);Need(src&&Vector3.Distance(src.bounds.min,m.bounds.min)<.01f&&Vector3.Distance(src.bounds.max,m.bounds.max)<.01f,"source macro bounds changed");
            var original=JsonUtility.FromJson<Data>(File.ReadAllText(SourceExport));var flat=src.vertices;var indices=src.triangles;
            Need(original!=null&&flat.Length==original.faces.Length*3&&indices.Length==flat.Length,"native A2/export count mismatch");
            Need(original.vertices.Length==d.vertices.Length&&original.faces.Length==d.faces.Length&&original.rim.SequenceEqual(d.rim)&&original.cornerUV.SequenceEqual(d.cornerUV),"A2 topology/atlas size or data changed");
            for(int i=0;i<original.vertices.Length;i++){var a=original.vertices[i];var b=d.vertices[i];Need(a.x==b.x&&a.z==b.z&&(a.y>78.001f)==(b.y>78.001f),"XZ footprint or Y78 side changed at vertex "+i);}
            for(int i=0;i<original.faces.Length;i++)
            {
                var a=original.faces[i];var b=d.faces[i];Need(a.a==b.a&&a.b==b.b&&a.c==b.c&&a.slot==b.slot&&a.label==b.label,"source face changed at "+i);
                var p=original.vertices[a.a];var q=original.vertices[a.b];var r=original.vertices[a.c];
                float min=Mathf.Min(p.y,Mathf.Min(q.y,r.y)),max=Mathf.Max(p.y,Mathf.Max(q.y,r.y));
                if(min<=78.001f&&max>=78.001f)Need(p.Equals(d.vertices[a.a])&&q.Equals(d.vertices[a.b])&&r.Equals(d.vertices[a.c]),"Y78 crossing face changed at "+i);
            }
            for(int i=0;i<original.faces.Length;i++){var f=original.faces[i];Need(Vector3.Distance(flat[indices[3*i]],original.vertices[f.a])<.001f&&Vector3.Distance(flat[indices[3*i+1]],original.vertices[f.b])<.001f&&Vector3.Distance(flat[indices[3*i+2]],original.vertices[f.c])<.001f,"native A2 differs from source export at face "+i);}
            return m;
        }
        static (Vector2[] edges,Vector2[] fill) Section(Context c)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(c.Scene,Y,out var edges,out var fill,out int n)&&n==14&&edges.Length>0&&fill.Length>0,"Y78 union bake failed");return(edges,fill);
        }
        static bool Same(SerializedProperty p,Vector2[] v){if(p==null||p.arraySize!=v.Length)return false;for(int i=0;i<v.Length;i++)if(!p.GetArrayElementAtIndex(i).vector2Value.Equals(v[i]))return false;return true;}
        static void Switch(Context c,Mesh mesh,bool refined)
        {
            Need(mesh,"missing target mesh");var before=Section(c);byte[] scene=File.ReadAllBytes(ScenePath),map=File.ReadAllBytes(c.MapPath);
            string backup="Library/TridentElite/RidgeApex04B/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            try
            {
                c.Filter.sharedMesh=mesh;new Wall02MeshSculpt(c.Filter,c.Study.transform).Validate("APEX04B closed exterior");
                float down=-c.Camera.transform.forward.y;Need(down>.5f,"unexpected camera pitch");float depth=(c.Camera.transform.position.y-c.Player.position.y-mesh.bounds.max.y+Y-c.Camera.orthographicSize*c.Camera.transform.up.y)/down;
                Need(depth>c.Camera.nearClipPlane+5,"crest risks clipping; existing camera unchanged");
                var after=Section(c);M01RidgeApex02Authoring.ValidateApex03Routes(c.Scene,c.View,c.Player,c.Bounds,before.fill,after.fill);
                c.Review.Configure(c.Ridge.GetComponentsInChildren<MeshRenderer>().Append(c.Study.GetComponent<MeshRenderer>()).ToArray(),c.Atlas);
                c.Review.SetLayoutLabel(refined?"M01 / RIDGE_APEX04B Twin Shoulder Saddle (14 solids)":"M01 / RIDGE_APEX04A Central Cascade (14 solids)");EditorUtility.SetDirty(c.Review);
                EditorSceneManager.MarkSceneDirty(c.Scene);Need(EditorSceneManager.SaveScene(c.Scene),"scene save failed");MissionAutoMap.Refresh(c.View,true);
                var geo=c.View.GeographyData;var so=new SerializedObject(geo);
                Need(!c.Scene.isDirty&&AssetDatabase.GetAssetPath(geo)==c.MapPath&&geo.SourceSceneGuid==c.Guid&&geo.ObstacleCount==14&&geo.SectionAltitude==Y&&geo.HasBakedTerrainSection&&Same(so.FindProperty("terrainEdges"),after.edges)&&Same(so.FindProperty("terrainFill"),after.fill),"saved map differs from active section");
                Selection.activeGameObject=c.Study;Debug.Log("RIDGE_APEX04B "+mesh.name+" selected; "+mesh.vertexCount/3+" facets; backup "+backup);
            }
            catch
            {
                File.WriteAllBytes(ScenePath,scene);File.WriteAllBytes(c.MapPath,map);AssetDatabase.ImportAsset(c.MapPath,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);throw;
            }
        }
        [MenuItem(Menu+"Install A3")] public static void Install()
        {
            var c=Open();var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Target);if(existing){Switch(c,existing,true);return;}
            Need(AssetDatabase.GetAssetPath(c.Filter.sharedMesh)==Source&&!AssetDatabase.IsValidFolder(Art),"partial outputs or wrong source; inspect before retry");
            var m=Build(c);bool folder=false;
            try{folder=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RidgeApex04B"));Need(folder,"asset folder creation failed");AssetDatabase.CreateAsset(m,Target);AssetDatabase.SaveAssetIfDirty(m);Switch(c,m,true);}
            catch{if(folder)AssetDatabase.DeleteAsset(Art);if(m&&!AssetDatabase.Contains(m))Object.DestroyImmediate(m);throw;}
        }
        [MenuItem(Menu+"Original A2")] public static void Original()=>Switch(Open(),AssetDatabase.LoadAssetAtPath<Mesh>(Source),false);
        [MenuItem(Menu+"Refined A3")] public static void Refined()=>Switch(Open(),AssetDatabase.LoadAssetAtPath<Mesh>(Target),true);
        static string[] Capture()=>new[]{ArtCapture.CaptureFit(Root),ArtCapture.CaptureTop(Root),ArtCapture.CapturePoint(646,1212,1,1600,900,175),ArtCapture.CapturePoint(520,1002,1,1600,900,130),ArtCapture.CapturePoint(764,1010,1,1600,900,140),ArtCapture.CapturePoint(643,1068,1,1600,900,150),ArtCapture.CapturePoint(630,965,1,1600,900,135),ArtCapture.CapturePoint(474,841,1,1600,900,103)};
        [MenuItem(Menu+"Capture A2/A3 to review folder")] public static void CaptureComparison()
        {
            Open();string output="E:/Unity/air-combat-reviews/APEX04B/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            string[] names={"Overview","Top","Peak","Left","Right","Saddle","LowerSaddle","Joint"};
            foreach(bool refined in new[]{false,true})
            {
                if(refined)Refined();else Original();string path=Path.Combine(output,refined?"A3_TwinShoulderSaddle":"A2_CentralCascade");Directory.CreateDirectory(path);var dirs=Capture();
                for(int i=0;i<dirs.Length;i++){var file=Directory.GetFiles(dirs[i],"*.png").Single();File.Copy(file,Path.Combine(path,$"{i+1:D2}_{names[i]}.png"));}
            }
            Debug.Log("RIDGE_APEX04B REVIEW: "+output);
        }
    }
}
