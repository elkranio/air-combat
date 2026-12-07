using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class GaussSandboxAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/GaussSandbox.unity";

        [MenuItem("Air Combat/Sandbox/Combat/Gauss (GAUSS01a)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("GAUSS01a: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("GAUSS01a: save or discard dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("GAUSS01a: refusing to overwrite an unimported scene.");

            // Validate every asset before creating a scene.
            var playerPrefab = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var cameraPrefab = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
            var lights = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var hudPrefab = Require<GameObject>(Root + "Prefabs/UI/CombatHUD.prefab");
            var target = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Fighter.prefab");
            var groundPaint = Require<Material>(Root + "Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            var core = Require<Material>(Root + "Art/Aircraft/Dominion/Jackal/Jackal_Steel.mat");
            var trail = Require<Material>(Root + "Art/Weapons/AC01_TracerCore.mat");
            if (!playerPrefab.GetComponent<JetAssembly>() || !playerPrefab.GetComponent<FlightController>() ||
                !playerPrefab.GetComponent<Afterburner>() || !playerPrefab.GetComponent<PlayerWeaponTrigger>() ||
                !playerPrefab.GetComponent<AircraftTeam>() || !playerPrefab.GetComponent<PlayerHitPoints>() ||
                !playerPrefab.GetComponent<AircraftRadar>() || !cameraPrefab.GetComponent<CombatCameraRig>() ||
                !cameraPrefab.GetComponent<ArcadeCameraFollow>() || !hudPrefab.GetComponent<CombatHud>() ||
                !target.TryGetComponent<MeshFilter>(out var targetMesh) || !targetMesh.sharedMesh)
                throw new InvalidOperationException("GAUSS01a: incomplete shared prefab bindings.");
            foreach (var component in target.GetComponentsInChildren<Component>(true))
                if (!(component is Transform) && !(component is MeshFilter) && !(component is MeshRenderer))
                    throw new InvalidOperationException("GAUSS01a: expected render-only Harrier prefab.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "GAUSS / flat practice field";
            ground.transform.localScale = new Vector3(400f, 1f, 400f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundPaint;
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(new Vector3(0f, 78f, -300f), Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            // Instance overrides only: leave every shared weapon prefab untouched.
            foreach (var component in player.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(component is ITriggeredWeapon)) continue;
                component.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
            var cheats = player.GetComponent<MissionCheats>();
            if (cheats)
            {
                cheats.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
            }
            var gauss = player.AddComponent<GaussWeapon>();
            gauss.ConfigureArt(core, trail);
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            trigger.enabled = true;
            trigger.SetAuthoringWeapon(gauss);
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            var camera = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab, scene);
            camera.transform.position = player.transform.position + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera.transform);
            PrefabUtility.InstantiatePrefab(lights, scene);
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            var root = new GameObject("GAUSS / flight session");
            root.AddComponent<GaussSandboxEncounter>().Configure(target, gauss);
            var session = root.AddComponent<FlightSession>();
            session.Configure(player.GetComponent<JetAssembly>(), camera.GetComponent<CombatCameraRig>(), 2000f);
            session.ConfigureHud(hud.GetComponent<CombatHud>(), Array.Empty<RadarAirContact>());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("GAUSS01a: scene save failed.");
            Selection.activeGameObject = root;
            Debug.Log("GAUSS01a: saved GaussSandbox. Play / LMB single shot / R retry / H counters.");
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("GAUSS01a: missing " + path);
            return asset;
        }
    }
}
