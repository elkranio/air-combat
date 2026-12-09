using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // WATCHERPROD01: copy the accepted I1 assets, then bind only the combat prefab.
    // The historical original visual and the comparison paint assets remain intact.
    public static class WatcherProductionAuthoring
    {
        private const string Source = "Assets/_Project/Art/Aircraft/Dominion/RE01_Watcher/";
        private const string Review = Source + "PaintReview/";
        private const string Production = Source + "Production/";
        private const string Combat = "Assets/_Project/Prefabs/Aircraft/RE01_Watcher_Combat.prefab";
        private const string Range = "Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        internal const string UpperMeshPath = Production + "Upper_I1.asset";
        private const string TexturePath = Production + "I1_Upper_Paint.asset";
        private const string MaterialPath = Production + "I1_Upper_Paint.mat";

        [MenuItem("Air Combat/Production/Promote Watcher I1")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("WATCHERPROD01: use saved Edit Mode after successful compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("WATCHERPROD01: save dirty scenes first.");

            var hull = Require<Material>(Source + "RE01_Hull.mat");
            var upper = Require<Material>(Source + "RE01_Upper.mat");
            var original = Require<GameObject>(Source + "RE01_Watcher.prefab");
            var stockHull = RequireSlot(original.transform, "Hull").sharedMesh;
            var stockUpper = RequireSlot(original.transform, "Upper").sharedMesh;
            var stockGold = RequireSlot(original.transform, "Gold").sharedMesh;
            var reviewMesh = Require<Mesh>(Review + "Upper_PaintUV.asset");
            var reviewTexture = Require<Texture2D>(Review + "I1_Upper_Paint.asset");
            var reviewMaterial = Require<Material>(Review + "I1_Upper_Paint.mat");
            if (reviewMesh.vertexCount != stockUpper.vertexCount || reviewMesh.subMeshCount != stockUpper.subMeshCount ||
                reviewTexture.width != 512 || reviewTexture.height != 512 ||
                reviewMaterial.GetTexture("_BaseMap") != reviewTexture)
                throw new InvalidOperationException("WATCHERPROD01: accepted I1 review assets do not match the source geometry/texture.");

            // Validate the existing sandbox before making production edits. Its scene objects,
            // colliders, patrols, and session references must not be reconstructed.
            var combatAsset = Require<GameObject>(Combat);
            RequireCombatVisual(combatAsset);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Range))
                RangeTargets(OpenRange(), combatAsset);

            if (!AssetDatabase.IsValidFolder(Production.TrimEnd('/')))
            {
                string folder = Production.TrimEnd('/');
                if (Directory.Exists(folder) || File.Exists(folder + ".meta"))
                    throw new InvalidOperationException("WATCHERPROD01: unimported production folder: " + folder);
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Source.TrimEnd('/'), "Production")))
                    throw new InvalidOperationException("WATCHERPROD01: could not create production folder.");
            }
            var mesh = CopyOnce<Mesh>(Review + "Upper_PaintUV.asset", UpperMeshPath);
            var texture = CopyOnce<Texture2D>(Review + "I1_Upper_Paint.asset", TexturePath);
            var material = CopyOnce<Material>(Review + "I1_Upper_Paint.mat", MaterialPath);
            if (mesh.vertexCount != stockUpper.vertexCount || mesh.subMeshCount != stockUpper.subMeshCount ||
                texture.width != reviewTexture.width || texture.height != reviewTexture.height)
                throw new InvalidOperationException("WATCHERPROD01: existing production assets are incompatible.");
            mesh.name = "Upper_I1";
            EditorUtility.SetDirty(mesh);
            // AssetDatabase.CopyAsset preserves the accepted serialized mesh and texture data.
            // Retarget both texture properties; production must not depend on PaintReview.
            material.CopyPropertiesFromMaterial(reviewMaterial);
            material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();

            // Modify the existing nested combat visual, not the original art prefab.
            // Save at the same path to retain the combat prefab GUID and hierarchy.
            var root = PrefabUtility.LoadPrefabContents(Combat);
            try
            {
                var visual = RequireCombatVisual(root);
                Bind(visual, stockHull, hull, mesh, material, stockGold, upper);
                PrefabUtility.SaveAsPrefabAsset(root, Combat, out bool success);
                if (!success) throw new InvalidOperationException("WATCHERPROD01: combat prefab save failed.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();

            combatAsset = Require<GameObject>(Combat);
            Check(RequireCombatVisual(combatAsset), stockHull, hull, mesh, material, stockGold, upper);
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Range)) WatcherDestructionAuthoring.Install();
            var scene = OpenRange();
            var targets = RangeTargets(scene, combatAsset);
            foreach (var target in targets)
            {
                var visual = RequireCombatVisual(target);
                // Replace only the paint bindings left by the comparison. Scene overrides
                // equal to the prefab are harmless; no gameplay overrides are reverted.
                Bind(visual, stockHull, hull, mesh, material, stockGold, upper);
                Check(visual, stockHull, hull, mesh, material, stockGold, upper);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Range))
                throw new InvalidOperationException("WATCHERPROD01: range save failed.");
            AssetDatabase.SaveAssets();
            var savedScene = EditorSceneManager.OpenScene(Range, OpenSceneMode.Single);
            foreach (var target in RangeTargets(savedScene, combatAsset))
                Check(RequireCombatVisual(target), stockHull, hull, mesh, material, stockGold, upper);
            Debug.Log("WATCHERPROD01: verified I1 combat prefab and all three saved HIT01 targets. Play / LMB / F6 / R.");
        }

        private static Scene OpenRange() => SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == Range
            ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(Range, OpenSceneMode.Single);

        private static GameObject[] RangeTargets(Scene scene, GameObject prefab)
        {
            var roots = scene.GetRootGameObjects();
            var result = new GameObject[3];
            for (int i = 0; i < result.Length; i++)
            {
                string name = "HIT01 / Watcher " + (i + 1).ToString("00");
                var matches = roots.Where(r => r.name == name && r.GetComponent<WatcherTarget>()).ToArray();
                if (matches.Length != 1 || PrefabUtility.GetCorrespondingObjectFromSource(matches[0]) != prefab)
                    throw new InvalidOperationException("WATCHERPROD01: expected one combat prefab instance: " + name);
                RequireCombatVisual(matches[0]);
                result[i] = matches[0];
            }
            return result;
        }

        private static Transform RequireCombatVisual(GameObject root)
        {
            var rotor = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "PusherRotor");
            if (!rotor.parent || !root.GetComponent<WatcherTarget>())
                throw new InvalidOperationException("WATCHERPROD01: invalid Watcher visual: " + root.name);
            foreach (string name in new[] { "Hull", "Upper", "Gold" }) RequireSlot(rotor.parent, name);
            return rotor.parent;
        }

        private static MeshFilter RequireSlot(Transform visual, string name)
        {
            var f = visual.GetComponentsInChildren<MeshFilter>(true).Single(m => m.name == name);
            var r = f.GetComponent<MeshRenderer>();
            if (!f.sharedMesh || !r || r.sharedMaterials.Length != 1)
                throw new InvalidOperationException("WATCHERPROD01: invalid mesh/material slot: " + name);
            return f;
        }

        private static void Bind(Transform visual, Mesh hullMesh, Material hull, Mesh upperMesh, Material upper, Mesh goldMesh, Material gold)
        {
            SetSlot(RequireSlot(visual, "Hull"), hullMesh, hull);
            SetSlot(RequireSlot(visual, "Upper"), upperMesh, upper);
            SetSlot(RequireSlot(visual, "Gold"), goldMesh, gold);
        }

        private static void SetSlot(MeshFilter f, Mesh mesh, Material material)
        {
            var r = f.GetComponent<MeshRenderer>();
            if (f.sharedMesh != mesh)
            {
                f.sharedMesh = mesh;
                if (PrefabUtility.IsPartOfPrefabInstance(f)) PrefabUtility.RecordPrefabInstancePropertyModifications(f);
                EditorUtility.SetDirty(f);
            }
            if (r.sharedMaterial != material)
            {
                r.sharedMaterial = material;
                if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                EditorUtility.SetDirty(r);
            }
        }

        private static void Check(Transform visual, Mesh hullMesh, Material hull, Mesh upperMesh, Material upper, Mesh goldMesh, Material gold)
        {
            CheckSlot(visual, "Hull", hullMesh, hull);
            CheckSlot(visual, "Upper", upperMesh, upper);
            CheckSlot(visual, "Gold", goldMesh, gold);
        }

        private static void CheckSlot(Transform visual, string name, Mesh mesh, Material material)
        {
            var f = RequireSlot(visual, name);
            if (f.sharedMesh != mesh || f.GetComponent<MeshRenderer>().sharedMaterial != material)
                throw new InvalidOperationException("WATCHERPROD01: saved binding mismatch: " + name);
        }

        private static T CopyOnce<T>(string from, string to) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(to);
            if (existing) return existing;
            if (File.Exists(to) || File.Exists(to + ".meta"))
                throw new InvalidOperationException("WATCHERPROD01: refusing to overwrite " + to);
            if (!AssetDatabase.CopyAsset(from, to))
                throw new InvalidOperationException("WATCHERPROD01: copy failed: " + from);
            return Require<T>(to);
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("WATCHERPROD01: missing " + path);
            return asset;
        }
    }
}
