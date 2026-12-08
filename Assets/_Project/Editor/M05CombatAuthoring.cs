using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M05CombatAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Missions/Mission05_Airshow.unity";
        [MenuItem("Air Combat/Authoring/Missions/M05 Bind first combat wave (COMBAT01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("M05 COMBAT01: wait for compile and exit Play Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05 COMBAT01: save or discard dirty scenes first.");
            var fighter = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Fighter.prefab");
            var bomber = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Bomber.prefab");
            var core = Require<Material>(Root + "Art/Aircraft/Dominion/Jackal/Jackal_Steel.mat");
            var trail = Require<Material>(Root + "Art/Weapons/AC01_TracerCore.mat");
            Require<SceneAsset>(ScenePath);
            foreach (var art in new[] { fighter, bomber })
                if (!art.GetComponent<MeshFilter>() || !art.GetComponent<MeshFilter>().sharedMesh)
                    throw new InvalidOperationException("M05 COMBAT01: invalid Harrier art.");
            var scene = SceneManager.GetActiveScene().path == ScenePath ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var mission = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            var carrier = scene.GetRootGameObjects().Single(r => r.name == "M05 / Dominion carrier exterior (C01)");
            var s = new SerializedObject(mission);
            bool first = !s.FindProperty("harrierFighter").objectReferenceValue;
            s.FindProperty("waveCarrier").objectReferenceValue = carrier.transform;
            s.FindProperty("harrierFighter").objectReferenceValue = fighter;
            s.FindProperty("harrierBomber").objectReferenceValue = bomber;
            s.FindProperty("gaussCore").objectReferenceValue = core;
            s.FindProperty("gaussTrail").objectReferenceValue = trail;
            if (first) s.FindProperty("startAfterAtlas").boolValue = true;
            s.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M05 COMBAT01: save failed.");
            Selection.activeGameObject = mission.gameObject;
            Debug.Log("M05 COMBAT01: saved asset bindings. Start After Atlas is enabled on first install; uncheck for the full loop.", mission);
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("M05 COMBAT01: missing " + path);
            return asset;
        }
    }
}
