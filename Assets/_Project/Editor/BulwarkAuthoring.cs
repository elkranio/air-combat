using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Exterior art only. Rebuild updates only Bulwark-owned native assets.
    public static class BulwarkAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Editor/BulwarkGeometry.json";
        private const string Palette = Root + "Art/Environment/Trident/SAM03_Sentinel/SAM03_";
        private const string Folder = Root + "Art/Environment/Trident/Bulwark";
        private const string PrefabPath = Root + "Prefabs/Environment/Bulwark.prefab";
        private const string ScenePath = Root + "Scenes/Sandboxes/BulwarkSandbox.unity";

        [Serializable] private sealed class Slot { public string material; public int[] triangles; }
        [Serializable] private sealed class Part
        {
            public string name, parent;
            public Vector3 pivot, rotation;
            public Vector3[] vertices;
            public Slot[] slots;
        }
        [Serializable] private sealed class Data { public Part[] parts; }

        // CLEAN-04: retired scene review; model rebuilds remain available.
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("Bulwark: refusing to overwrite an unimported scene.");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!sourceCamera) throw new InvalidOperationException("Bulwark: missing production camera.");
            var light = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var floor = Require<Material>(Palette + "BaseDeck.mat");
            var prefab = Bake();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(light, scene);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Bulwark / neutral ground";
            ground.transform.position = new Vector3(0, -.05f, 0);
            ground.transform.localScale = new Vector3(40, 1, 40);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<MeshRenderer>().sharedMaterial = floor;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var cameraObject = new GameObject("Bulwark / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.orthographic = true;
            var preview = new GameObject("Bulwark / preview controls").AddComponent<BulwarkPreview>();
            preview.Configure(camera, model.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Bulwark: scene save failed.");
            Selection.activeGameObject = model;
        }

        [MenuItem("Air Combat/Authoring/Bulwark/Rebuild Bulwark model")]
        private static void Rebuild()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Bake();
        }

        private static GameObject Bake()
        {
            var data = JsonUtility.FromJson<Data>(Require<TextAsset>(Source).text);
            if (data == null || data.parts == null || data.parts.Length != 5)
                throw new InvalidOperationException("Bulwark: invalid geometry source.");
            var materials = new Dictionary<string, Material>();
            var seen = new HashSet<string>();
            // Validate every material and part before changing native assets.
            foreach (var part in data.parts)
            {
                if (string.IsNullOrEmpty(part.name) || !seen.Add(part.name) ||
                    (!string.IsNullOrEmpty(part.parent) && !seen.Contains(part.parent)) || part.parent == part.name ||
                    part.vertices == null || part.vertices.Length == 0 || part.slots == null || part.slots.Length == 0)
                    throw new InvalidOperationException("Bulwark: malformed part.");
                foreach (var slot in part.slots)
                {
                    if (slot.triangles == null || slot.triangles.Length % 3 != 0 ||
                        Array.Exists(slot.triangles, index => index < 0 || index >= part.vertices.Length))
                        throw new InvalidOperationException("Bulwark: invalid triangle index.");
                    if (!materials.ContainsKey(slot.material))
                        materials.Add(slot.material, Require<Material>(Palette + slot.material + ".mat"));
                }
            }
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder(Root + "Art/Environment/Trident", "Bulwark");
            var root = new GameObject("Bulwark");
            try
            {
                var hierarchy = new Dictionary<string, Transform>();
                foreach (var part in data.parts)
                {
                    var name = "Bulwark_" + part.name;
                    var path = Folder + "/" + name + ".asset";
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!mesh)
                    {
                        mesh = new Mesh { name = name };
                        AssetDatabase.CreateAsset(mesh, path);
                    }
                    mesh.Clear(); mesh.name = name;
                    mesh.vertices = part.vertices;
                    mesh.subMeshCount = part.slots.Length;
                    var slots = new Material[part.slots.Length];
                    for (int i = 0; i < slots.Length; i++)
                    {
                        mesh.SetTriangles(part.slots[i].triangles, i, false);
                        slots[i] = materials[part.slots[i].material];
                    }
                    mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                    var node = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                    node.transform.SetParent(string.IsNullOrEmpty(part.parent) ? root.transform : hierarchy[part.parent], false);
                    node.transform.localPosition = part.pivot;
                    node.transform.localRotation = Quaternion.Euler(part.rotation);
                    node.GetComponent<MeshFilter>().sharedMesh = mesh;
                    node.GetComponent<MeshRenderer>().sharedMaterials = slots;
                    hierarchy.Add(part.name, node.transform);
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (!prefab) throw new InvalidOperationException("Bulwark: prefab save failed.");
                AssetDatabase.SaveAssets();
                Debug.Log("Bulwark visual assets rebuilt (no combat components).");
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("Bulwark: missing asset: " + path);
            return asset;
        }
    }
}
