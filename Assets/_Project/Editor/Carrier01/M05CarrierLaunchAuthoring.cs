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
            var carrier = Require<GameObject>(M05CarrierHangarAuthoring.PrefabPath);
            ValidateHangar(carrier.transform);
            var fighter = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Fighter.prefab");
            var bomber = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Bomber.prefab");
            var lynx = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var lights = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            var flight = lynx.GetComponent<FlightController>();
            var seaMaterial = Require<Material>(Root + "Art/Environment/Mission05_Airshow/Sea.mat");
            var lift = carrier.transform.Find("GroupLift");
            if (!lift || !carrier.transform.Find("LiftLower") || !sourceCamera || !flight)
                throw new InvalidOperationException("LAUNCH01: missing accepted lift, camera or player flight.");
            for (int i = 1; i <= 6; i++)
                if (!lift.Find($"VTOL_{i:00}")) throw new InvalidOperationException("LAUNCH01: missing lift bay.");
            ValidateArt(fighter); ValidateArt(bomber);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(carrier, scene);
            ship.name = "LAUNCH01 / A2 carrier";
            PrefabUtility.InstantiatePrefab(lights, scene);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "LAUNCH01 / sea"; sea.transform.localScale = new Vector3(400f, 1f, 400f);
            sea.transform.position = new Vector3(0f, -.15f, 0f);
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            var seaRenderer = sea.GetComponent<MeshRenderer>();
            seaRenderer.sharedMaterial = seaMaterial;
            seaRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var cameraObject = new GameObject("LAUNCH01 / review camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>(); camera.CopyFrom(sourceCamera);
            camera.orthographic = true; camera.orthographicSize = 115f;
            camera.enabled = true; camera.targetTexture = null;
            camera.farClipPlane = Mathf.Max(2000f, camera.farClipPlane);
            Quaternion rotation = Quaternion.Euler(50f, 0f, 0f);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 22f, -5f) - rotation * Vector3.forward * 380f, rotation);
            var sandbox = new GameObject("LAUNCH01 / sequence").AddComponent<M05CarrierLaunchSandbox>();
            sandbox.Configure(ship.transform, fighter, bomber, camera, null, flight.CruiseSpeed);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("LAUNCH01: scene save failed.");
            Selection.activeGameObject = sandbox.gameObject;
            Debug.Log("LAUNCH01: sandbox saved. Play to measure; R replay, Space pause, V camera, arrows scrub.", sandbox);
        }

        // Migrate only the existing timing sandbox's carrier instance and references.
        // No changes to its camera, lights, sea, controls or serialized timing values.
        public static void UseCurrentCarrier()
        {
            M05CarrierHangarAuthoring.CheckEditMode();
            var prefab = Require<GameObject>(M05CarrierHangarAuthoring.PrefabPath);
            ValidateHangar(prefab.transform);
            OpenOrCreate();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("HANGAR01: review scene not open.");
            var controllers = Object.FindObjectsByType<M05CarrierLaunchSandbox>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            if (controllers.Length != 1) throw new InvalidOperationException("HANGAR01: expected one review controller.");
            var controller = controllers[0];
            var serialized = new SerializedObject(controller);
            var old = serialized.FindProperty("ship").objectReferenceValue as Transform;
            if (!old || old.parent || old.gameObject.scene != scene)
                throw new InvalidOperationException("HANGAR01: unexpected saved review carrier.");
            string previous = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(old.gameObject);
            if (previous == M05CarrierHangarAuthoring.PrefabPath)
            { ValidateHangar(old); Debug.Log("HANGAR01: A2 review already installed.", controller); return; }
            if (previous != Root + "Prefabs/Environment/DC01_Carrier.prefab")
                throw new InvalidOperationException("HANGAR01: refusing to replace an unknown carrier.");
            var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            Undo.RegisterCreatedObjectUndo(replacement,"HANGAR01 review carrier");
            replacement.name = "LAUNCH01 / A2 carrier";
            replacement.transform.SetPositionAndRotation(old.position,old.rotation);
            replacement.transform.localScale = old.localScale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(replacement.transform);
            Undo.RecordObject(controller,"HANGAR01 bind review carrier");
            serialized.FindProperty("ship").objectReferenceValue = replacement.transform;
            serialized.FindProperty("lift").objectReferenceValue = replacement.transform.Find("GroupLift");
            serialized.FindProperty("lower").objectReferenceValue = replacement.transform.Find("LiftLower");
            serialized.FindProperty("hangar").objectReferenceValue = null;
            serialized.ApplyModifiedProperties();
            Undo.DestroyObjectImmediate(old.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("HANGAR01: review save failed.");
            Selection.activeGameObject = controller.gameObject;
            Debug.Log("HANGAR01: existing LAUNCH01 scene migrated to the current A2; timing settings preserved.",controller);
        }

        private static void ValidateHangar(Transform ship)
        {
            var interior = ship.Find("HangarInterior");
            if (!interior || !ship.Find("HangarCeiling")) throw new InvalidOperationException("HANGAR01: install real hangar first.");
            for (int i=1;i<=6;i++)
                if (!interior.Find($"HangarSpawn_{i:00}")) throw new InvalidOperationException("HANGAR01: missing taxi socket.");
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
