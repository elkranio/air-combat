using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class M01MassifLightDebug01Authoring
    {
        const string Base="Assets/_Project/";
        const string Source=Base+"Scenes/Sandboxes/M01MassifStrip01Sandbox.unity";
        const string SourceMap=Base+"Generated/MissionMaps/M01MassifStrip01Sandbox_8846f8cf.asset";
        const string Menu="Air Combat/Authoring/Missions/M01 MASSIF_LIGHT_DEBUG01/";

        static void Need(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException("MASSIF_LIGHT_DEBUG01: "+message);
        }

        static Scene Clean()
        {
            var s=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount==1 && s.isLoaded &&
                 !s.isDirty && !string.IsNullOrEmpty(s.path),"open a clean saved scene in idle Edit Mode");
            return s;
        }

        static T Active<T>(Scene scene) where T:Behaviour =>
            scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>())
                .Single(c=>c.enabled && c.gameObject.activeInHierarchy);

        static string MapPath(Scene scene) => Base+"Generated/MissionMaps/"+scene.name+"_"+
            AssetDatabase.AssetPathToGUID(scene.path).Substring(0,8)+".asset";

        [MenuItem(Menu+"Install independent sandbox")]
        public static void Install()
        {
            var initial=Clean();
            Need(initial.path==Source,"open the saved MASSIF_STRIP01 first");
            M01MassifStrip01Authoring.VerifySaved();
            var view=Active<TacticalMapView>(initial);
            Need(view.GeographyData && AssetDatabase.GetAssetPath(view.GeographyData)==SourceMap,"unexpected source map");
            string target=M01MassifLightDebug01.ScenePath;
            Need(!File.Exists(target) && !File.Exists(target+".meta"),"sandbox already exists");
            string mapPath=null;
            bool sceneCreated=false,mapCreated=false;
            try
            {
                Need(AssetDatabase.CopyAsset(Source,target),"could not copy the saved sandbox");
                sceneCreated=true;
                var copy=EditorSceneManager.OpenScene(target,OpenSceneMode.Single);
                mapPath=MapPath(copy);
                Need(!File.Exists(mapPath) && !File.Exists(mapPath+".meta"),"diagnostic map path already occupied");
                Need(AssetDatabase.CopyAsset(SourceMap,mapPath),"could not copy the existing radar data");
                mapCreated=true;
                var map=AssetDatabase.LoadAssetAtPath<MissionMapData>(mapPath);
                var serialized=new SerializedObject(map);
                serialized.FindProperty("sourceSceneGuid").stringValue=AssetDatabase.AssetPathToGUID(copy.path);
                serialized.FindProperty("sourceFingerprint").stringValue="";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(map);

                var copiedView=Active<TacticalMapView>(copy);
                copiedView.SetGeographyForAuthoring(map);
                var viewData=new SerializedObject(copiedView);
                viewData.FindProperty("autoBakeMap").boolValue=false;
                viewData.ApplyModifiedPropertiesWithoutUndo();

                var rock=Active<RadarTerrainObstacle>(copy);
                var sun=copy.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>())
                    .Single(l=>l.enabled && l.type==LightType.Directional);
                rock.gameObject.AddComponent<M01MassifLightDebug01>().Configure(rock.GetComponent<MeshRenderer>(),sun);
                EditorSceneManager.MarkSceneDirty(copy);
                Need(EditorSceneManager.SaveScene(copy),"could not save the diagnostic sandbox");
                EditorSceneManager.OpenScene(target,OpenSceneMode.Single);
                VerifySaved();
            }
            catch
            {
                if(SceneManager.GetActiveScene().path!=Source)
                    EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
                if(sceneCreated && File.Exists(target))AssetDatabase.DeleteAsset(target);
                if(mapCreated && File.Exists(mapPath))AssetDatabase.DeleteAsset(mapPath);
                throw;
            }
        }

        [MenuItem(Menu+"Open saved sandbox")]
        public static void Open()
        {
            Clean();
            Need(File.Exists(M01MassifLightDebug01.ScenePath),"install the sandbox first");
            EditorSceneManager.OpenScene(M01MassifLightDebug01.ScenePath,OpenSceneMode.Single);
        }

        [MenuItem(Menu+"Verify diagnostic sandbox")]
        public static void VerifySaved()
        {
            var scene=Clean();
            Need(scene.path==M01MassifLightDebug01.ScenePath,"wrong diagnostic sandbox");
            var view=Active<TacticalMapView>(scene);
            var map=view.GeographyData;
            var baseline=AssetDatabase.LoadAssetAtPath<MissionMapData>(SourceMap);
            Need(map && baseline && map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(scene.path) &&
                AssetDatabase.GetAssetPath(map)==MapPath(scene) && !view.AutoBakeMap &&
                map.HasBakedTerrainSection && map.ObstacleCount==baseline.ObstacleCount &&
                map.WorldBounds==baseline.WorldBounds && map.SectionAltitude==baseline.SectionAltitude &&
                map.HasAirfield==baseline.HasAirfield && map.AirfieldPosition==baseline.AirfieldPosition &&
                map.AirfieldForward==baseline.AirfieldForward && map.Geography && baseline.Geography &&
                map.Geography.width==baseline.Geography.width && map.Geography.height==baseline.Geography.height &&
                map.Geography.imageContentsHash==baseline.Geography.imageContentsHash,"radar data changed");
            var rock=Active<RadarTerrainObstacle>(scene);
            Need(rock.GetComponent<MeshFilter>().sharedMesh && rock.GetComponent<M01MassifLightDebug01>() &&
                AssetDatabase.GetAssetPath(rock.GetComponent<MeshFilter>().sharedMesh).StartsWith(
                    Base+"Art/Environment/M01MassifStrip01/",StringComparison.Ordinal),"source mesh binding changed");
            Need(TerrainSectionUnion.TryBakeForAuthoring(scene,78f,out var edges,out var fill,out int count)
                && count==1 && edges.Length>0 && fill.Length>0,"invalid live section");
            var originalData=new SerializedObject(baseline);
            var data=new SerializedObject(map);
            CheckPoints(data.FindProperty("terrainEdges"),edges);
            CheckPoints(data.FindProperty("terrainFill"),fill);
            CheckPoints(originalData.FindProperty("terrainEdges"),edges);
            CheckPoints(originalData.FindProperty("terrainFill"),fill);
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(
                scene,Active<Mission01LaunchSequence>(scene).OperationBounds,fill,view);
        }

        static void CheckPoints(SerializedProperty p,Vector2[] points)
        {
            Need(p!=null && p.arraySize==points.Length,"radar section size changed");
            for(int i=0;i<points.Length;i++)Need(p.GetArrayElementAtIndex(i).vector2Value.Equals(points[i]),
                                                  "radar coordinate changed");
        }
    }
}
