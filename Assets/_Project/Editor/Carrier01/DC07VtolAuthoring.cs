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
    // Independent static visual study; never edits the carrier or existing scenes.
    public static class DC07VtolAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Art = Root + "Art/Environment/DC01_Carrier/";
        private const string MeshFolder = Art + "DC07_VTOL";
        private const string Source = Root + "Editor/Carrier01/DC07VtolGeometry.json";
        private const string ScenePath = Root + "Scenes/Sandboxes/DC07VtolSandbox.unity";
        [Serializable] private sealed class Slot { public string material; public int[] triangles; }
        [Serializable] private sealed class Model { public string name; public Vector3[] vertices; public Slot[] slots; }
        [Serializable] private sealed class Data { public Model[] models; }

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
                throw new InvalidOperationException("DC07b: refusing to overwrite an unimported scene.");
            var lynx = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var visual = lynx.transform.Find("JetVisual");
            if (!visual || visual.GetComponentsInChildren<MeshFilter>(true).Length == 0)
                throw new InvalidOperationException("DC07b: missing Lynx visual geometry.");
            var cameraPrefab = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
            var sourceCamera = cameraPrefab.GetComponent<Camera>();
            if (!sourceCamera) throw new InvalidOperationException("DC07b: missing shared camera.");
            var light = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var floorMaterial = Require<Material>(Art + "Deck.mat");
            var prefabs = Bake();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "DC07b / neutral comparison floor";
            ground.transform.position = new Vector3(0, -2.0f, 0);
            ground.transform.localScale = new Vector3(35, 1, 35);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;
            PrefabUtility.InstantiatePrefab(light, scene);

            var displays = new Transform[4];
            for (int i = 0; i < prefabs.Length; i++)
            {
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], scene);
                obj.transform.position = new Vector3(-36f + i * 24f, 0, 0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
                displays[i] = obj.transform;
            }
            // Copy only mesh presentation, not any components that could run combat or flight.
            var reference = new GameObject("Lynx / original scale reference");
            reference.transform.position = new Vector3(36, 0, 0);
            CopyVisual(visual, reference.transform);
            displays[3] = reference.transform;

            var cameraObject = new GameObject("DC07b / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.orthographic = true;
            camera.orthographicSize = 36;
            var rotation = Quaternion.Euler(50f, 0, 0);
            cameraObject.transform.SetPositionAndRotation(-(rotation * Vector3.forward) * 244f, rotation);
            var comparison = new GameObject("DC07b / comparison controls").AddComponent<DC07VtolComparison>();
            comparison.Configure(camera, displays, new[] { "A / Freestyle", "B / Harrier", "C / Lightning", "Lynx / reference" });
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("DC07b: scene save failed.");
            Selection.activeGameObject = displays[0].gameObject;
        }

        [MenuItem("Air Combat/Authoring/Carrier/Rebuild DC07b VTOL models")]
        private static void Rebuild()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Bake();
        }

        private static GameObject[] Bake()
        {
            var data = JsonUtility.FromJson<Data>(Require<TextAsset>(Source).text);
            if (data == null || data.models == null || data.models.Length != 3)
                throw new InvalidOperationException("DC07b: invalid model source.");
            if (!AssetDatabase.IsValidFolder(MeshFolder))
                AssetDatabase.CreateFolder(Art.TrimEnd('/'), "DC07_VTOL");
            var result = new List<GameObject>();
            foreach (var model in data.models)
            {
                string meshPath = MeshFolder + "/" + model.name + ".asset";
                string prefabPath = Root + "Prefabs/Aircraft/" + model.name + ".prefab";
                var materials = new Material[model.slots.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    string ink = model.slots[i].material;
                    if (model.name == "DC07_B_Harrier")
                    {
                        if (ink == "Armor") ink = "Hull";
                        else if (ink == "Panel") ink = "HullDark";
                    }
                    materials[i] = Require<Material>(Art + ink + ".mat");
                }
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (!mesh) { mesh = new Mesh { name = model.name }; AssetDatabase.CreateAsset(mesh, meshPath); }
                mesh.Clear(); mesh.name = model.name;
                mesh.vertices = model.vertices;
                mesh.subMeshCount = model.slots.Length;
                for (int i = 0; i < materials.Length; i++) mesh.SetTriangles(model.slots[i].triangles, i, false);
                mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                var obj = new GameObject(model.name, typeof(MeshFilter), typeof(MeshRenderer));
                try
                {
                    obj.GetComponent<MeshFilter>().sharedMesh = mesh;
                    obj.GetComponent<MeshRenderer>().sharedMaterials = materials;
                    var prefab = PrefabUtility.SaveAsPrefabAsset(obj, prefabPath);
                    if (!prefab) throw new InvalidOperationException("DC07b: prefab save failed: " + model.name);
                    result.Add(prefab);
                }
                finally { Object.DestroyImmediate(obj); }
            }
            AssetDatabase.SaveAssets();
            return result.ToArray();
        }

        private static void CopyVisual(Transform source, Transform parent)
        {
            if (!source.gameObject.activeSelf) return;
            var obj = new GameObject(source.name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = source.localPosition;
            obj.transform.localRotation = source.localRotation;
            obj.transform.localScale = source.localScale;
            var filter = source.GetComponent<MeshFilter>();
            var renderer = source.GetComponent<MeshRenderer>();
            if (filter && filter.sharedMesh && renderer && renderer.enabled)
            {
                obj.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var copy = obj.AddComponent<MeshRenderer>();
                copy.sharedMaterials = renderer.sharedMaterials;
                copy.shadowCastingMode = renderer.shadowCastingMode;
                copy.receiveShadows = renderer.receiveShadows;
            }
            foreach (Transform child in source) CopyVisual(child, obj.transform);
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("DC07b: required asset missing: " + path);
            return asset;
        }
    }
}
