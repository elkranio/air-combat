using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // AS03: bind the saved AS02 scene in place. Never call AS02 Create or
    // rebuild the venue, change shared assets, or add a build-settings entry.
    public static class Mission05AirshowLifecycleAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Missions/Mission05_Airshow.unity";
        private const string Parent = "Assets/_Project/Art/Environment/Mission05_Airshow";
        private const string Folder = Parent + "/AS03";
        private const string Reference = "Tools/Airshow/AIRSHOW05/03-staircase";

        [MenuItem("Air Combat/Authoring/Legacy/Missions/M05 Bind lifecycle (AS03)")]
        private static void FromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Bind();
        }

        [MenuItem("Air Combat/Authoring/Legacy/Missions/M05 Bind shared systems and map (AS04)")]
        private static void SharedFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BindShared();
        }

        // AS04 migration: existing saved M05 only. No AS02 regeneration, no
        // telemetry import, no player/camera pose writes, no shared asset edits.
        public static void BindShared()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("AS04: exit Play Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("AS04: save or discard dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("AS04: saved AS03 scene missing.");
            var scene = SceneManager.GetActiveScene().path == ScenePath && SceneManager.sceneCount == 1
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var session = roots.SelectMany(r => r.GetComponentsInChildren<FlightSession>(true)).Single();
            var mission = session.GetComponent<Mission05Airshow>();
            var player = roots.Single(r => r.name == "PlayerLynx_Combat");
            var flight = player.GetComponent<FlightController>();
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            var cheats = player.GetComponent<MissionCheats>();
            var groundRoot = roots.Single(r => r.name == "M05 / Coast and sea").transform;
            // The authored names contain literal slashes, not hierarchy paths.
            var ground = groundRoot.Cast<Transform>().SingleOrDefault(t => t.name == "M05 / Ground")?.GetComponent<Renderer>();
            var water = groundRoot.Cast<Transform>().SingleOrDefault(t => t.name == "M05 / Water surface")?.GetComponent<MeshFilter>();
            var runway = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Single(t => t.name == "M05 / friendly runway center");
            const string hudPath = "Assets/_Project/Prefabs/UI/CombatHUD.prefab";
            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(hudPath);
            var missing = new[]
            {
                !mission ? "Mission05Airshow" : null,
                !flight ? "FlightController" : null,
                !trigger ? "PlayerWeaponTrigger" : null,
                !cheats ? "MissionCheats" : null,
                !ground ? "M05 / Ground Renderer" : null,
                !water ? "M05 / Water surface MeshFilter" :
                    !water.sharedMesh ? "M05 water mesh" :
                    !water.sharedMesh.isReadable ? "M05 water mesh not readable" : null,
                !hudPrefab ? hudPath : !hudPrefab.GetComponent<CombatHud>() ? "CombatHud on prefab" : null
            }.Where(s => s != null).ToArray();
            if (missing.Length != 0)
                throw new InvalidOperationException("AS04: missing or invalid inputs: " + string.Join(", ", missing));
            var hud = roots.SelectMany(r => r.GetComponentsInChildren<CombatHud>(true)).SingleOrDefault();
            var map = roots.SelectMany(r => r.GetComponentsInChildren<TacticalMapView>(true)).SingleOrDefault();
            if (map && map.gameObject != session.gameObject)
                throw new InvalidOperationException("AS04: existing TacticalMapView is not on the mission/session root.");
            if (hud && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(hud.gameObject) != hudPath)
                throw new InvalidOperationException("AS04: existing HUD is not the shared prefab.");
            if (!hud) hud = ((GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene)).GetComponent<CombatHud>();
            hud.gameObject.SetActive(true);
            // Do not change any individual cheat values, including Skip Takeoff.
            cheats.enabled = true;
            flight.enabled = false; trigger.enabled = false;
            foreach (var obj in new Object[] { cheats, flight, trigger })
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            session.ConfigureHud(hud, Array.Empty<RadarAirContact>(), showWeapons: false);
            mission.ConfigureSharedForAuthoring(hud, ground, water, runway);
            if (!map) map = session.gameObject.AddComponent<TacticalMapView>();
            map.ConfigureForAuthoring(map.GeographyData, player.transform, Array.Empty<TacticalMapView.PlannedSam>(),
                Array.Empty<Transform>(), null, "COASTAL AIRSHOW");
            EditorSceneManager.MarkSceneDirty(scene);
            MissionAutoMap.Refresh(map, true);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("AS04: scene save failed.");
            Selection.activeGameObject = session.gameObject;
            Debug.Log("AS04: shared HUD/cheats and baked Tab map bound. Commit M05 and its generated MissionMaps asset/meta.");
        }

        public static void Bind()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("AS03: exit Play Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("AS03: save or discard dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) || !AssetDatabase.IsValidFolder(Parent))
                throw new InvalidOperationException("AS03: saved AS02 scene/art missing; refusing to generate it.");
            var scene = SceneManager.GetActiveScene().path == ScenePath && SceneManager.sceneCount == 1
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var transforms = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Named(string name) => transforms.Single(t => t.name == name);
            var spawn = Named("M05 / takeoff spawn");
            var start = Named("Staircase start (airborne)");
            var runway = Named("M05 / friendly runway center");
            var player = roots.Single(r => r.name == "PlayerLynx_Combat");
            var session = roots.SelectMany(r => r.GetComponentsInChildren<FlightSession>(true)).Single();
            var rig = roots.SelectMany(r => r.GetComponentsInChildren<CombatCameraRig>(true)).Single();
            var flight = player.GetComponent<FlightController>();
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            var cheats = player.GetComponent<MissionCheats>();
            var lab = session.GetComponent<AirshowSandbox>();
            var mission = session.GetComponent<Mission05Airshow>();
            if (!flight || !trigger || !cheats || (!lab && !mission) || (lab && mission) ||
                Vector3.Distance(start.position, new Vector3(0f, 78f, -1000f)) > .05f ||
                Quaternion.Angle(start.rotation, Quaternion.identity) > .05f ||
                Vector3.Dot(runway.forward, spawn.forward) < .99f)
                throw new InvalidOperationException("AS03: unexpected AS02 bindings or start pose.");
            var shaders = new[] { Shader.Find("AirCombat/SandboxEffect"), Shader.Find("AirCombat/AirshowCorridor"),
                Shader.Find("AirCombat/AirshowRibbonLite"), Shader.Find("Universal Render Pipeline/Lit") };
            if (shaders.Any(s => !s)) throw new InvalidOperationException("AS03: required show shader missing.");
            // Read all sources before making new files. The gzip is imported
            // unchanged as a .bytes TextAsset; no 1.9 MB JSON in this patch.
            string project = Path.GetDirectoryName(Application.dataPath);
            // The mission layout is separate; keep the original lab balloons.json unchanged.
            var sourceNames = new[] { "reference.result.json.gz", "reference.json", "mission05-balloons.json" };
            var targetNames = new[] { "StaircaseTelemetry.bytes", "StaircaseCommands.bytes", "StaircaseBalloons.bytes" };
            var bytes = sourceNames.Select(n => File.ReadAllBytes(Path.Combine(project, Reference, n))).ToArray();
            for (int i = 0; i < targetNames.Length; i++)
            {
                string target = Folder + "/" + targetNames[i];
                if (File.Exists(target) && !File.ReadAllBytes(target).SequenceEqual(bytes[i]))
                    throw new InvalidOperationException("AS03: existing asset differs; refusing to overwrite " + target);
            }
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                if (Directory.Exists(Folder) || File.Exists(Folder + ".meta")) throw new InvalidOperationException("AS03: orphan asset folder.");
                string guid = AssetDatabase.CreateFolder(Parent, "AS03");
                if (AssetDatabase.GUIDToAssetPath(guid) != Folder) throw new InvalidOperationException("AS03: could not create asset folder.");
            }
            var assets = new TextAsset[3];
            for (int i = 0; i < assets.Length; i++)
            {
                string target = Folder + "/" + targetNames[i];
                if (!File.Exists(target)) File.WriteAllBytes(target, bytes[i]);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
                assets[i] = AssetDatabase.LoadAssetAtPath<TextAsset>(target);
                if (!assets[i] || !assets[i].bytes.SequenceEqual(bytes[i])) throw new InvalidOperationException("AS03: invalid TextAsset " + target);
            }
            // Preserve all FlightSession serialized fields and scene-local tuning.
            // Its Awake captures the saved ground pose and owns R for this scene.
            if (!mission) mission = session.gameObject.AddComponent<Mission05Airshow>();
            mission.ConfigureForAuthoring(spawn, start, assets[0], assets[1], assets[2], shaders);
            if (lab) Object.DestroyImmediate(lab);
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            // ArcadeCameraFollow.Initialize derives clearance from authored Y.
            // Preserve AS02's 244-unit clearance even though the spawn is now on the ground.
            rig.transform.position = spawn.position + Vector3.up * 244f;
            flight.enabled = false;
            trigger.enabled = false;
            cheats.enabled = true;
            foreach (var obj in new Object[] { player.transform, rig.transform, flight, trigger, cheats })
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("AS03: scene save failed.");
            Selection.activeGameObject = session.gameObject;
            Debug.Log("AS03: M05 lifecycle bound; W takeoff, R runway retry. Commit the scene and AS03 TextAssets/metas.");
        }
    }
}
