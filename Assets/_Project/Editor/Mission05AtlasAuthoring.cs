using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // SERVICE04: add only a scene instance and its binding to the existing M05.
    public static class Mission05AtlasAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Missions/Mission05_Airshow.unity";
        private const string PrefabPath = "Assets/_Project/Prefabs/Aircraft/AT01_Atlas.prefab";
        // ROUTE02: inland loop around the relocated show and runway.
        private const float Leg = 1520f, CrossLeg = 1010f, Radius = 180f;
        private static readonly Vector3 RouteStart = new Vector3(-1450f, 92f, -1520f);

        [MenuItem("Air Combat/Authoring/Legacy/Missions/M05 Bind Atlas (SERVICE04)")]
        private static void FromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Bind();
        }

        public static void Bind()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("SERVICE04: exit Play Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("SERVICE04: save or discard dirty scenes first.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab || !AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("SERVICE04: existing M05 and accepted Atlas prefab required.");
            var scene = SceneManager.GetActiveScene().path == ScenePath ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var mission = roots.SelectMany(r => r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            if (!mission.GetComponent<FlightSession>() || !mission.GetComponent<TacticalMapView>())
                throw new InvalidOperationException("SERVICE04: missing M05 session/map binding.");
            var current = new SerializedObject(mission).FindProperty("atlasService").objectReferenceValue as AtlasDocking;
            if (current)
            {
                Selection.activeGameObject = mission.gameObject;
                Debug.Log("SERVICE04: already bound; preserved scene and Skip Airshow setting.", mission);
                return;
            }
            if (roots.Any(r => r.GetComponentsInChildren<AtlasDocking>(true).Length != 0 ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r) == PrefabPath))
                throw new InvalidOperationException("SERVICE04: unbound Atlas already exists; refusing to duplicate.");
            if (!prefab.transform.Find("RearMouth") || !prefab.transform.Find("Berth") ||
                !prefab.transform.Find("DropExit"))
                throw new InvalidOperationException("SERVICE04: missing accepted Atlas sockets.");

            // The centerline rectangle, model, aft capture corridor and forward
            // departure fit with a conservative 250-unit envelope inside M05.
            Rect bounds = mission.OperationBounds;
            var min = new Vector2(RouteStart.x - 250f, RouteStart.z - Radius - 250f);
            var max = new Vector2(RouteStart.x + CrossLeg + 2f * Radius + 250f,
                RouteStart.z + Leg + Radius + 250f);
            if (min.x < bounds.xMin || min.y < bounds.yMin || max.x > bounds.xMax || max.y > bounds.yMax)
                throw new InvalidOperationException("SERVICE04: holding route does not fit current operation boundary.");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            if (!instance) throw new InvalidOperationException("SERVICE04: Atlas instance creation failed.");
            Undo.RegisterCreatedObjectUndo(instance, "SERVICE04 Atlas instance");
            instance.name = "M05 / AT01 Atlas";
            instance.transform.SetPositionAndRotation(RouteStart, Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            var service = Undo.AddComponent<AtlasDocking>(instance);
            service.ConfigureMissionRoute(instance.transform, Leg, CrossLeg, Radius);
            EditorUtility.SetDirty(service);
            Undo.RecordObject(mission, "SERVICE04 mission rendezvous");
            mission.ConfigureAtlasForAuthoring(service);
            EditorUtility.SetDirty(mission);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("SERVICE04: scene save failed.");
            Selection.activeGameObject = mission.gameObject;
            Debug.Log("SERVICE04: Atlas bound. Skip Airshow enabled on Mission05Airshow; Play/R test rendezvous, disable to fly full mission.", mission);
        }
    }
}
