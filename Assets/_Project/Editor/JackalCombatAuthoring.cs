using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class JackalCombatAuthoring
    {
        [MenuItem("Air Combat/Sandbox/Jackal - Install JACKAL06 (1 aircraft)")]
        private static void One() => Install(1);
        [MenuItem("Air Combat/Sandbox/Jackal - Install JACKAL06 (2 aircraft)")]
        private static void Two() => Install(2);
        [MenuItem("Air Combat/Sandbox/Jackal - Install JACKAL06 (3 aircraft)")]
        private static void Three() => Install(3);
        private static void Install(int count)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string path = "Assets/_Project/Scenes/CombatSandbox.unity";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Aircraft/Jackal.prefab");
            if (!prefab || !prefab.transform.Find("Visual/Nose cap")) { Debug.LogError("JACKAL06: accepted Jackal visual prefab missing."); return; }
            var scene = SceneManager.GetActiveScene();
            if (scene.path != path) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var encounters = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CombatSandboxEncounter>(true)).ToArray();
            if (encounters.Length != 1) { Debug.LogError("JACKAL06: expected one sandbox encounter."); return; }
            var so = new SerializedObject(encounters[0]);
            var mode = so.FindProperty("mode"); var asset = so.FindProperty("jackalPrefab"); var number = so.FindProperty("jackalCount");
            if (mode == null || asset == null || number == null) { Debug.LogError("JACKAL06: missing sandbox fields."); return; }
            mode.intValue = (int)CombatSandboxEncounter.SandboxMode.Jackal;
            asset.objectReferenceValue = prefab; number.intValue = count;
            so.ApplyModifiedProperties(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) { Debug.LogError("JACKAL06: save failed."); return; }
            Selection.activeGameObject = encounters[0].gameObject;
            Debug.Log($"JACKAL06: {count} aircraft. Play; R resets. Existing sandbox player/loadout preserved.");
        }
    }
}
