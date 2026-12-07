using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Static placement review for the chosen VTOL candidate. No gameplay or flight logic.
    public static class DC07VtolCarrierAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Art = Root + "Art/Environment/DC01_Carrier/";
        private const string ScenePath = Root + "Scenes/Sandboxes/DC07VtolCarrierSandbox.unity";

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
                throw new InvalidOperationException("DC07c: refusing to overwrite an unimported scene.");

            var carrier = Require<GameObject>(Root + "Prefabs/Environment/DC01_Carrier.prefab");
            var vtol = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier.prefab");
            var lynx = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var lightPrefab = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!sourceCamera) throw new InvalidOperationException("DC07c: missing shared camera.");
            var seaMaterial = Require<Material>(Root + "Art/Environment/Mission05_Airshow/Sea.mat");
            var red = Require<Material>(Art + "Red.mat");
            var dark = Require<Material>(Art + "HullDark.mat");
            var panel = Require<Material>(Art + "Panel.mat");
            var glass = Require<Material>(Art + "Glass.mat");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "DC07c / visual sea";
            sea.transform.localScale = new Vector3(400f, 1f, 400f);
            sea.transform.position = new Vector3(0f, -.15f, 0f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            var seaRenderer = sea.GetComponent<MeshRenderer>();
            seaRenderer.sharedMaterial = seaMaterial;
            seaRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var ship = (GameObject)PrefabUtility.InstantiatePrefab(carrier, scene);
            ship.name = "DC07c / carrier";
            ship.transform.SetPositionAndRotation(new Vector3(0, 0, 60), Quaternion.Euler(0, 20, 0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(ship.transform);
            PrefabUtility.InstantiatePrefab(lightPrefab, scene);

            var a = PlaceVtol(vtol, ship.transform, new Vector3(0f, 22.1f, -7.5f), 90f, "VTOL / lift");
            var b = PlaceVtol(vtol, ship.transform, new Vector3(-31f, 22.1f, -63f), 32f, "VTOL / aft deck");
            var c = PlaceVtol(vtol, ship.transform, new Vector3(17.5f, 22.1f, -29f), -52f, "VTOL / starboard deck");
            foreach (var go in new[] { a, b, c }) TintDominion(go, red, dark, panel, glass);

            var reference = new GameObject("Lynx / reference");
            reference.transform.SetParent(ship.transform, false);
            reference.transform.localPosition = new Vector3(-15f, 22.15f, 19f);
            reference.transform.localRotation = Quaternion.Euler(0, 145f, 0);
            CopyVisual(lynx.transform.Find("JetVisual"), reference.transform);

            var cameraObject = new GameObject("DC07c / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.orthographic = true;
            camera.orthographicSize = 80f;
            var rotation = Quaternion.Euler(50f, 0f, 0f);
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 187f, -97f), rotation);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("DC07c: scene save failed.");
            Selection.activeGameObject = a;
        }

        private static GameObject PlaceVtol(GameObject prefab, Transform parent, Vector3 localPosition, float localYaw, string name)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.Euler(0f, localYaw, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance;
        }

        private static void TintDominion(GameObject root, Material red, Material dark, Material panel, Material glass)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    var m = materials[i];
                    if (!m) continue;
                    var n = m.name;
                    if (n.StartsWith("Armor", StringComparison.Ordinal)) { materials[i] = panel; changed = true; }
                    else if (n.StartsWith("Panel", StringComparison.Ordinal)) { materials[i] = dark; changed = true; }
                    else if (n.StartsWith("Hull", StringComparison.Ordinal) || n.StartsWith("Dark", StringComparison.Ordinal)) { materials[i] = dark; changed = true; }
                    else if (n.StartsWith("Red", StringComparison.Ordinal)) { materials[i] = red; changed = true; }
                    else if (n.StartsWith("Glass", StringComparison.Ordinal)) { materials[i] = glass; changed = true; }
                }
                if (changed) renderer.sharedMaterials = materials;
            }
        }

        private static void CopyVisual(Transform source, Transform destination)
        {
            if (!source) throw new InvalidOperationException("DC07c: missing Lynx visual root.");
            foreach (Transform child in source) CopyRecursive(child, destination);
        }

        private static void CopyRecursive(Transform source, Transform parent)
        {
            var clone = new GameObject(source.name);
            clone.transform.SetParent(parent, false);
            clone.transform.localPosition = source.localPosition;
            clone.transform.localRotation = source.localRotation;
            clone.transform.localScale = source.localScale;
            if (source.TryGetComponent(out MeshFilter filter))
                clone.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            if (source.TryGetComponent(out MeshRenderer renderer))
                clone.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            foreach (Transform child in source) CopyRecursive(child, clone.transform);
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset ? asset : throw new InvalidOperationException($"DC07c: missing asset at {path}");
        }
    }
}
