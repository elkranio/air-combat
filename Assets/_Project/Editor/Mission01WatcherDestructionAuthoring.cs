using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class Mission01WatcherDestructionAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Mission = Root + "Scenes/Missions/Mission01_FirstSortie.unity";
        private const string Prefab = Root + "Prefabs/Aircraft/RE01_Watcher_Combat.prefab";
        private const string Set = Root + "Art/Aircraft/Dominion/RE01_Watcher/RE01_BreakupReview.asset";
        private const string Profile = Root + "Art/Weapons/ImpactProfiles/AircraftSkin_AC01.asset";
        private const string ShaderPath = Root + "Shaders/ImpactMeshParticles.shader";

        [MenuItem("Air Combat/Authoring/Missions/M01 - Promote Watcher destruction (M01PROD03)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("M01PROD03: use saved Edit Mode after successful compile/import.");
            var initial = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded ||
                initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("M01PROD03: resolve unsaved edits; open one saved scene.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Mission))
                throw new InvalidOperationException("M01PROD03: existing M01 scene missing.");
            var profile = Require<ImpactSurfaceProfile>(Profile);
            var set = Require<AircraftBreakupSet>(Set);
            var shader = Require<Shader>(ShaderPath);
            var prefab = Require<GameObject>(Prefab);
            if (!shader.isSupported || profile.weapon != ImpactWeaponKind.Autocannon ||
                profile.fragmentSuppressionRadius <= 0f || profile.fragmentSuppressionSeconds <= 0f ||
                set.sections == null || set.sections.Length != 3 ||
                !set.sections.Select(s => s == null ? AircraftSection.Body : s.kind).OrderBy(k => k)
                    .SequenceEqual(new[] { AircraftSection.LeftWing, AircraftSection.RightWing, AircraftSection.Tail }))
                throw new InvalidOperationException("M01PROD03: accepted HIT03/breakup assets or shader invalid.");
            ValidateTarget(prefab.GetComponent<WatcherTarget>(), set, profile, false);

            var scene = initial.path == Mission ? initial : EditorSceneManager.OpenScene(Mission, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var ground = roots.SelectMany(r => r.GetComponentsInChildren<MissionGroundSurface>(true)).Single();
            if (!ground.isActiveAndEnabled || !ground.Data || !ground.Data.IsValid)
                throw new InvalidOperationException("M01PROD03: install M01PROD02 first.");
            var encounter = roots.SelectMany(r => r.GetComponentsInChildren<Mission01ReconEncounter>(true)).Single();
            if (!encounter.isActiveAndEnabled || (encounter.transform.lossyScale - Vector3.one).sqrMagnitude > .0001f)
                throw new InvalidOperationException("M01PROD03: expected active, unit-scale M01 encounter owner.");
            using var serialized = new SerializedObject(encounter);
            var targetList = serialized.FindProperty("targets");
            if (targetList == null || targetList.arraySize != 3)
                throw new InvalidOperationException("M01PROD03: expected exactly three authored mission Watchers.");
            var targets = Enumerable.Range(0, targetList.arraySize)
                .Select(i => targetList.GetArrayElementAtIndex(i).objectReferenceValue as WatcherTarget).ToArray();
            if (targets.Distinct().Count() != 3)
                throw new InvalidOperationException("M01PROD03: duplicate mission target binding.");
            foreach (var target in targets)
            {
                ValidateTarget(target, set, profile, true);
                if (PrefabUtility.GetCorrespondingObjectFromSource(target.gameObject) != prefab)
                    throw new InvalidOperationException("M01PROD03: mission Watcher is not the shared combat prefab: " + target.name);
            }
            var services = roots.SelectMany(r => r.GetComponentsInChildren<ImpactFxService>(true)).ToArray();
            var bound = serialized.FindProperty("productionImpacts").objectReferenceValue as ImpactFxService;
            if (services.Length != 0 || bound)
            {
                if (services.Length == 1 && services[0] == bound && bound.gameObject == encounter.gameObject &&
                    bound.isActiveAndEnabled && ShaderOf(bound) == shader)
                { Debug.Log("M01PROD03 already installed; no changes."); return; }
                throw new InvalidOperationException("M01PROD03: unexpected existing impact service; inspect scene before retrying.");
            }
            try
            {
                var service = encounter.gameObject.AddComponent<ImpactFxService>();
                service.Configure(shader);
                encounter.ConfigureProductionImpacts(service);
                EditorUtility.SetDirty(service);
                EditorUtility.SetDirty(encounter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(encounter);
                if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene))
                    throw new IOException("M01PROD03: cannot save original mission.");
            }
            catch
            {
                // Only installer-owned edits were made to the initially clean scene.
                EditorSceneManager.OpenScene(Mission, OpenSceneMode.Single);
                throw;
            }
            Debug.Log("M01PROD03: three validated I1 Watchers; shared HIT03, Lo-Fi damage, breakup and F-aware wrecks bound. Play normal M01; retry with R.");
        }

        private static Shader ShaderOf(ImpactFxService service)
        {
            using var so = new SerializedObject(service);
            return so.FindProperty("meshParticleShader").objectReferenceValue as Shader;
        }

        private static void ValidateTarget(WatcherTarget target, AircraftBreakupSet set, ImpactSurfaceProfile profile, bool sceneTarget)
        {
            if (!target || target.GetComponents<BoxCollider>().Length == 0)
                throw new InvalidOperationException("M01PROD03: invalid combat target or missing hitboxes.");
            using var so = new SerializedObject(target);
            var model = so.FindProperty("visual").objectReferenceValue as Transform;
            if (!model || (model.lossyScale - Vector3.one).sqrMagnitude > .0001f ||
                so.FindProperty("productionImpactProfile").objectReferenceValue != profile ||
                so.FindProperty("productionBreakupSet").objectReferenceValue != set)
                throw new InvalidOperationException("M01PROD03: missing prefab destruction data or unexpected visual transform: " + target.name);
            if (sceneTarget && target.GetComponent<ImpactSurface>())
                throw new InvalidOperationException("M01PROD03: unexpected scene impact profile override: " + target.name);
            foreach (var section in set.sections)
            {
                if (section.pieces == null || section.pieces.Length == 0)
                    throw new InvalidOperationException("M01PROD03: empty breakup section.");
                foreach (var piece in section.pieces)
                {
                    if (piece == null || !piece.source || !piece.remaining || !piece.detached)
                        throw new InvalidOperationException("M01PROD03: missing breakup mesh.");
                    var child = model.Find(piece.partName);
                    if (!child || !child.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh != piece.source ||
                        !child.TryGetComponent<MeshRenderer>(out var renderer) || renderer.sharedMaterials.Length != 1 ||
                        child.localPosition.sqrMagnitude > .0001f || Quaternion.Angle(child.localRotation, Quaternion.identity) > .01f ||
                        (child.localScale - Vector3.one).sqrMagnitude > .0001f)
                        throw new InvalidOperationException("M01PROD03: stale I1 breakup binding: " + target.name + "/" + piece.partName);
                }
            }
        }

        private static T Require<T>(string path) where T : UnityEngine.Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!value) throw new InvalidOperationException("M01PROD03: missing " + path);
            return value;
        }
    }
}
