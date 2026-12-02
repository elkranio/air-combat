using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace AirCombat
{
    internal static class Mission04CoastStudy
    {
        [MenuItem("Air Combat/Missions/M04 - Install WATER03A Coast Study")]
        static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            const string root = "Assets/_Project/";
            if (scene.path != root + "Scenes/Mission04_BridgeOperation.unity") { Debug.LogError("Open M04 first."); return; }
            foreach (var go in scene.GetRootGameObjects()) if (go.name == "M04 Coast Study") { Debug.LogWarning("Coast already installed."); return; }
            var folder = root + "Art/Environment/Mission04_BridgeOperation/";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "M04_Coast_Study.fbx");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!model || !shader) { Debug.LogError("Run Blender generator first and wait for import."); return; }
            var goModel = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            goModel.name = "M04 Coast Study";
            Undo.RegisterCreatedObjectUndo(goModel, "Install coast study");
            foreach (var renderer in goModel.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = renderer.sharedMaterials;
                for (int i=0;i<mats.Length;i++)
                {
                    var name = mats[i] ? mats[i].name : "Slate";
                    var path = folder + "Coast_" + name + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!mat) {
                        mat = new Material(shader);
                        mat.SetColor("_BaseColor", name.Contains("Moss") ? new Color32(104,120,76,255) : name.Contains("Light") ? new Color32(151,145,121,255) : name.Contains("Weathered") ? new Color32(119,113,94,255) : new Color32(91,98,91,255));
                        mat.SetFloat("_Smoothness",0); AssetDatabase.CreateAsset(mat,path);
                    }
                    mats[i]=mat;
                }
                renderer.sharedMaterials=mats;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            }
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); Selection.activeGameObject=goModel;
        }
    }
}
