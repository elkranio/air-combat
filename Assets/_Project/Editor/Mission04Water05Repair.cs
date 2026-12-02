using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace AirCombat
{
    internal static class Mission04Water05Repair
    {
        const string Root = "Assets/_Project/";
        const string Folder = Root + "Art/Environment/Mission04_BridgeOperation/";
        [MenuItem("Air Combat/Missions/M04 - Repair and rotate WATER04")]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != Root + "Scenes/Mission04_BridgeOperation.unity") { Debug.LogError("Open M04 first."); return; }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "M04_Riverbed.fbx");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var grass = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Grass04.mat");
            var earth = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Earth04.mat");
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Water04.mat");
            if (!model || !lit || !grass || !earth || !waterMat) { Debug.LogError("Missing WATER04 assets; scene unchanged."); return; }
            var old = new System.Collections.Generic.List<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "M04 Riverbed" || t.name == "M04 Water04") { old.Add(t.gameObject); }
            if (old.Count == 0) { Debug.LogError("No WATER04 objects found."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Repair WATER04");
            var parent = new GameObject("M04 Environment"); Undo.RegisterCreatedObjectUndo(parent, "Environment");
            var land = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            Undo.RegisterCreatedObjectUndo(land, "Riverbed");
            land.name = "M04 Riverbed";
            land.transform.SetParent(parent.transform, true);
            foreach (var r in land.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mats[i] && mats[i].name.Contains("Earth") ? earth : grass;
                r.sharedMaterials = mats; r.shadowCastingMode = ShadowCastingMode.On;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            ResetMaterial(grass, lit, new Color32(117,134,90,255));
            ResetMaterial(earth, lit, new Color32(101,77,57,255));
            ResetMaterial(waterMat, lit, new Color32(48,108,130,255));
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Undo.RegisterCreatedObjectUndo(water, "Water");
            water.name = "M04 Water04";
            Undo.DestroyObjectImmediate(water.GetComponent<Collider>());
            water.transform.SetParent(parent.transform, false);
            water.transform.localPosition = new Vector3(0,-16,0);
            water.transform.localScale = new Vector3(400,1,400);
            var wr = water.GetComponent<MeshRenderer>(); wr.sharedMaterial = waterMat; wr.shadowCastingMode = ShadowCastingMode.Off;
            // Rotate the assembly, never overwrite the imported FBX orientation.
            parent.transform.rotation = Quaternion.Euler(0, 53, 0);
            foreach (var g in old) if (g && g != parent) Undo.DestroyObjectImmediate(g);
            foreach (var g in scene.GetRootGameObjects())
                if (g != parent && g.name == "M04 Environment" && g.transform.childCount == 0) Undo.DestroyObjectImmediate(g);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene); AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene); Selection.activeGameObject = parent;
            Debug.Log("WATER04 restored and rotated. No custom water shader.");
        }
        static void ResetMaterial(Material m, Shader shader, Color color)
        {
            Undo.RecordObject(m, "Restore WATER04 material");
            m.shader = shader; m.SetColor("_BaseColor", color); m.SetFloat("_Metallic",0); m.SetFloat("_Smoothness",0);
            EditorUtility.SetDirty(m);
        }
    }
}
