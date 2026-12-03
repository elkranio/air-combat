using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    internal static class ViperCombatAuthoring
    {
        const string Root = "Assets/_Project/";
        const string ScenePath = Root + "Scenes/CombatSandbox.unity";
        const string ViperPath = Root + "Prefabs/Aircraft/Viper.prefab";
        const string RocketPath = Root + "Prefabs/Aircraft/ViperRocket.prefab";
        const string Art = Root + "Art/Aircraft/Dominion/Viper";
        const string RocketArt = Art + "/Projectile";

        [MenuItem("Air Combat/Sandbox/Viper - Install VIPER04 Combat Trial")]
        static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var encounters = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CombatSandboxEncounter>(true)).ToArray();
            var viper = AssetDatabase.LoadAssetAtPath<GameObject>(ViperPath);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (encounters.Length != 1 || !viper || !shader || !shader.isSupported || !AssetDatabase.IsValidFolder(Art))
            { Debug.LogError("VIPER04: missing model, shader, art folder or unique sandbox encounter; unchanged."); return; }
            var visual = viper.transform.Find("Visual");
            if (!visual || new[] {"L rocket 1", "L rocket 2", "R rocket 1", "R rocket 2"}.Any(n =>
                !visual.Find(n) || !visual.Find(n + " collar") || visual.Find(n).GetComponent<MeshFilter>() == null || visual.Find(n).GetComponent<MeshFilter>().sharedMesh == null))
            { Debug.LogError("VIPER04: expected Viper visual stores not found; unchanged."); return; }
            var so = new SerializedObject(encounters[0]);
            var mode = so.FindProperty("mode"); var aircraft = so.FindProperty("viperPrefab");
            var rocketField = so.FindProperty("viperRocketPrefab");
            if (mode == null || aircraft == null || rocketField == null)
            { Debug.LogError("VIPER04: sandbox integration fields missing; unchanged."); return; }
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RocketPath);
                if (!prefab) prefab = CreateRocket(visual, shader);
                var projectile = prefab.GetComponent<ViperRocketProjectile>();
                if (!projectile || !prefab.GetComponentInChildren<LineRenderer>()) throw new InvalidOperationException("VIPER04: existing projectile prefab is invalid.");
                Undo.RecordObject(encounters[0], "Configure VIPER04");
                mode.intValue = (int)CombatSandboxEncounter.SandboxMode.Viper;
                aircraft.objectReferenceValue = viper; rocketField.objectReferenceValue = projectile;
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("VIPER04 scene save failed.");
                Selection.activeGameObject = encounters[0].gameObject;
                Debug.Log("VIPER04 installed. Play: existing Kestrel vs Viper. R resets. Existing mode IDs and assets preserved.");
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        private static GameObject CreateRocket(Transform visual, Shader shader)
        {
            if (AssetDatabase.IsValidFolder(RocketArt)) throw new InvalidOperationException("VIPER04: projectile folder already exists without prefab; refusing overwrite.");
            AssetDatabase.CreateFolder(Art, "Projectile");
            GameObject root = null;
            try
            {
                var body = visual.Find("L rocket 1").GetComponent<MeshFilter>().sharedMesh;
                var mesh = Object.Instantiate(body); mesh.name = "ViperRocketBody";
                var vertices = mesh.vertices; Vector3 origin = mesh.bounds.center; origin.z = mesh.bounds.max.z;
                for (int i = 0; i < vertices.Length; i++) vertices[i] -= origin;
                mesh.vertices = vertices; mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, RocketArt + "/ViperRocketBody.asset");
                var material = new Material(shader) { name = "ViperRocketBody" };
                material.SetColor("_BaseColor", new Color32(220, 218, 196, 255));
                AssetDatabase.CreateAsset(material, RocketArt + "/ViperRocketBody.mat");
                var exhaust = new Material(shader) { name = "ViperRocketTrail" };
                exhaust.SetColor("_BaseColor", new Color32(255, 142, 65, 255));
                AssetDatabase.CreateAsset(exhaust, RocketArt + "/ViperRocketTrail.mat");
                root = new GameObject("ViperRocket", typeof(MeshFilter), typeof(MeshRenderer), typeof(ViperRocketProjectile));
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = root.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var trailObject = new GameObject("Viper exhaust", typeof(LineRenderer));
                trailObject.transform.SetParent(root.transform, false);
                var line = trailObject.GetComponent<LineRenderer>(); line.sharedMaterial = exhaust;
                line.useWorldSpace = true; line.positionCount = 2; line.startWidth = .09f; line.endWidth = .34f;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false; line.alignment = LineAlignment.View;
                line.SetPosition(0, Vector3.zero); line.SetPosition(1, Vector3.zero);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, RocketPath);
                if (!prefab) throw new InvalidOperationException("VIPER04 projectile prefab save failed.");
                return prefab;
            }
            catch
            {
                AssetDatabase.DeleteAsset(RocketPath); AssetDatabase.DeleteAsset(RocketArt); throw;
            }
            finally { if (root) Object.DestroyImmediate(root); }
        }
    }
}
