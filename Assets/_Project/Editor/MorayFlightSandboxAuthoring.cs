using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class MorayFlightSandboxAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/MorayFlightSandbox.unity";

        [MenuItem("Air Combat/Sandbox/Combat/Moray (SUB09)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("SUB09: exit Play Mode and finish compiling first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("SUB09: save or discard dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath + ".meta"))
                throw new InvalidOperationException("SUB09: refusing to overwrite an unimported scene.");
            var playerPrefab = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var cameraPrefab = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
            var lights = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var hudPrefab = Require<GameObject>(Root + "Prefabs/UI/CombatHUD.prefab");
            var moray = Require<GameObject>(Root + "Prefabs/Environment/Moray.prefab");
            var water = Require<Material>(Root + "Art/Environment/Moray/SeaReview.mat");
            var core = Require<Material>(Root + "Art/Aircraft/Dominion/Jackal/Jackal_Steel.mat");
            var trail = Require<Material>(Root + "Art/Weapons/AC01_TracerCore.mat");
            if (!playerPrefab.GetComponent<JetAssembly>() || !playerPrefab.GetComponent<FlightController>() ||
                !playerPrefab.GetComponent<Afterburner>() || !playerPrefab.GetComponent<PlayerWeaponTrigger>() ||
                !playerPrefab.GetComponent<AircraftTeam>() || !playerPrefab.GetComponent<PlayerHitPoints>() ||
                !playerPrefab.GetComponent<AircraftRadar>() || !cameraPrefab.GetComponent<CombatCameraRig>() ||
                !cameraPrefab.GetComponent<ArcadeCameraFollow>() || !hudPrefab.GetComponent<CombatHud>() ||
                !moray.transform.Find("CoverLeft") || !moray.transform.Find("CoverRight") || !moray.transform.Find("MorayRound"))
                throw new InvalidOperationException("SUB09: incomplete shared prefab or Moray bindings.");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "SUB09 / opaque practice sea";
            plane.transform.localScale = new Vector3(400f, 1f, 400f);
            plane.GetComponent<MeshRenderer>().sharedMaterial = water;
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(new Vector3(0f, 78f, -250f), Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            foreach (var component in player.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(component is ITriggeredWeapon)) continue;
                component.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
            var cheats = player.GetComponent<MissionCheats>();
            if (cheats) { cheats.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(cheats); }
            var gauss = player.AddComponent<GaussWeapon>();
            gauss.ConfigureArt(core, trail);
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            trigger.enabled = true; trigger.SetAuthoringWeapon(gauss);
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            var camera = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab, scene);
            camera.transform.position = player.transform.position + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera.transform);
            PrefabUtility.InstantiatePrefab(lights, scene);
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            var root = new GameObject("SUB09 / flight session");
            root.AddComponent<MoraySandboxEncounter>().Configure(moray, plane.GetComponent<Collider>(), gauss);
            var session = root.AddComponent<FlightSession>();
            session.Configure(player.GetComponent<JetAssembly>(), camera.GetComponent<CombatCameraRig>(), 2000f);
            session.ConfigureHud(hud.GetComponent<CombatHud>(), Array.Empty<RadarAirContact>());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("SUB09: scene save failed.");
            Selection.activeGameObject = root;
            Debug.Log("SUB09: saved MorayFlightSandbox. Play / RMB BOMB / R retry. Moray rounds use independent combat tuning.");
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("SUB09: missing " + path);
            return asset;
        }
    }
}
