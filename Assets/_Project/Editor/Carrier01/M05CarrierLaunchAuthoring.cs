using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M05CarrierLaunchAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/M05CarrierLaunchSandbox.unity";

        [MenuItem("Air Combat/Sandbox/Art/Carrier/M05 Launch Timing (LAUNCH01)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("LAUNCH01: exit Play Mode and wait for compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("LAUNCH01: save or discard dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("LAUNCH01: refusing to overwrite an unimported scene.");
            var carrier = Require<GameObject>(Root + "Prefabs/Environment/DC01_Carrier.prefab");
            var fighter = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Fighter.prefab");
            var bomber = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Bomber.prefab");
            var lynx = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var lights = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            var flight = lynx.GetComponent<FlightController>();
            var seaMaterial = Require<Material>(Root + "Art/Environment/Mission05_Airshow/Sea.mat");
            var dark = Require<Material>(Root + "Art/Environment/DC01_Carrier/HullDark.mat");
            var panel = Require<Material>(Root + "Art/Environment/DC01_Carrier/Panel.mat");
            var red = Require<Material>(Root + "Art/Environment/DC01_Carrier/Red.mat");
            var lift = carrier.transform.Find("GroupLift");
            if (!lift || !carrier.transform.Find("LiftLower") || !sourceCamera || !flight)
                throw new InvalidOperationException("LAUNCH01: missing accepted lift, camera or player flight.");
            for (int i = 1; i <= 6; i++)
                if (!lift.Find($"VTOL_{i:00}")) throw new InvalidOperationException("LAUNCH01: missing lift bay.");
            ValidateArt(fighter); ValidateArt(bomber);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(carrier, scene);
            ship.name = "LAUNCH01 / DC01 carrier";
            PrefabUtility.InstantiatePrefab(lights, scene);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "LAUNCH01 / sea"; sea.transform.localScale = new Vector3(400f, 1f, 400f);
            sea.transform.position = new Vector3(0f, -.15f, 0f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            var seaRenderer = sea.GetComponent<MeshRenderer>();
            seaRenderer.sharedMaterial = seaMaterial;
            seaRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // A temporary schematic cutaway, not a rebake of the closed DC01 shaft.
            // The six taxi paths use an aft opening in this review geometry only.
            var interior = new GameObject("LAUNCH01 / temporary hangar cutaway");
            interior.transform.SetParent(ship.transform, false);
            Box(interior.transform, "Hangar floor", new Vector3(0f, 13.35f, -83f), new Vector3(54f, 1.3f, 78f), panel);
            Box(interior.transform, "Shaft floor", new Vector3(0f, 12.2f, -5f), new Vector3(54f, 1.3f, 76f), dark);
            foreach (float x in new[] { -27.1f, 27.1f })
            {
                Box(interior.transform, "Side liner", new Vector3(x, 15.5f, -44f), new Vector3(.8f, 5f, 154f), dark);
                Box(interior.transform, "Edge marking", new Vector3(x * .92f, 14.025f, -83f), new Vector3(.5f, .05f, 76f), red);
            }
            Box(interior.transform, "Forward liner", new Vector3(0f, 15.5f, 34f), new Vector3(54f, 5f, .8f), dark);
            foreach (float x in new[] { -8.5f, 8.5f })
                Box(interior.transform, "Taxi lane", new Vector3(x, 14.025f, -83f), new Vector3(.3f, .05f, 76f), dark);
            interior.SetActive(false);

            var cameraObject = new GameObject("LAUNCH01 / review camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>(); camera.CopyFrom(sourceCamera);
            camera.orthographic = true; camera.orthographicSize = 115f;
            camera.enabled = true; camera.targetTexture = null;
            camera.farClipPlane = Mathf.Max(2000f, camera.farClipPlane);
            Quaternion rotation = Quaternion.Euler(50f, 0f, 0f);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 22f, -5f) - rotation * Vector3.forward * 380f, rotation);
            var sandbox = new GameObject("LAUNCH01 / sequence").AddComponent<M05CarrierLaunchSandbox>();
            sandbox.Configure(ship.transform, fighter, bomber, camera, interior, flight.CruiseSpeed);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("LAUNCH01: scene save failed.");
            Selection.activeGameObject = sandbox.gameObject;
            Debug.Log("LAUNCH01: sandbox saved. Play to measure; R replay, Space pause, V camera, arrows scrub.", sandbox);
        }

        private static void Box(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name;
            box.transform.SetParent(parent, false); box.transform.localPosition = center; box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(box.GetComponent<Collider>());
        }
        private static void ValidateArt(GameObject prefab)
        {
            foreach (var c in prefab.GetComponentsInChildren<Component>(true))
                if (!(c is Transform) && !(c is MeshFilter) && !(c is MeshRenderer))
                    throw new InvalidOperationException("LAUNCH01: expected render-only Harrier art.");
            var f = prefab.GetComponent<MeshFilter>();
            if (!f || !f.sharedMesh) throw new InvalidOperationException("LAUNCH01: missing Harrier mesh.");
        }
        private static T Require<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            return a ? a : throw new InvalidOperationException("LAUNCH01: missing asset " + path);
        }
    }
}
