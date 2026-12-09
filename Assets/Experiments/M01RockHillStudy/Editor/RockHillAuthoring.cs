using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace M01RockHillStudy
{
    public static class RockHillAuthoring
    {
        const string Package = "Assets/Experiments/M01RockHillStudy/";
        const string SourceScene = "Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity";
        const string ReviewScene = Package + "RockHill_A_Review.unity";
        const string ModelPath = Package + "Models/RockHill_A.fbx";
        const string PrefabPath = Package + "RockHill_A.prefab";
        const string Palette = "Assets/_Project/Art/Phase01VisualLock/Materials/";
        const string RootName = "RockHill A / visual review";
        const string LandRoot = "Geography Study 02 / Ground";
        const string NatureRoot = "Geography Study 02 / Decoration anchors";
        static readonly Vector3 HillPosition = new Vector3(-936f, 0f, -625f);
        static readonly string[] Slots = {"Meadow", "HillGrass", "DeepGrass", "ThinSoil", "WeatheredRock", "Rock", "Fracture"};

        [MenuItem("Air Combat/Authoring/M01 RockHill Study/Install A review")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty ||
                string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Finish compiling, save the scene and exit Play Mode first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene))
                throw new InvalidOperationException("Missing saved F workbench: " + SourceScene);
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (!importer) throw new InvalidOperationException("FBX not imported: " + ModelPath);
            importer.globalScale = 1f;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.importAnimation = false;
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (!model) throw new InvalidOperationException("Unable to load FBX model.");
            var materials = new Dictionary<string, Material> {
                ["Meadow"] = Required("006_Meadow__VISUAL03_.mat"),
                ["HillGrass"] = Required("011_Hill__VISUAL03_.mat"),
                ["DeepGrass"] = Required("008_MeadowDeep__VISUAL03_.mat"),
                ["ThinSoil"] = Local("ThinSoil", new Color(.45f,.48f,.31f)),
                ["WeatheredRock"] = Local("WeatheredRock", new Color(.46f,.405f,.32f)),
                ["Rock"] = Local("Rock", new Color(.53f,.455f,.365f)),
                ["Fracture"] = Local("Fracture", new Color(.37f,.335f,.28f)),
            };
            bool created = !AssetDatabase.LoadAssetAtPath<SceneAsset>(ReviewScene);
            if (created && !AssetDatabase.CopyAsset(SourceScene, ReviewScene))
                throw new InvalidOperationException("Could not copy F to review scene.");
            var scene = SceneManager.GetActiveScene().path == ReviewScene ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ReviewScene, OpenSceneMode.Single);
            GameObject staged = null;
            try
            {
                var roots = scene.GetRootGameObjects();
                var land = roots.Single(r => r.name == LandRoot);
                var nature = roots.Single(r => r.name == NatureRoot);
                foreach (var visual in new[]{land,nature})
                    if (visual.GetComponentsInChildren<Collider>(true).Length != 0 ||
                        visual.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                        throw new InvalidOperationException("Review visual root contains gameplay components: " + visual.name);
                staged = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                staged.name = "RockHill_A";
                staged.transform.position = Vector3.zero;
                var renderers = staged.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length != 1) throw new InvalidOperationException("Expected exactly one mesh renderer.");
                var renderer = renderers[0];
                var seen = new HashSet<string>();
                var mapped = renderer.sharedMaterials.Select(m => {
                    if (!m) throw new InvalidOperationException("Missing FBX material slot.");
                    string slot = Slots.SingleOrDefault(s => m.name == "RH_" + s);
                    if (slot == null) throw new InvalidOperationException("Unexpected FBX material: " + m.name);
                    seen.Add(slot); return materials[slot];
                }).ToArray();
                if (seen.Count != Slots.Length) throw new InvalidOperationException("Not all seven source material slots survived import.");
                renderer.sharedMaterials = mapped;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                var bounds = renderer.bounds;
                long triangles = Enumerable.Range(0,mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)/3L);
                if (triangles != 150 || Mathf.Abs(bounds.min.y + 2f) > .3f || Mathf.Abs(bounds.max.y - 35f) > .3f ||
                    Mathf.Abs(bounds.size.x - 201.84f) > 1f || Mathf.Abs(bounds.size.z - 179.28f) > 1f)
                    throw new InvalidOperationException($"FBX axis/scale/topology mismatch: {triangles} tris, {bounds}. Expected 201.84 x 37 x 179.28, Y -2..35.");
                if (!PrefabUtility.SaveAsPrefabAsset(staged, PrefabPath))
                    throw new InvalidOperationException("Failed to save reusable prefab.");
                Object.DestroyImmediate(staged); staged = null;
                // Only the copied review scene is altered. F banks remain read-only.
                var previous = roots.SingleOrDefault(r => r.name == RootName);
                if (previous) Object.DestroyImmediate(previous);
                land.SetActive(false); nature.SetActive(false);
                foreach (var terrain in roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)))
                { terrain.drawHeightmap = false; terrain.drawTreesAndFoliage = false; }
                var root = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(root, scene);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Flat visual meadow (review only)";
                Object.DestroyImmediate(ground.GetComponent<Collider>());
                ground.transform.SetParent(root.transform, false);
                ground.transform.position = new Vector3(600f, 0f, 600f);
                ground.transform.localScale = new Vector3(520f, 1f, 520f);
                ground.GetComponent<MeshRenderer>().sharedMaterial = materials["Meadow"];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                var hill = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                hill.transform.SetParent(root.transform, false);
                hill.transform.position = HillPosition;
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Review scene save failed.");
                Selection.activeGameObject = hill;
                if (SceneView.lastActiveSceneView != null)
                    SceneView.lastActiveSceneView.LookAt(HillPosition + Vector3.up*15f, Quaternion.Euler(50f,0f,0f), 125f);
                Debug.Log($"M01 ROCKHILL_A: {triangles} triangles, one mesh renderer, {seen.Count} materials. Saved {ReviewScene}. F unchanged.");
            }
            finally { if (staged) Object.DestroyImmediate(staged); }
        }
        static Material Required(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Palette + name);
            if (!m) throw new InvalidOperationException("Missing Locked material " + name);
            return m;
        }
        static Material Local(string name, Color c)
        {
            string path = Package + "Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Required("028_Stone__VISUAL02_.mat")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
