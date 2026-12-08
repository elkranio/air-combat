using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M05CombatAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Missions/Mission05_Airshow.unity";
        [MenuItem("Air Combat/Authoring/Missions/M05 Bind first combat wave (COMBAT01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("M05 COMBAT01: wait for compile and exit Play Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05 COMBAT01: save or discard dirty scenes first.");
            var fighter = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Fighter.prefab");
            var bomber = Require<GameObject>(Root + "Prefabs/Aircraft/DC07_B_Harrier_Bomber.prefab");
            var core = Require<Material>(Root + "Art/Aircraft/Dominion/Jackal/Jackal_Steel.mat");
            var trail = Require<Material>(Root + "Art/Weapons/AC01_TracerCore.mat");
            Require<SceneAsset>(ScenePath);
            foreach (var art in new[] { fighter, bomber })
                if (!art.GetComponent<MeshFilter>() || !art.GetComponent<MeshFilter>().sharedMesh)
                    throw new InvalidOperationException("M05 COMBAT01: invalid Harrier art.");
            var scene = SceneManager.GetActiveScene().path == ScenePath ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var mission = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            var carrier = scene.GetRootGameObjects().Single(r => r.name == "M05 / Dominion carrier exterior (C01)");
            var s = new SerializedObject(mission);
            bool first = !s.FindProperty("harrierFighter").objectReferenceValue;
            s.FindProperty("waveCarrier").objectReferenceValue = carrier.transform;
            s.FindProperty("harrierFighter").objectReferenceValue = fighter;
            s.FindProperty("harrierBomber").objectReferenceValue = bomber;
            s.FindProperty("gaussCore").objectReferenceValue = core;
            s.FindProperty("gaussTrail").objectReferenceValue = trail;
            if (first) s.FindProperty("startAfterAtlas").boolValue = true;
            s.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M05 COMBAT01: save failed.");
            Selection.activeGameObject = mission.gameObject;
            Debug.Log("M05 COMBAT01: saved asset bindings. Start After Atlas is enabled on first install; uncheck for the full loop.", mission);
        }

        [MenuItem("Air Combat/Authoring/Missions/M05 Bind live Moray (MORAY02)")]
        public static void InstallMoray()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("M05 MORAY02: wait for compile and exit Play Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05 MORAY02: save or discard dirty scenes first.");
            var prefab = Require<GameObject>(Root + "Prefabs/Environment/Moray.prefab");
            if (!prefab.transform.Find("CoverLeft") || !prefab.transform.Find("CoverRight") || !prefab.transform.Find("MorayRound"))
                throw new InvalidOperationException("M05 MORAY02: invalid Moray prefab.");
            Require<SceneAsset>(ScenePath);
            var scene = SceneManager.GetActiveScene().path == ScenePath ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var mission = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            var s = new SerializedObject(mission);
            s.FindProperty("morayPrefab").objectReferenceValue = prefab;
            s.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M05 MORAY02: save failed.");
            Selection.activeGameObject = mission.gameObject;
            Debug.Log("M05 MORAY02: live Moray bound. Existing debug start and placement settings preserved.", mission);
        }

        [MenuItem("Air Combat/Authoring/Missions/M05 Open offshore combat area (SEA01)")]
        public static void ExpandSea()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("M05 SEA01: wait for compile and exit Play Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05 SEA01: save or discard dirty scenes first.");
            Require<SceneAsset>(ScenePath);
            var scene = SceneManager.GetActiveScene().path == ScenePath ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var mission = roots.SelectMany(r => r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            var view = roots.SelectMany(r => r.GetComponentsInChildren<TacticalMapView>(true)).Single();
            var carrier = roots.Single(r => r.name == "M05 / Dominion carrier exterior (C01)").transform;
            var s = new SerializedObject(mission);
            if (s.FindProperty("waveCarrier").objectReferenceValue != carrier ||
                !s.FindProperty("harrierFighter").objectReferenceValue || !s.FindProperty("harrierBomber").objectReferenceValue)
                throw new InvalidOperationException("M05 SEA01: install COMBAT01 bindings first.");
            if (!mission.MapGround || !mission.MapWater || !mission.MapRunway || !mission.MapWater.sharedMesh)
                throw new InvalidOperationException("M05 SEA01: missing coast, sea or runway.");
            var waterRenderer = mission.MapWater.GetComponent<Renderer>();
            if (!waterRenderer) throw new InvalidOperationException("M05 SEA01: missing water renderer.");
            // Preserve all inland and north/south limits. Only use the existing
            // eastern sea mesh; leave at least 250 units of visible surround.
            Rect old = mission.OperationBounds;
            Rect next = Rect.MinMaxRect(old.xMin, old.yMin, 5500f, old.yMax);
            Bounds ground = mission.MapGround.bounds, sea = waterRenderer.bounds;
            if (ground.min.x > next.xMin - 250f || ground.max.x < next.xMax + 250f ||
                ground.min.z > next.yMin - 250f || ground.max.z < next.yMax + 250f ||
                sea.max.x < next.xMax + 250f || sea.min.z > next.yMin - 250f || sea.max.z < next.yMax + 250f)
                throw new InvalidOperationException("M05 SEA01: existing mesh does not cover the expanded region and surround.");
            var position = new Vector3(4800f, carrier.position.y, 400f);
            if (!next.Contains(new Vector2(position.x, position.z)) || position.x < sea.min.x + 250f ||
                position.x > sea.max.x - 250f || position.z < sea.min.z + 250f || position.z > sea.max.z - 250f)
                throw new InvalidOperationException("M05 SEA01: carrier destination not safely within sea and operation bounds.");
            Undo.RecordObject(carrier, "Move Dominion carrier offshore");
            carrier.position = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(carrier);
            s.FindProperty("operationBounds").rectValue = next;
            // Initialize the replacement field on the old serialized scene once.
            if (old.xMax < 5499f) s.FindProperty("bomberCarrierOffset").floatValue = 150f;
            s.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M05 SEA01: save failed.");
            // Use the canonical M05 static bake and fingerprint; the carrier
            // and Harriers are live overlays, never baked into the texture.
            MissionAutoMap.Refresh(view, true);
            if (view.GeographyData == null || view.GeographyData.WorldBounds != next)
                throw new InvalidOperationException("M05 SEA01: baked map extent mismatch.");
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("M05 SEA01: map binding save failed.");
            Selection.activeGameObject = mission.gameObject;
            Debug.Log($"M05 SEA01: carrier {carrier.position}, operation {next.width}x{next.height}, map rebaked. Existing Start After Atlas setting preserved.", mission);
        }

        [MenuItem("Air Combat/Authoring/Missions/M05 Bind friendly strike (STRIKE03)")]
        public static void InstallStrike()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("M05 STRIKE03: wait for compile and exit Play Mode.");
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05 STRIKE03: save or discard dirty scenes first.");
            var art=Require<GameObject>(Root+"Prefabs/Chassis/SB02_StrikeWing.prefab");
            Require<SceneAsset>(ScenePath);
            var scene=SceneManager.GetActiveScene().path == ScenePath ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var mission=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            var s=new SerializedObject(mission);
            var carrier=s.FindProperty("waveCarrier").objectReferenceValue as Transform;
            var chassis=art.GetComponent<JetChassis>();
            var island=carrier ? carrier.Find("Island") : null;
            if (!chassis || !chassis.HasRequiredSockets || !mission.MapRunway || !carrier || !carrier.Find("BridgeVisual") ||
                !island || !island.GetComponent<MeshFilter>() || !island.GetComponent<MeshRenderer>())
                throw new InvalidOperationException("M05 STRIKE03: invalid SB02 or A2 bindings.");
            s.FindProperty("friendlyStrikeArt").objectReferenceValue=art;
            s.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M05 STRIKE03: save failed.");
            Selection.activeGameObject=mission.gameObject;
            Debug.Log("M05 STRIKE03: SB02 bound; existing checkpoint/debug flags preserved.",mission);
        }

        [MenuItem("Air Combat/Authoring/Missions/M05 Bind live carrier AA (CARRIERAA04)")]
        public static void InstallCarrierAa()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("M05 CARRIERAA04: wait for compile and exit Play Mode.");
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05 CARRIERAA04: save or discard dirty scenes first.");
            var profile=Require<CarrierAaLoadout>(Root+"Settings/DC11_CarrierAA_Loadout.asset");
            if (!profile.IsConfigured) throw new InvalidOperationException("M05 CARRIERAA04: DC11 missile is not bound.");
            Require<SceneAsset>(ScenePath);
            var scene=SceneManager.GetActiveScene().path == ScenePath ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var mission=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            var s=new SerializedObject(mission);
            var carrier=s.FindProperty("waveCarrier").objectReferenceValue as Transform;
            if (!carrier || !s.FindProperty("friendlyStrikeArt").objectReferenceValue)
                throw new InvalidOperationException("M05 CARRIERAA04: install STRIKE03 bindings first.");
            for (int i=1;i<=4;i++)
            {
                var module=carrier.Find($"DefenseModule_{i:00}");
                var mesh=module ? module.GetComponent<MeshFilter>() : null;
                if (!mesh || !mesh.sharedMesh || !carrier.Find($"DefenseVisual_{i:00}"))
                    throw new InvalidOperationException($"M05 CARRIERAA04: missing A2 slot {i:00}.");
            }
            s.FindProperty("carrierAaLoadout").objectReferenceValue=profile;
            s.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("M05 CARRIERAA04: save failed.");
            Selection.activeGameObject=mission.gameObject;
            Debug.Log($"M05 CARRIERAA04: DC11 bound | {profile.ModuleHp} HP | {profile.EngagementRange:F0}u | {profile.ShotInterval:F2}s. Existing scene and debug flags preserved.",mission);
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("M05 COMBAT01: missing " + path);
            return asset;
        }
    }
}
