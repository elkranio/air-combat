using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace AirCombat
{
    public static class M01RockColor02Authoring
    {
        const string Base="Assets/_Project/";
        const string Source=Base+"Scenes/Sandboxes/M01MassifEast02D2_POLISH02Sandbox.unity";
        const string SourceMesh=Base+"Art/Environment/M01MassifEast02D/MASSIF_EAST02D2_POLISH02_Exterior.asset";
        const string Art=Base+"Art/Environment/M01RockColor02";
        const string Detail=Art+"/ROCK_DETAIL01_C.asset";
        const string Menu="Air Combat/Authoring/Missions/M01 MASSIF_EAST02D/ROCK_COLOR02/";
        const float Altitude=78;

        static void Need(bool condition,string message)
        {
            if(!condition)throw new InvalidOperationException("ROCK_COLOR02: "+message);
        }

        static Scene Clean()
        {
            var scene=SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount==1 && scene.isLoaded &&
                 !scene.isDirty && !string.IsNullOrEmpty(scene.path),"open a clean saved scene in Edit Mode");
            return scene;
        }

        static T Active<T>(Scene scene) where T:Behaviour =>
            scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>())
                .Single(x=>x.enabled && x.gameObject.activeInHierarchy);

        static MeshFilter Filter(Scene scene)
        {
            var rock=Active<RadarTerrainObstacle>(scene);
            var filter=rock.GetComponent<MeshFilter>();
            Need(filter && filter.sharedMesh && AssetDatabase.GetAssetPath(filter.sharedMesh)==SourceMesh &&
                 filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity) &&
                 !rock.GetComponentsInChildren<MeshCollider>().Any(c=>c.enabled),"unexpected reference mesh or collider");
            return filter;
        }

        static string MapPath(Scene scene) => Base+"Generated/MissionMaps/"+scene.name+"_"+
            AssetDatabase.AssetPathToGUID(scene.path).Substring(0,8)+".asset";

        static (Vector2[] edges,Vector2[] fill) Section(Scene scene)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(scene,Altitude,out var edges,out var fill,out int count)
                && count==1 && edges.Length>0 && fill.Length>0,"invalid live flight section");
            return (edges,fill);
        }

        static void CheckMap(Scene scene,Vector2[] edges,Vector2[] fill)
        {
            var view=Active<TacticalMapView>(scene);
            var map=view.GeographyData;
            Need(map && map.SourceSceneGuid==AssetDatabase.AssetPathToGUID(scene.path) &&
                AssetDatabase.GetAssetPath(map)==MapPath(scene) && map.SectionAltitude==Altitude &&
                map.HasBakedTerrainSection && map.ObstacleCount==1,"invalid isolated map binding");
            var data=new SerializedObject(map);
            CheckPoints(data.FindProperty("terrainEdges"),edges);
            CheckPoints(data.FindProperty("terrainFill"),fill);
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(
                scene,Active<Mission01LaunchSequence>(scene).OperationBounds,fill,view);
        }

        static void CheckPoints(SerializedProperty property,Vector2[] points)
        {
            Need(property!=null && property.arraySize==points.Length,"map section size mismatch");
            for(int i=0;i<points.Length;i++)Need(property.GetArrayElementAtIndex(i).vector2Value.Equals(points[i]),
                                                  "saved map section mismatch");
        }

        static IEnumerable<(Vector3 p,Vector2 uv)> Crossing(Mesh mesh,float altitude)
        {
            var vertices=mesh.vertices;
            var uv=mesh.uv;
            var tri=mesh.GetTriangles(0);
            for(int i=0;i<tri.Length;i+=3)
            {
                int a=tri[i],b=tri[i+1],c=tri[i+2];
                float y=vertices[a].y,w=vertices[b].y,z=vertices[c].y;
                if(Mathf.Min(y,w,z)>altitude || Mathf.Max(y,w,z)<altitude) continue;
                yield return (vertices[a],uv[a]);yield return (vertices[b],uv[b]);yield return (vertices[c],uv[c]);
            }
        }

        static void Match(Mesh original,Mesh detail)
        {
            Need(original && detail && original.vertexCount==33240 && detail.vertexCount==34806 &&
                 M01RockColor02Review.GeometrySignature(original)==M01RockColor02Review.OriginalSignature &&
                 M01RockColor02Review.GeometrySignature(detail)==M01RockColor02Review.DetailSignature,
                 "ordered positions, normals, indices or bounds differ from the live reference controls");
            Need(Crossing(original,Altitude).SequenceEqual(Crossing(detail,Altitude)) &&
                 Crossing(original,Altitude+.001f).SequenceEqual(Crossing(detail,Altitude+.001f)),
                 "protected crossing triangle or UV changed");
        }

        [MenuItem(Menu+"Install independent scene")]
        public static void Install()
        {
            var source=Clean();
            Need(source.path==Source,"open the saved POLISH02 source first");
            string study=M01RockColor02Review.ScenePath;
            Need(!File.Exists(study) && !File.Exists(study+".meta") && !AssetDatabase.IsValidFolder(Art),
                 "review exists or partial outputs are present");
            var original=Filter(source).sharedMesh;
            var (originalEdges,originalFill)=Section(source);
            CheckMap(source,originalEdges,originalFill);
            Mesh detail=null;
            string mapPath=null;
            bool sceneCreated=false,mapOwned=false,folderCreated=false;
            try
            {
                detail=M01RockDetail01Review.BuildCurrentC(original);
                Match(original,detail);
                Need(AssetDatabase.CopyAsset(Source,study),"could not copy the saved source scene");
                sceneCreated=true;
                var scene=EditorSceneManager.OpenScene(study,OpenSceneMode.Single);
                mapPath=MapPath(scene);
                Need(!File.Exists(mapPath) && !File.Exists(mapPath+".meta"),"isolated map path occupied");
                mapOwned=true;
                var filter=Filter(scene);
                filter.sharedMesh=detail;
                new Wall02MeshSculpt(filter,filter.transform).Validate("ROCK_COLOR02 / Detail C");
                var (edges,fill)=Section(scene);
                Need(edges.SequenceEqual(originalEdges) && fill.SequenceEqual(originalFill),"live C union differs from Original");
                filter.sharedMesh=original;
                folderCreated=!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01RockColor02"));
                Need(folderCreated,"could not create isolated art folder");
                detail.name="ROCK_DETAIL01_C";
                detail.hideFlags=HideFlags.None;
                AssetDatabase.CreateAsset(detail,Detail);
                AssetDatabase.SaveAssetIfDirty(detail);
                filter.gameObject.AddComponent<M01RockColor02Review>().Configure(detail);
                Active<M01ChunkLayoutCorrect02Review>(scene).SetLayoutLabel("M01 / ROCK_COLOR02");
                EditorSceneManager.MarkSceneDirty(scene);
                var view=Active<TacticalMapView>(scene);
                MissionAutoMap.Refresh(view,true);
                Need(EditorSceneManager.SaveScene(scene),"could not save isolated review");
                MissionAutoMap.Refresh(view,true);
                Need(!scene.isDirty,"map refresh left the scene dirty");
                EditorSceneManager.OpenScene(study,OpenSceneMode.Single);
                VerifySaved();
            }
            catch
            {
                if(SceneManager.GetActiveScene().path!=Source)
                    EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
                if(sceneCreated && File.Exists(study)) AssetDatabase.DeleteAsset(study);
                if(mapOwned && File.Exists(mapPath)) AssetDatabase.DeleteAsset(mapPath);
                if(folderCreated) AssetDatabase.DeleteAsset(Art);
                if(detail && !AssetDatabase.Contains(detail)) Object.DestroyImmediate(detail);
                throw;
            }
        }

        [MenuItem(Menu+"Open saved review")]
        public static void Open()
        {
            Clean();
            Need(File.Exists(M01RockColor02Review.ScenePath),"install the review scene first");
            EditorSceneManager.OpenScene(M01RockColor02Review.ScenePath,OpenSceneMode.Single);
        }

        [MenuItem(Menu+"Verify saved review")]
        public static void VerifySaved()
        {
            var scene=Clean();
            Need(scene.path==M01RockColor02Review.ScenePath,"wrong review scene");
            var original=Filter(scene).sharedMesh;
            var review=Active<M01RockColor02Review>(scene);
            var detail=new SerializedObject(review).FindProperty("detail").objectReferenceValue as Mesh;
            Need(detail && AssetDatabase.GetAssetPath(detail)==Detail,"missing isolated Detail C");
            Match(original,detail);
            var (edges,fill)=Section(scene);
            CheckMap(scene,edges,fill);
        }
    }
}
