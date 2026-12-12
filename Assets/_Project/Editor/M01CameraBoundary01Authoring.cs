using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class M01CameraBoundary01Authoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base+"Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string SourceMap = Base+"Generated/MissionMaps/M01MountainAuthoringSandbox_f5b06ad1.asset";
        const string Study = M01CameraBoundary01.ScenePath;
        const string Menu = "Air Combat/Authoring/Missions/M01 CAMERA_BOUNDARY01/";
        static void Need(bool ok,string msg) { if(!ok) throw new InvalidOperationException("CAMERA_BOUNDARY01: "+msg); }
        static Scene Clean()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount==1 && s.isLoaded && !s.isDirty &&
                 !string.IsNullOrEmpty(s.path),"open one clean saved Edit Mode scene");
            return s;
        }
        static T Active<T>(Scene s) where T:Behaviour => s.GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<T>()).Single(c=>c.enabled&&c.gameObject.activeInHierarchy);
        static string MapPath(Scene s) => Base+"Generated/MissionMaps/"+s.name+"_"+
            AssetDatabase.AssetPathToGUID(s.path).Substring(0,8)+".asset";
        static void CheckPoints(SerializedProperty p,Vector2[] points)
        {
            Need(p!=null&&p.arraySize==points.Length,"section size changed");
            for(int i=0;i<points.Length;i++) Need(p.GetArrayElementAtIndex(i).vector2Value.Equals(points[i]),"section coordinate changed");
        }
        [MenuItem(Menu+"Install independent sandbox")]
        public static void Install()
        {
            Clean();
            if(File.Exists(Study)) { Open(); VerifySaved(); return; }
            var s=EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
            Need(AssetDatabase.GetAssetPath(Active<TacticalMapView>(s).GeographyData)==SourceMap,"unexpected alpine map");
            Need(!File.Exists(Study+".meta"),"partial sandbox");
            string mapPath=null; bool sceneCreated=false,mapCreated=false;
            try
            {
                Need(AssetDatabase.CopyAsset(Source,Study),"scene copy failed"); sceneCreated=true;
                var copy=EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
                mapPath=MapPath(copy); Need(!File.Exists(mapPath)&&!File.Exists(mapPath+".meta"),"map occupied");
                Need(AssetDatabase.CopyAsset(SourceMap,mapPath),"map copy failed"); mapCreated=true;
                var map=AssetDatabase.LoadAssetAtPath<MissionMapData>(mapPath);
                var so=new SerializedObject(map);
                so.FindProperty("sourceSceneGuid").stringValue=AssetDatabase.AssetPathToGUID(copy.path);
                so.FindProperty("sourceFingerprint").stringValue=""; so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(map);
                var view=Active<TacticalMapView>(copy); view.SetGeographyForAuthoring(map);
                var vs=new SerializedObject(view); vs.FindProperty("autoBakeMap").boolValue=false; vs.ApplyModifiedPropertiesWithoutUndo();
                var follow=Active<ArcadeCameraFollow>(copy);
                Need(follow.GetComponent<Camera>() && !follow.GetComponent<M01CameraBoundary01>(),"invalid camera");
                follow.gameObject.AddComponent<M01CameraBoundary01>();
                Active<M01ChunkLayoutCorrect02Review>(copy).SetLayoutLabel("M01 / CAMERA_BOUNDARY01 (alpine source)");
                EditorSceneManager.MarkSceneDirty(copy); Need(EditorSceneManager.SaveScene(copy),"save failed");
                EditorSceneManager.OpenScene(Study,OpenSceneMode.Single); VerifySaved();
            }
            catch
            {
                if(SceneManager.GetActiveScene().path!=Source) EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
                if(sceneCreated&&File.Exists(Study)) AssetDatabase.DeleteAsset(Study);
                if(mapCreated&&File.Exists(mapPath)) AssetDatabase.DeleteAsset(mapPath);
                throw;
            }
            Debug.Log("CAMERA_BOUNDARY01 installed; 1 Original / 2 Lead Clamp / 3 Soft Boundary. Art and flight review pending.");
        }
        [MenuItem(Menu+"Open saved sandbox")]
        public static void Open()
        {
            Clean(); Need(File.Exists(Study),"install first"); EditorSceneManager.OpenScene(Study,OpenSceneMode.Single);
        }
        [MenuItem(Menu+"Verify saved sandbox")]
        public static void VerifySaved()
        {
            var s=Clean(); Need(s.path==Study,"wrong sandbox");
            Need(Active<ArcadeCameraFollow>(s).GetComponent<M01CameraBoundary01>(),"camera review missing");
            var view=Active<TacticalMapView>(s);var map=view.GeographyData;
            var original=AssetDatabase.LoadAssetAtPath<MissionMapData>(SourceMap);
            Need(map&&original&&map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(s.path)&&
                 AssetDatabase.GetAssetPath(map)==MapPath(s)&&!view.AutoBakeMap&&map.HasBakedTerrainSection&&
                 map.SectionAltitude==78f&&map.ObstacleCount==original.ObstacleCount&&
                 map.Geography&&original.Geography&&map.Geography.imageContentsHash==original.Geography.imageContentsHash,"map binding changed");
            Need(TerrainSectionUnion.TryBakeForAuthoring(s,78f,out var edges,out var fill,out int count)&&
                 count==map.ObstacleCount&&edges.Length>0&&fill.Length>0,"invalid live section");
            foreach(var asset in new[]{map,original})
            {
                var so=new SerializedObject(asset);CheckPoints(so.FindProperty("terrainEdges"),edges);CheckPoints(so.FindProperty("terrainFill"),fill);
            }
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(s,Active<Mission01LaunchSequence>(s).OperationBounds,fill,view);
        }
    }
}
