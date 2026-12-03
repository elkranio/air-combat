using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class JdamSandboxAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root+"Scenes/CombatSandbox.unity";
        [MenuItem("Air Combat/Sandbox/JDAM - Install JDAM01 Trial")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var encounters = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CombatSandboxEncounter>(true)).ToArray();
            var picket = AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/Environment/SAM01_Picket_Mobile.prefab");
            var warehouse = AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/Environment/BD01_SupplyWarehouse.prefab");
            var building = AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/Environment/PG02_ControlBuilding.prefab");
            if (encounters.Length != 1 || !picket || !warehouse || !building ||
                !picket.GetComponent<PicketHealth>() || !warehouse.GetComponent<DepotBuildingTarget>() || !building.transform.Find("Visual"))
            { Debug.LogError("JDAM01: missing encounter or target assets; unchanged."); return; }
            var so = new SerializedObject(encounters[0]);
            var mode = so.FindProperty("mode"); var p = so.FindProperty("jdamPicketPrefab");
            var w = so.FindProperty("jdamWarehousePrefab"); var b = so.FindProperty("jdamBuildingPrefab");
            var terrain = so.FindProperty("convoyTerrain");
            if (mode == null || p == null || w == null || b == null || terrain == null || !terrain.objectReferenceValue)
            { Debug.LogError("JDAM01: missing sandbox fields or terrain; unchanged."); return; }
            Undo.RecordObject(encounters[0],"Configure JDAM01");
            mode.intValue = (int)CombatSandboxEncounter.SandboxMode.Jdam;
            p.objectReferenceValue = picket; w.objectReferenceValue = warehouse; b.objectReferenceValue = building;
            so.ApplyModifiedProperties(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) { Debug.LogError("JDAM01: scene save failed."); return; }
            Selection.activeGameObject = encounters[0].gameObject;
            Debug.Log("JDAM01 installed: AC01 + JDAM, six passive targets. Hover to lock, RMB release, R reset. Existing sandbox player preserved.");
        }
    }
}
