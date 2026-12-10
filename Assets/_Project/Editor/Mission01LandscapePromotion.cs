using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // M01PROD01: transplant the saved F art, not the playable workbench scene.
    // No runtime generation, new colliders, or writes to the shared mesh banks.
    public static class Mission01LandscapePromotion
    {
        private const string Mission = "Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity";
        private const string Source = "Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity";
        private const string Ground = "Geography Study 02 / Ground";
        private const string Nature = "Geography Study 02 / Decoration anchors";
        private const string Grade = "Geography Study 02 / Daylight Clear";
        private const string Legacy = "Mission01 / Phase01 mesh ground";

        [MenuItem("Air Combat/Authoring/Missions/M01 - Promote F landscape (M01PROD01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating)
                throw new InvalidOperationException("M01PROD01: use saved Edit Mode after compilation/import.");
            var initial = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded ||
                initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("M01PROD01: open one saved scene; resolve unsaved edits first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Mission) ||
                !AssetDatabase.LoadAssetAtPath<SceneAsset>(Source))
                throw new InvalidOperationException("M01PROD01: restore the existing M01 and F scene from Git.");

            var target = initial.path == Mission ? initial : EditorSceneManager.OpenScene(Mission, OpenSceneMode.Single);
            var roots = target.GetRootGameObjects();
            var old = FindRoot(roots, Legacy);
            var existing = new[] { FindRoot(roots, Ground), FindRoot(roots, Nature), FindRoot(roots, Grade) };
            if (existing.All(go => go) && !old)
            {
                // Subsequent mission composition belongs to M01, not the old workbench.
                Debug.Log("M01PROD01 already installed. No changes; existing mission landscape retained.");
                return;
            }
            if (existing.Any(go => go) || !old)
                throw new InvalidOperationException("M01PROD01: unexpected/partial landscape installation; inspect M01 before proceeding.");
            RequireVisual(old);
            RequireHiddenLegacy(roots, "Mission01 / Faceted surface");
            RequireHiddenLegacy(roots, "Mission01 / Boundary surround (visual only)");
            var oldTerrain = RequireRoot(roots, "Mission01 / Editable terrain").GetComponent<Terrain>();
            if (!oldTerrain || oldTerrain.drawHeightmap || oldTerrain.drawTreesAndFoliage ||
                (oldTerrain.TryGetComponent<TerrainCollider>(out var terrainCollider) && terrainCollider.enabled))
                throw new InvalidOperationException("M01PROD01: expected hidden legacy Terrain data and disabled collider.");
            var targetLighting = ReadLighting(roots);

            Scene source = default;
            bool saved = false;
            try
            {
                // Move the three existing, validated roots between loaded scenes. Moving rather than
                // cloning/unpacking retains the stone prefab instances and their authored overrides.
                // The source is intentionally closed WITHOUT saving; only the mission is persisted.
                source = EditorSceneManager.OpenScene(Source, OpenSceneMode.Additive);
                var sourceRoots = source.GetRootGameObjects();
                var ground = RequireRoot(sourceRoots, Ground);
                var nature = RequireRoot(sourceRoots, Nature);
                var grade = RequireRoot(sourceRoots, Grade);
                RequireVisual(ground);
                RequireVisual(nature);
                RequireGrade(grade);
                var transfer = new[] { ground, nature, grade };
                RequireLocalReferences(transfer);
                int groundMeshes = CountMeshes(ground);
                int natureMeshes = CountMeshes(nature);
                int stoneInstances = nature.GetComponentsInChildren<Transform>(true)
                    .Count(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject));
                if (groundMeshes == 0 || natureMeshes == 0 || stoneInstances == 0 ||
                    !ground.activeSelf || !nature.activeSelf || !grade.activeSelf)
                    throw new InvalidOperationException("M01PROD01: F is incomplete or inactive; no mission changes saved.");

                var sourceLighting = ReadLighting(sourceRoots);
                if (sourceLighting.Rig.enabled)
                    throw new InvalidOperationException("M01PROD01: F does not have the approved disabled legacy lighting rig.");
                if (!SceneManager.SetActiveScene(source)) throw new InvalidOperationException("Cannot activate F for lighting capture.");
                var ambient = new AmbientSnapshot();
                if (!SceneManager.SetActiveScene(target)) throw new InvalidOperationException("Cannot activate M01.");

                foreach (var root in transfer) SceneManager.MoveGameObjectToScene(root, target);
                ApplyLighting(sourceLighting, targetLighting, ambient);
                // F already replaced this exact render-only hierarchy in the workbench.
                // Retain original mesh assets, hidden TerrainData, faceted surface and surround.
                Object.DestroyImmediate(old);

                if (CountMeshes(ground) != groundMeshes || CountMeshes(nature) != natureMeshes ||
                    nature.GetComponentsInChildren<Transform>(true)
                        .Count(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) != stoneInstances)
                    throw new InvalidOperationException("M01PROD01: transferred mesh/prefab counts changed.");
                RequireLocalReferences(transfer);
                if (!EditorSceneManager.CloseScene(source, true))
                    throw new IOException("M01PROD01: could not close F without saving; mission not saved.");
                source = default;
                if (!EditorSceneManager.MarkSceneDirty(target) || !EditorSceneManager.SaveScene(target))
                    throw new IOException("M01PROD01: unable to save original M01 scene.");
                saved = true;
                Selection.activeGameObject = ground;
                Debug.Log($"M01PROD01: saved {Mission}; {groundMeshes} ground meshes, " +
                    $"{natureMeshes} decoration meshes, {stoneInstances} prefab instance roots. " +
                    "F and shared assets unchanged. Legacy collision/height/map retained for M01PROD02.");
            }
            catch
            {
                // Input scenes were clean. Discard ONLY our unsaved staging changes, never user edits.
                if (!saved)
                {
                    try
                    {
                        if (source.IsValid() && source.isLoaded) EditorSceneManager.CloseScene(source, true);
                        EditorSceneManager.OpenScene(Mission, OpenSceneMode.Single);
                    }
                    catch (Exception recovery)
                    {
                        Debug.LogError("M01PROD01: recovery failed; inspect unsaved scenes and Git before saving. " + recovery);
                    }
                }
                throw;
            }
        }

        private static GameObject FindRoot(GameObject[] roots, string name)
        {
            var matches = roots.Where(go => go.name == name).ToArray();
            if (matches.Length > 1) throw new InvalidOperationException("Duplicate root: " + name);
            return matches.SingleOrDefault();
        }

        private static GameObject RequireRoot(GameObject[] roots, string name) =>
            FindRoot(roots, name) ?? throw new InvalidOperationException("Missing root: " + name);

        private static void RequireVisual(GameObject root)
        {
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                if (!component || !(component is Transform || component is MeshFilter || component is MeshRenderer))
                    throw new InvalidOperationException("Unexpected non-visual or missing component under " + root.name);
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (!filter.sharedMesh || !EditorUtility.IsPersistent(filter.sharedMesh))
                    throw new InvalidOperationException("Missing or nonpersistent mesh: " + filter.name);
        }

        private static void RequireGrade(GameObject root)
        {
            if (!root.TryGetComponent<Volume>(out var volume) || !volume.sharedProfile ||
                !EditorUtility.IsPersistent(volume.sharedProfile) || !volume.isGlobal ||
                root.GetComponentsInChildren<Component>(true).Any(c => !c || !(c is Transform || c is Volume)))
                throw new InvalidOperationException("Unexpected Daylight Clear volume structure.");
        }

        private static void RequireHiddenLegacy(GameObject[] roots, string name)
        {
            var go = RequireRoot(roots, name);
            if (go.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.gameObject.activeInHierarchy))
                throw new InvalidOperationException("Old visual surface still enabled: " + name);
        }

        private static int CountMeshes(GameObject root) => root.GetComponentsInChildren<MeshFilter>(true).Length;

        // Prevent copying scene-local references to the untransferred workbench gameplay.
        private static void RequireLocalReferences(GameObject[] roots)
        {
            foreach (var root in roots)
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                using var serialized = new SerializedObject(component);
                var property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var value = property.objectReferenceValue;
                    if (!value || EditorUtility.IsPersistent(value)) continue;
                    var referenced = value is Component c ? c.gameObject : value as GameObject;
                    if (!referenced) continue;
                    var t = referenced.transform;
                    if (!roots.Any(r => t == r.transform || t.IsChildOf(r.transform)))
                        throw new InvalidOperationException($"External scene reference in {component.name}: {property.propertyPath}");
                }
            }
        }

        private sealed class Lighting
        {
            public MonoBehaviour Rig;
            public Light Sun;
            public UniversalAdditionalLightData SunData;
            public UniversalAdditionalCameraData CameraData;
        }

        private static Lighting ReadLighting(GameObject[] roots)
        {
            var rig = roots.SelectMany(r => r.GetComponents<MonoBehaviour>())
                .Single(b => b && b.GetType().Name == "CombatLightingRig");
            var sun = rig.GetComponent<Light>();
            var camera = roots.Select(r => r.GetComponent<Camera>()).Single(c => c);
            var sunData = sun ? sun.GetComponent<UniversalAdditionalLightData>() : null;
            var cameraData = camera.GetComponent<UniversalAdditionalCameraData>();
            if (!sun || !sunData || !cameraData)
                throw new InvalidOperationException("Expected existing mission URP lighting and camera data.");
            return new Lighting { Rig = rig, Sun = sun, SunData = sunData, CameraData = cameraData };
        }

        private sealed class AmbientSnapshot
        {
            public readonly AmbientMode Mode = RenderSettings.ambientMode;
            public readonly Color Sky = RenderSettings.ambientSkyColor;
            public readonly Color Equator = RenderSettings.ambientEquatorColor;
            public readonly Color Ground = RenderSettings.ambientGroundColor;
            public readonly float Intensity = RenderSettings.ambientIntensity;
            public readonly bool Fog = RenderSettings.fog;
            public readonly Material Skybox = RenderSettings.skybox;
        }

        private static void ApplyLighting(Lighting source, Lighting target, AmbientSnapshot ambient)
        {
            // Same scope as GeographyAuthoring.ApplyLighting, using the saved F state.
            // Do not change the camera pose, projection, flight rig or global URP asset.
            target.Rig.enabled = false;
            EditorUtility.CopySerialized(source.Sun, target.Sun);
            target.Sun.transform.rotation = source.Sun.transform.rotation;
            EditorUtility.CopySerialized(source.SunData, target.SunData);
            target.CameraData.volumeLayerMask = source.CameraData.volumeLayerMask;
            target.CameraData.renderPostProcessing = source.CameraData.renderPostProcessing;
            foreach (Object obj in new Object[] { target.Rig, target.Sun, target.Sun.transform, target.SunData, target.CameraData })
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            RenderSettings.sun = target.Sun;
            RenderSettings.ambientMode = ambient.Mode;
            RenderSettings.ambientSkyColor = ambient.Sky;
            RenderSettings.ambientEquatorColor = ambient.Equator;
            RenderSettings.ambientGroundColor = ambient.Ground;
            RenderSettings.ambientIntensity = ambient.Intensity;
            RenderSettings.fog = ambient.Fog;
            RenderSettings.skybox = ambient.Skybox;
        }
    }
}
