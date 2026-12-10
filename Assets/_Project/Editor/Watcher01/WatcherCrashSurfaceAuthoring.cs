using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class WatcherCrashSurfaceAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        private const string Label = "CRASH03 / surface response yard";
        [MenuItem("Air Combat/Sandbox/Combat/Watcher rock and water response (CRASH03)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("CRASH03: use saved Edit Mode after successful compilation.");
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("CRASH03: save dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new InvalidOperationException("CRASH03: existing destruction range required.");
            Material stone = Require("Assets/_Project/Art/Environment/Mission02_ConvoyInterdiction/M02_RockTop.mat");
            Material water = Require("Assets/_Project/Art/Environment/Mission04_BridgeOperation/Water04.mat");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            WatcherDestructionEncounter encounter = null;
            GameObject yard = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == Label) yard = root;
                foreach (var e in root.GetComponentsInChildren<WatcherDestructionEncounter>(true))
                {
                    if (encounter) throw new InvalidOperationException("CRASH03: ambiguous encounter.");
                    encounter = e;
                }
            }
            if (!encounter) throw new InvalidOperationException("CRASH03: encounter missing.");
            if (yard)
            {
                var saved = yard.GetComponent<CrashSurfaceReview>();
                if (!saved) throw new InvalidOperationException("CRASH03: existing yard lacks its manager.");
                encounter.ConfigureSurfaces(saved);
                Save(scene,yard); return;
            }
            yard = new GameObject(Label);
            SceneManager.MoveGameObjectToScene(yard,scene);
            try
            {
                // East/southeast and northeast, separated from western woodland
                // and the optional CRASH01 scale references. Top at y=.04.
                var r = Patch(yard.transform,"Rock / dry stone test",new Vector3(145f,.02f,-110f),new Vector3(150f,.04f,110f),stone);
                var w = Patch(yard.transform,"Water / splash test",new Vector3(155f,.02f,220f),new Vector3(160f,.04f,140f),water);
                var review = yard.AddComponent<CrashSurfaceReview>();
                review.Configure(r,w);
                encounter.ConfigureSurfaces(review);
                Save(scene,yard);
            }
            catch
            {
                if (yard) Object.DestroyImmediate(yard);
                throw;
            }
        }
        private static Material Require(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) throw new InvalidOperationException("CRASH03: missing " + path);
            return m;
        }
        private static Transform Patch(Transform parent,string label,Vector3 p,Vector3 size,Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = label; go.transform.SetParent(parent,false);
            go.transform.localPosition = p; go.transform.localScale = size;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }
        private static void Save(Scene scene,GameObject yard)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("CRASH03: scene save failed.");
            Selection.activeGameObject = yard;
            Debug.Log("CRASH03: surface yard ready. Rock at (145,-110), water at (155,220). F9 previews surface under player; R clears effects.");
        }
    }
}
