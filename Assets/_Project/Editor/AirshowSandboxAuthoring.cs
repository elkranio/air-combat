using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // Create this one new test scene once. Subsequent invocations open it;
    // never regenerate authored scenes or change a shared prefab/material.
    internal static class AirshowSandboxAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/AirshowSandbox.unity";
        private const string Prefabs = "Assets/_Project/Prefabs/";

        [MenuItem("Air Combat/Sandbox/Flight/Airshow")]
        private static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
            {
                Debug.LogError("AIRSHOW01: existing scene or meta not imported; refusing to overwrite.");
                return;
            }

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Aircraft/PlayerLynx_Combat.prefab");
            var cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Camera/ArcadeCameraRig.prefab");
            var lightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Environment/CombatLightingRig.prefab");
            var groundMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            if (!playerPrefab || !playerPrefab.GetComponent<JetAssembly>() ||
                !playerPrefab.GetComponent<FlightController>() || !playerPrefab.GetComponent<Afterburner>() ||
                !playerPrefab.GetComponent<PlayerWeaponTrigger>() || !playerPrefab.GetComponent<AircraftRadar>() ||
                !playerPrefab.GetComponent<PlayerHitPoints>() || !cameraPrefab ||
                !cameraPrefab.GetComponent<CombatCameraRig>() || !cameraPrefab.GetComponent<ArcadeCameraFollow>() ||
                !lightPrefab || !groundMaterial)
            {
                Debug.LogError("AIRSHOW01: missing shared flight prefab or ground material. Scene unchanged.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Airshow / flat practice field";
            ground.transform.localScale = new Vector3(400f, 1f, 400f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(new Vector3(0f, 78f, -1000f), Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            // Leave the prefab weapon modules intact for later exhibition work;
            // only the input adapter is disabled in this saved scene.
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            trigger.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            var cheats = player.GetComponent<MissionCheats>();
            if (cheats)
            {
                cheats.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
            }
            var camera = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab, scene);
            // Match the normal mission camera clearance before the follow rig binds.
            camera.transform.position = player.transform.position + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera.transform);
            PrefabUtility.InstantiatePrefab(lightPrefab, scene);
            var session = new GameObject("Airshow / flight session");
            session.AddComponent<AirshowSandbox>();
            session.AddComponent<FlightSession>().Configure(player.GetComponent<JetAssembly>(),
                camera.GetComponent<CombatCameraRig>(), 2000f);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("AIRSHOW01: scene save failed. No existing scene overwritten.");
                return;
            }
            Selection.activeGameObject = session;
            Debug.Log("AIRSHOW01: created AirshowSandbox. Play; W/S/A/D/Shift, R resets speed, pose and fuel. No weapons.");
        }
    }
}
