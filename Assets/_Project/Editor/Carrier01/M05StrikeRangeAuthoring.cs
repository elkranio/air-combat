using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M05StrikeRangeAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root+"Scenes/Sandboxes/M05StrikeRangeSandbox.unity";
        private const string MissionPath = Root+"Scenes/Missions/Mission05_Airshow.unity";
        private const string ShipPath = Root+"Prefabs/Environment/DC11_A2_NavalCarrierRefined.prefab";

        [MenuItem("Air Combat/Sandbox/Combat/Strike range (STRIKE01)")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("STRIKE01: exit Play Mode and finish compiling first.");
            for (int i=0; i<SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("STRIKE01: save or discard dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                return;
            }
            if (File.Exists(ScenePath) || File.Exists(ScenePath+".meta"))
                throw new InvalidOperationException("STRIKE01: refusing to overwrite an existing/unimported scene.");
            var shipPrefab = Require<GameObject>(ShipPath);
            var kestrel = Require<GameObject>(Root+"Prefabs/Chassis/Kestrel.prefab");
            var lynx = Require<GameObject>(Root+"Prefabs/Aircraft/PlayerLynx_Combat.prefab").GetComponent<FlightController>();
            var loadout = Require<CarrierAaLoadout>(Root+"Settings/DC11_CarrierAA_Loadout.asset");
            var lights = Require<GameObject>(Root+"Prefabs/Environment/CombatLightingRig.prefab");
            var sourceCamera = Require<GameObject>(Root+"Prefabs/Camera/ArcadeCameraRig.prefab").GetComponent<Camera>();
            var water = Require<Material>(Root+"Art/Environment/Mission05_Airshow/Sea.mat");
            if (!lynx || !sourceCamera || !loadout.IsConfigured || !kestrel.GetComponent<JetChassis>() || !shipPrefab.transform.Find("BridgeVisual"))
                throw new InvalidOperationException("STRIKE01: incomplete shared assets.");
            for (int i=1;i<=4;i++)
                if (!shipPrefab.transform.Find($"DefenseModule_{i:00}") || !shipPrefab.transform.Find($"DefenseVisual_{i:00}"))
                    throw new InvalidOperationException($"STRIKE01: missing A2 slot {i}.");
            // Read the saved mission in an isolated editor preview scene. Only
            // X/Z translation changes: all route angles and relative heights remain.
            ReadMission(out Vector3 runway,out Vector3 bridge,out Vector3 shipPosition,out Quaternion shipRotation);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(shipPrefab,scene);
            ship.name = "STRIKE01 / Dominion A2";
            ship.transform.SetPositionAndRotation(shipPosition,shipRotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ship.transform);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "STRIKE01 / review sea";
            sea.transform.position = new Vector3(0f,shipPosition.y-.15f,0f);
            sea.transform.localScale = new Vector3(1600f,1f,1600f);
            sea.GetComponent<MeshRenderer>().sharedMaterial = water;
            sea.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PrefabUtility.InstantiatePrefab(lights,scene);
            var cameraObject = new GameObject("STRIKE01 / spectator",typeof(Camera),typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>(); camera.CopyFrom(sourceCamera);
            camera.enabled = true; camera.targetTexture = null; camera.orthographic = true; camera.orthographicSize = 80f;
            camera.farClipPlane = Mathf.Max(2000f,camera.farClipPlane);
            Quaternion rotation = Quaternion.Euler(50f,0f,0f);
            camera.transform.SetPositionAndRotation(new Vector3(-600f,78f,0f)-rotation*Vector3.forward*380f,rotation);
            var lab = new GameObject("STRIKE01 / range review").AddComponent<M05StrikeRangeSandbox>();
            lab.Configure(ship.transform,kestrel,loadout,camera,runway,bridge,lynx.CruiseSpeed,78f);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("STRIKE01: save failed.");
            Selection.activeGameObject = lab.gameObject;
            Debug.Log($"STRIKE01: M05 runway {runway}, bridge {bridge}, carrier {shipPosition}, yaw {shipRotation.eulerAngles.y:F1}. Play / 1 farthest / 2 all / 3 off / R retry.",lab);
        }

        [MenuItem("Air Combat/Sandbox/Combat/Install SB02 bomb review (STRIKEBOMB01)")]
        public static void InstallBombReview()
        {
            OpenOrCreate();
            var scene = SceneManager.GetActiveScene();
            M05StrikeRangeSandbox lab = null;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var candidate in root.GetComponentsInChildren<M05StrikeRangeSandbox>(true))
            {
                if (lab) throw new InvalidOperationException("STRIKEBOMB01: duplicate range controller.");
                lab = candidate;
            }
            var wing = Require<GameObject>(Root+"Prefabs/Chassis/SB02_StrikeWing.prefab");
            if (!lab || !wing.GetComponent<JetChassis>() || !wing.GetComponent<JetChassis>().HasRequiredSockets)
                throw new InvalidOperationException("STRIKEBOMB01: missing lab or SB02 sockets.");
            var settings = new SerializedObject(lab);
            settings.FindProperty("kestrelArt").objectReferenceValue = wing;
            settings.FindProperty("strikeBombReview").boolValue = true;
            settings.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("STRIKEBOMB01: save failed.");
            Selection.activeGameObject = lab.gameObject;
            Debug.Log("STRIKEBOMB01: SB02 installed in existing range lab. Play starts AA off; 1/2 restore live AA modes.",lab);
        }
        private static void ReadMission(out Vector3 runway,out Vector3 bridge,out Vector3 shipPosition,out Quaternion shipRotation)
        {
            var preview = EditorSceneManager.OpenPreviewScene(MissionPath);
            try
            {
                Mission05Airshow mission = null;
                foreach (var root in preview.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<Mission05Airshow>(true))
                {
                    if (mission) throw new InvalidOperationException("STRIKE01: duplicate M05 mission controller.");
                    mission = candidate;
                }
                if (!mission || !mission.MapRunway) throw new InvalidOperationException("STRIKE01: missing M05 runway.");
                var ship = new SerializedObject(mission).FindProperty("waveCarrier").objectReferenceValue as Transform;
                if (!ship || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(ship.gameObject) != ShipPath || !ship.Find("BridgeVisual"))
                    throw new InvalidOperationException("STRIKE01: saved M05 no longer uses expected A2 bridge.");
                Vector3 offset = new Vector3(ship.position.x,0f,ship.position.z);
                runway = mission.MapRunway.position-offset;
                bridge = ship.Find("BridgeVisual").position-offset;
                shipPosition = ship.position-offset; shipRotation = ship.rotation;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }
        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("STRIKE01: missing "+path);
            return asset;
        }
    }
}
