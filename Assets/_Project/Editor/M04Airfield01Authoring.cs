using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    internal static class M04Airfield01Authoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Mission04_BridgeOperation.unity";
        // Exact prefab GUID used by the accepted M03 Trident airfield instance.
        private const string AirfieldGuid = "834d7689a10c43f0b9837327ed03c4a1";
        private const string InstanceName = "M04 / Trident airfield";
        private static readonly Vector3 RunwayCenter = new Vector3(-1500f, .052f, -1000f);
        // M03's authored runway marker, relative to the reusable prefab.
        private static readonly Vector3 LocalRunway = new Vector3(108.25314f, .052f, -62.500027f);
        private const float LocalRunwayYaw = 30f;
        private const float RunwaySpawnOffset = 92f;
        private const float SpawnY = .8857401f; // existing Lynx M03 parked height

        [MenuItem("Air Combat/Missions/M04 - Install AIRFIELD01 takeoff trial")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var trial = roots.SelectMany(r => r.GetComponentsInChildren<M04ShipTrial>(true)).SingleOrDefault();
            var session = trial ? trial.GetComponent<FlightSession>() : null;
            var map = trial ? trial.GetComponent<TacticalMapView>() : null;
            var player = roots.SelectMany(r => r.GetComponentsInChildren<JetAssembly>(true))
                .SingleOrDefault(j => j.GetComponent<MissionCheats>() != null);
            var bridge = roots.SingleOrDefault(r => r.name == "BRIDGE01 / railway bridge");
            var environment = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var ground = environment ? environment.transform.Find("M04 - LAYOUT02 riverbed")?.GetComponent<MeshCollider>() : null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(AirfieldGuid));
            if (!trial || !session || !map || !player || !bridge || !ground || !prefab)
            { Debug.LogError("AIRFIELD01: missing saved M04 trial, bridge, ground, player, map or M03 airfield prefab. Nothing changed."); return; }
            if (trial.GetComponent<M04AirfieldLaunch>() || roots.Any(r => r.name == InstanceName))
            { Debug.Log("AIRFIELD01 already installed or partially present; no duplicate created."); return; }

            Vector3 direction = bridge.transform.position - RunwayCenter; direction.y = 0f; direction.Normalize();
            Quaternion runwayRotation = Quaternion.LookRotation(direction, Vector3.up);
            Quaternion rootRotation = runwayRotation * Quaternion.Euler(0f, -LocalRunwayYaw, 0f);
            Vector3 rootPosition = RunwayCenter - rootRotation * LocalRunway;
            var spawn = RunwayCenter - direction * RunwaySpawnOffset; spawn.y = SpawnY;
            var flight = player.GetComponent<FlightController>();
            if (!flight) { Debug.LogError("AIRFIELD01: missing player flight controller."); return; }
            var cheats = player.GetComponent<MissionCheats>();
            var cheatData = new SerializedObject(cheats);
            var skip = cheatData.FindProperty("skipTakeoff");
            if (skip == null) { Debug.LogError("AIRFIELD01: skipTakeoff property not found."); return; }

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Install M04 AIRFIELD01");
            try
            {
                var field = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (!field) throw new InvalidOperationException("Could not instantiate existing airfield prefab.");
                Undo.RegisterCreatedObjectUndo(field, "Create M04 airfield");
                field.name = InstanceName; field.transform.SetPositionAndRotation(rootPosition, rootRotation);
                PrefabUtility.RecordPrefabInstancePropertyModifications(field);
                PrefabUtility.RecordPrefabInstancePropertyModifications(field.transform);
                Physics.SyncTransforms();
                // Validate full renderer footprint on the actual dry terrain, not
                // only the runway center. Also reserve the scripted roll path.
                foreach (var renderer in field.GetComponentsInChildren<Renderer>(true))
                {
                    if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    Bounds b = renderer.bounds;
                    for (int ix = -1; ix <= 1; ix++) for (int iz = -1; iz <= 1; iz++)
                        CheckDry(new Vector3(b.center.x + ix*b.extents.x, 0f, b.center.z + iz*b.extents.z), ground);
                }
                float rollDistance = .5f * flight.CruiseSpeed * 2.2f;
                for (float d = 0f; d <= rollDistance + 10f; d += 5f) CheckDry(spawn + direction * d, ground);
                var marker = new GameObject("M04 / friendly runway center");
                Undo.RegisterCreatedObjectUndo(marker, "Create runway reference");
                marker.transform.SetParent(field.transform, false);
                marker.transform.localPosition = LocalRunway;
                marker.transform.localRotation = Quaternion.Euler(0f, LocalRunwayYaw, 0f);
                Undo.RecordObject(player.transform, "Park Lynx on runway");
                player.transform.SetPositionAndRotation(spawn, runwayRotation);
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                Undo.RecordObject(cheats, "Enable normal takeoff");
                skip.boolValue = false; cheatData.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
                var launch = Undo.AddComponent<M04AirfieldLaunch>(trial.gameObject);
                launch.ConfigureForAuthoring(marker.transform, bridge.transform);
                EditorUtility.SetDirty(launch);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M04 scene save failed.");
                Undo.CollapseUndoOperations(undo);
                Selection.activeGameObject = field;
                Debug.Log($"AIRFIELD01 installed: runway {RunwayCenter}, bridge distance {Vector3.Distance(spawn, bridge.transform.position):F0}u. W takeoff, R retry; Tab auto-bakes airfield and displays bridge. No terrain or ship changes.", field);
            }
            catch (Exception ex) { Undo.RevertAllDownToGroup(undo); Debug.LogException(ex); }
        }

        private static void CheckDry(Vector3 p, MeshCollider ground)
        {
            p.y = 150f;
            if (!ground.Raycast(new Ray(p, Vector3.down), out RaycastHit hit, 250f) || Mathf.Abs(hit.point.y) > .6f)
                throw new InvalidOperationException("AIRFIELD01: footprint is not on dry level terrain near " + p);
        }
    }
}
