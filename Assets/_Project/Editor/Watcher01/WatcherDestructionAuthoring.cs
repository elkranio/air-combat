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
    public static class WatcherDestructionAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        private const string Paint = Root + "Art/Aircraft/Dominion/RE01_Watcher/PaintReview/";
        private const string ProfileFolder = Root + "Art/Weapons/ImpactProfiles";
        private const string ProfilePath = ProfileFolder + "/AircraftSkin_AC01.asset";
        private static readonly string[] PaintedNames = { "Hull", "Upper", "Gold" };

        [MenuItem("Air Combat/Sandbox/Combat/Watcher destruction (HIT01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("HIT01: use saved Edit Mode after successful compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("HIT01: save dirty scenes first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            { EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); return; }
            RefuseUnimported(ScenePath);

            var lynx = Require<GameObject>(Root + "Prefabs/Aircraft/PlayerLynx_Combat.prefab");
            var watcher = Require<GameObject>(Root + "Prefabs/Aircraft/RE01_Watcher_Combat.prefab");
            var cam = Require<GameObject>(Root + "Prefabs/Camera/ArcadeCameraRig.prefab");
            var lights = Require<GameObject>(Root + "Prefabs/Environment/CombatLightingRig.prefab");
            var hud = Require<GameObject>(Root + "Prefabs/UI/CombatHUD.prefab");
            var floor = Require<Material>(Root + "Art/Aircraft/Dominion/Jackal/ComparisonGround.mat");
            var r1 = Require<Material>(Paint + "R1_Paint.mat");
            var shader = Require<Shader>(Root + "Shaders/ImpactMeshParticles.shader");
            var uv = PaintedNames.ToDictionary(n => n, n => Require<Mesh>(Paint + n + "_PaintUV.asset"));
            var sourceGun = RequireAc01(lynx);
            var sourceRotor = watcher.GetComponentsInChildren<Transform>(true).Single(t => t.name == "PusherRotor");
            if (!sourceGun.Preset || !sourceRotor.parent || !watcher.GetComponent<WatcherTarget>() ||
                !lynx.GetComponent<JetAssembly>() || !lynx.GetComponent<PlayerWeaponTrigger>() ||
                !lynx.GetComponent<FlightController>() || !lynx.GetComponent<PlayerHitPoints>() ||
                !lynx.GetComponent<Afterburner>() || !lynx.GetComponent<AircraftRadar>() ||
                !lynx.GetComponent<AircraftTeam>() || !cam.GetComponent<CombatCameraRig>() || !hud.GetComponent<CombatHud>())
                throw new InvalidOperationException("HIT01: incomplete shared prefab bindings.");
            foreach (var name in PaintedNames)
            {
                var f = sourceRotor.parent.GetComponentsInChildren<MeshFilter>(true).Single(t => t.name == name);
                if (!f.sharedMesh || !f.GetComponent<MeshRenderer>() || f.sharedMesh.vertexCount != uv[name].vertexCount ||
                    f.sharedMesh.subMeshCount != uv[name].subMeshCount)
                    throw new InvalidOperationException("HIT01: R1 UV source mismatch: " + name);
            }
            var profile = AssetDatabase.LoadAssetAtPath<ImpactSurfaceProfile>(ProfilePath);
            if (!profile)
            {
                RefuseUnimported(ProfilePath);
                if (!AssetDatabase.IsValidFolder(ProfileFolder)) AssetDatabase.CreateFolder(Root + "Art/Weapons", "ImpactProfiles");
                profile = ScriptableObject.CreateInstance<ImpactSurfaceProfile>();
                profile.name = "AircraftSkin / AC-01";
                AssetDatabase.CreateAsset(profile, ProfilePath);
                AssetDatabase.SaveAssets();
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "HIT01 / flat practice field";
            ground.transform.localScale = new Vector3(400f, 1f, 400f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = floor;
            PrefabUtility.InstantiatePrefab(lights, scene);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(lynx, scene);
            player.transform.SetPositionAndRotation(new Vector3(0,78,-300), Quaternion.identity);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            var gun = RequireAc01(player);
            gun.gameObject.SetActive(true); gun.enabled = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(gun.gameObject);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gun);
            foreach (var c in player.GetComponentsInChildren<MonoBehaviour>(true))
                if (c is ITriggeredWeapon && c != gun)
                { c.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(c); }
            var trigger = player.GetComponent<PlayerWeaponTrigger>();
            trigger.enabled = true; trigger.SetAuthoringWeapon(gun);
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
            var cheats = player.GetComponent<MissionCheats>();
            if (cheats) { cheats.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(cheats); }
            var camera = (GameObject)PrefabUtility.InstantiatePrefab(cam, scene);
            camera.transform.position = player.transform.position + Vector3.up * 244f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(camera.transform);
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(hud, scene);
            var targets = new WatcherTarget[3];
            // First target starts directly ahead, crossing the nose axis. The other
            // two are separate patrols deeper into the practice field.
            var centers = new[] { new Vector3(0,78,-195), new Vector3(-105,78,-65), new Vector3(105,78,40) };
            for (int i = 0; i < targets.Length; i++)
            {
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(watcher, scene);
                obj.name = "HIT01 / Watcher " + (i+1).ToString("00");
                obj.transform.SetPositionAndRotation(centers[i], Quaternion.identity);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
                var visual = obj.GetComponentsInChildren<Transform>(true).Single(t => t.name == "PusherRotor").parent;
                foreach (var f in visual.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!uv.TryGetValue(f.name, out var mesh)) continue;
                    f.sharedMesh = mesh;
                    var r = f.GetComponent<MeshRenderer>();
                    var mats = r.sharedMaterials;
                    for (int slot = 0; slot < mats.Length; slot++) mats[slot] = r1;
                    r.sharedMaterials = mats;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                targets[i] = obj.GetComponent<WatcherTarget>();
                targets[i].ConfigureForAuthoring(visual, 36f, -90f, i == 2);
                PrefabUtility.RecordPrefabInstancePropertyModifications(targets[i]);
                obj.AddComponent<ImpactSurface>().Configure(profile);
            }
            var root = new GameObject("HIT01 / flight session");
            var service = root.AddComponent<ImpactFxService>(); service.Configure(shader);
            root.AddComponent<WatcherDestructionEncounter>().Configure(targets, gun, service);
            var session = root.AddComponent<FlightSession>();
            session.Configure(player.GetComponent<JetAssembly>(), camera.GetComponent<CombatCameraRig>(), 2000f);
            session.ConfigureHud(ui.GetComponent<CombatHud>(), Array.Empty<RadarAirContact>());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("HIT01: scene save failed.");
            Selection.activeGameObject = root;
            Debug.Log("HIT01: WatcherDestructionSandbox saved. Play / LMB AC-01 / F6 new or legacy / R reset.");
        }
        private static AutocannonWeapon RequireAc01(GameObject aircraft)
        {
            // Production Lynx carries both AC01_Autocannon and AC02_Continuous.
            // Bind the burst mount, not the first component in traversal order.
            var matches = aircraft.GetComponentsInChildren<AutocannonWeapon>(true)
                .Where(w => w.gameObject.name == "AC01_Autocannon").ToArray();
            if (matches.Length != 1 || !matches[0].Preset)
                throw new InvalidOperationException("HIT01: expected one AC01_Autocannon with a preset on " +
                    aircraft.name + "; found " + matches.Length + ".");
            return matches[0];
        }
        private static T Require<T>(string path) where T : Object
        { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) throw new InvalidOperationException("HIT01: missing " + path); return a; }
        private static void RefuseUnimported(string path)
        { if (File.Exists(path) || File.Exists(path+".meta")) throw new InvalidOperationException("HIT01: refusing to overwrite unimported " + path); }
    }
}
