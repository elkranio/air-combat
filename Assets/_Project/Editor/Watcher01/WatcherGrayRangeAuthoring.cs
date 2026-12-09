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
    // WATCHER04: use original gray material family, not the flat R1 paint base.
    // Editor-only migration; existing scene objects and GUIDs are retained.
    public static class WatcherGrayRangeAuthoring
    {
        private const string Source = "Assets/_Project/Art/Aircraft/Dominion/RE01_Watcher/";
        private const string Output = Source + "PaintReview/";
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        private static readonly string[] Names = { "Hull", "Upper", "Gold" };
        private static readonly Color32 Burgundy = new Color32(112, 37, 54, 255);
        private static readonly Color32 Ivory = new Color32(217, 206, 180, 255);

        [MenuItem("Air Combat/Sandbox/Combat/Watcher gray comparison (WATCHER04)")]
        public static void Install() => Apply(false);
        public static void UseG2() => Apply(true);

        [MenuItem("Air Combat/Sandbox/Combat/Watcher ivory tips (WATCHER05)")]
        public static void InstallIvory() => Apply(false, true);

        private static void Apply(bool allG2, bool ivory = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("WATCHER04: use saved Edit Mode after successful compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("WATCHER04: save dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                WatcherDestructionAuthoring.Install();
            var scene = SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var original = Require<GameObject>(Source + "RE01_Watcher.prefab");
            var hull = Require<Material>(Source + "RE01_Hull.mat");
            var upper = Require<Material>(Source + "RE01_Upper.mat");
            var stock = new Mesh[3];
            var uv = new Mesh[3];
            var productionUpper = AssetDatabase.LoadAssetAtPath<Mesh>(WatcherProductionAuthoring.UpperMeshPath);
            var slots = new MeshFilter[3,3];
            var renderers = new MeshRenderer[3,3];
            // Validate all source meshes and scene slots before editing any bindings.
            for (int k = 0; k < Names.Length; k++)
            {
                var f = original.GetComponentsInChildren<MeshFilter>(true).Single(m => m.name == Names[k]);
                stock[k] = f.sharedMesh;
                uv[k] = Require<Mesh>(Output + Names[k] + "_PaintUV.asset");
                if (!stock[k] || stock[k].vertexCount != uv[k].vertexCount || stock[k].subMeshCount != uv[k].subMeshCount)
                    throw new InvalidOperationException("WATCHER04: UV source mismatch: " + Names[k]);
            }
            for (int i = 0; i < 3; i++)
            {
                string targetName = "HIT01 / Watcher " + (i + 1).ToString("00");
                var target = roots.Single(r => r.name == targetName && r.GetComponent<WatcherTarget>());
                var visual = target.GetComponentsInChildren<Transform>(true).Single(t => t.name == "PusherRotor").parent;
                for (int k = 0; k < Names.Length; k++)
                {
                    var f = visual.GetComponentsInChildren<MeshFilter>(true).Single(m => m.name == Names[k]);
                    var renderer = f.GetComponent<MeshRenderer>();
                    bool knownMesh = f.sharedMesh == stock[k] || f.sharedMesh == uv[k] ||
                        (k == 1 && productionUpper && f.sharedMesh == productionUpper);
                    if (!renderer || renderer.sharedMaterials.Length != 1 || !knownMesh)
                        throw new InvalidOperationException("WATCHER04: unexpected mesh/material slot: " + targetName + "/" + Names[k]);
                    slots[i,k] = f;
                    renderers[i,k] = renderer;
                }
            }
            // Only Upper reaches the wing tips (12.5 local units from center).
            // Hull and the neutralized Gold slot retain their exact stock bindings.
            var g2Hull = ivory ? hull : Bake(hull, new Color32(76,94,100,255), "G2_Hull", .5f);
            var g3Hull = ivory ? hull : Bake(hull, new Color32(76,94,100,255), "G3_Hull", .85f);
            var g2Upper = ivory
                ? Bake(upper, new Color32(102,122,125,255), "I1_Upper", 11.7f, true)
                : Bake(upper, new Color32(102,122,125,255), "G2_Upper", .5f);
            var g3Upper = ivory
                ? Bake(upper, new Color32(102,122,125,255), "I2_Upper", 10.85f, true)
                : Bake(upper, new Color32(102,122,125,255), "G3_Upper", .85f);
            AssetDatabase.SaveAssets();
            // First target has narrow markings, second is the unmarked reference, third is wider.
            var variants = allG2 ? new[] { 2, 2, 2 } : new[] { 2, 1, 3 };
            for (int i = 0; i < 3; i++)
            for (int k = 0; k < Names.Length; k++)
            {
                var f = slots[i,k];
                var renderer = renderers[i,k];
                int variant = variants[i];
                bool stockSlot = variant == 1 || (ivory && k != 1);
                var mat = stockSlot ? (k == 0 ? hull : upper) :
                    variant == 2 ? (k == 0 ? g2Hull : g2Upper) : (k == 0 ? g3Hull : g3Upper);
                f.sharedMesh = stockSlot ? stock[k] : uv[k];
                renderer.sharedMaterial = mat;
                PrefabUtility.RecordPrefabInstancePropertyModifications(f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                EditorUtility.SetDirty(f);
                EditorUtility.SetDirty(renderer);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("WATCHER04: could not save existing range.");
            Debug.Log(ivory ? "WATCHER05: Watcher 01=I1, 02=I0, 03=I2. Existing scene updated in place." :
                allG2 ? "WATCHER04: all three targets G2." : "WATCHER04: Watcher 01=G2, 02=G1, 03=G3. Existing scene updated in place.");
        }

        private static Material Bake(Material source, Color32 gray, string name, float markParameter, bool ivoryTips = false)
        {
            const int size = 512;
            string texturePath = Output + name + "_Paint.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (!texture)
            {
                RefuseUnimported(texturePath);
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
                AssetDatabase.CreateAsset(texture, texturePath);
            }
            if (texture.width != size || texture.height != size || !texture.isReadable)
                throw new InvalidOperationException("WATCHER04: invalid texture " + texturePath);
            texture.name = name + "_Paint";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            var pixels = new Color32[size * size];
            // Reuse WATCHER03's XZ UV projection: x in [-13,13], z in [-10,10].
            // WATCHER04: one band per wing. WATCHER05: solid outer caps, not bands.
            // No red nose, logo or dorsal stripe.
            for (int x = 0; x < size; x++)
            {
                float localX = (x + .5f) * 26f / size - 13f;
                float absX = Mathf.Abs(localX);
                Color32 color = ivoryTips
                    ? (absX >= markParameter ? Ivory : gray)
                    : (Mathf.Abs(absX - 8.75f) <= markParameter ? Burgundy : gray);
                for (int y = 0; y < size; y++) pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            EditorUtility.SetDirty(texture);
            string materialPath = Output + name + "_Paint.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                RefuseUnimported(materialPath);
                material = new Material(source);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else material.CopyPropertiesFromMaterial(source);
            material.name = name + "_Paint";
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            if (material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", texture);
                material.SetTextureScale("_MainTex", Vector2.one);
                material.SetTextureOffset("_MainTex", Vector2.zero);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("WATCHER04: missing " + path);
            return asset;
        }
        private static void RefuseUnimported(string path)
        {
            if (File.Exists(path) || File.Exists(path + ".meta"))
                throw new InvalidOperationException("WATCHER04: refusing to overwrite unimported " + path);
        }
    }
}
