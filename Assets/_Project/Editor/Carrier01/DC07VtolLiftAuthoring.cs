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
    public static class DC07VtolLiftAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/DC07VtolLiftSandbox.unity";

        [MenuItem("Air Combat/Sandbox/Art/Carrier/DC07d VTOL lift review")]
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
                throw new InvalidOperationException("DC07d: refusing to overwrite an unimported scene.");

            var carrier = Require<GameObject>(Root + "Prefabs/Environment/DC01_Carrier.prefab");
            var vtol = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier.prefab");
            var lynx = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var lightPrefab = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            if (!sourceCamera) throw new InvalidOperationException("DC07d: missing shared camera.");
            var seaMaterial = Require<Material>(Root + "Art/Environment/Mission05_Airshow/Sea.mat");
            var liftPrefab = carrier.transform.Find("GroupLift");
            if (!liftPrefab || !carrier.transform.Find("LiftLower"))
                throw new InvalidOperationException("DC07d: rebuild the carrier model first.");
            for (int i = 1; i <= 6; i++)
                if (!liftPrefab.Find($"VTOL_{i:00}"))
                    throw new InvalidOperationException("DC07d: rebuild the carrier model first (six sockets required).");
            var mesh = vtol.GetComponent<MeshFilter>();
            if (!mesh || !mesh.sharedMesh)
                throw new InvalidOperationException("DC07d: rebuild the VTOL models first.");
            float seat = -mesh.sharedMesh.bounds.min.y;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "DC07d / visual sea";
            sea.transform.localScale = new Vector3(400f, 1f, 400f);
            sea.transform.position = new Vector3(0f, -.15f, 0f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            var seaRenderer = sea.GetComponent<MeshRenderer>();
            seaRenderer.sharedMaterial = seaMaterial;
            seaRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var ship = (GameObject)PrefabUtility.InstantiatePrefab(carrier, scene);
            ship.name = "DC07d / carrier";
            ship.transform.SetPositionAndRotation(new Vector3(0, 0, 60), Quaternion.Euler(0, 20, 0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(ship.transform);
            PrefabUtility.InstantiatePrefab(lightPrefab, scene);

            var lift = ship.transform.Find("GroupLift");
            for (int i = 1; i <= 6; i++)
            {
                var socket = lift.Find($"VTOL_{i:00}");
                PlaceVtol(vtol, socket, new Vector3(0, seat, 0), 0f, $"VTOL / bay {i:00}");
            }
            var preview = new GameObject("DC07d / lift preview").AddComponent<CarrierPreview>();
            preview.Configure(ship.transform);

            var reference = new GameObject("Lynx / reference");
            reference.transform.SetParent(ship.transform, false);
            reference.transform.localPosition = new Vector3(-30f, 22.15f, -93f);
            CopyVisual(lynx.transform.Find("JetVisual"), reference.transform);
            var renderers = reference.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length > 0)
            {
                float bottom = float.PositiveInfinity;
                foreach (var renderer in renderers) bottom = Mathf.Min(bottom, renderer.bounds.min.y);
                reference.transform.position += Vector3.up * (ship.transform.position.y + 22.06f - bottom);
            }

            var cameraObject = new GameObject("DC07d / fixed art camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.CopyFrom(sourceCamera);
            camera.orthographic = true;
            camera.orthographicSize = 80f;
            var rotation = Quaternion.Euler(50f, 0f, 0f);
            var focus = ship.transform.TransformPoint(new Vector3(0f, 22f, -25f));
            cameraObject.transform.SetPositionAndRotation(focus - (rotation * Vector3.forward) * 244f, rotation);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("DC07d: scene save failed.");
            Selection.activeGameObject = lift.gameObject;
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

        private static void CopyVisual(Transform source, Transform destination)
        {
            if (!source) throw new InvalidOperationException("DC07d: missing Lynx visual root.");
            foreach (Transform child in source) CopyRecursive(child, destination);
        }

        private static void CopyRecursive(Transform source, Transform parent)
        {
            if (!source.gameObject.activeSelf) return;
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
            return asset ? asset : throw new InvalidOperationException($"DC07d: missing asset at {path}");
        }
    }
}
