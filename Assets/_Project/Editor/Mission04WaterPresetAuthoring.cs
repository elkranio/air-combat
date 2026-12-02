using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class Mission04WaterPresetAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Mission04_BridgeOperation.unity";
        private const string BaselinePath = "Assets/_Project/Art/Environment/Mission04_BridgeOperation/Water04.mat";
        private const string Vendor = "Assets/ThirdParty/Uber Stylized Water/Template Materials/UWa-Template-";
        private static readonly string[] PresetFiles = { "Murky", "Wavy", "Clear", "Wavy 2", "Tropical", "Genshin", "Anime", "OldSchool" };

        [MenuItem("Air Combat/Missions/M04 - Install WATER08 Preset Trial")]
        private static void Install() => SetTrial(true);
        [MenuItem("Air Combat/Missions/M04 - Remove WATER08 Preset Trial")]
        private static void Remove() => SetTrial(false);

        private static void SetTrial(bool install)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) { Debug.LogError("WATER08: open M04 first."); return; }
            var matches = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name == "M04 Water04").ToArray();
            if (matches.Length != 1 || !matches[0].TryGetComponent<MeshRenderer>(out var renderer))
            { Debug.LogError("WATER08: expected one M04 Water04 renderer; unchanged."); return; }
            var flat = AssetDatabase.LoadAssetAtPath<Material>(BaselinePath);
            if (!flat) { Debug.LogError("WATER08: missing baseline; unchanged."); return; }
            var trial = renderer.GetComponent<Mission04WaterPresetTrial>();
            if (!install && !trial) { Debug.Log("WATER08: no trial installed."); return; }
            var materials = new Material[PresetFiles.Length];
            if (install)
                for (int i = 0; i < materials.Length; i++)
                {
                    string path = Vendor + PresetFiles[i] + ".mat";
                    materials[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!materials[i] || !materials[i].shader || materials[i].shader.name != "UberStylizedWater")
                    { Debug.LogError("WATER08: missing or unexpected shader at " + path + "; unchanged."); return; }
                }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("WATER08 preset trial");
            Undo.RecordObject(renderer, "Restore flat baseline");
            renderer.sharedMaterial = flat;
            var oldMotion = renderer.GetComponent<Mission04WaterMotion>();
            if (oldMotion) Undo.DestroyObjectImmediate(oldMotion);
            renderer.SetPropertyBlock(null);
            if (install)
            {
                if (!trial) trial = Undo.AddComponent<Mission04WaterPresetTrial>(renderer.gameObject);
                Undo.RecordObject(trial, "Bind water presets");
                trial.Configure(flat, materials);
                EditorUtility.SetDirty(trial);
            }
            else Undo.DestroyObjectImmediate(trial);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) { Debug.LogError("WATER08: scene save failed."); return; }
            Selection.activeGameObject = renderer.gameObject;
            Debug.Log(install ? "WATER08 installed. Play: 0 flat, 1-3 tuned presets, F8 panel, R reset." : "WATER08 removed; flat baseline restored.");
        }
    }
}
