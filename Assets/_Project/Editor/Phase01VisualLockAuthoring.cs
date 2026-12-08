using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Capture the actual approved runtime objects, not a second implementation of VISUAL01-14.
    // Explicit Play/Edit boundary: never save the live preview scene or rely on play-mode overrides.
    public static class Phase01VisualLockAuthoring
    {
        public const string SourceScene = "Assets/_Project/Scenes/Polish/Phase01_Airfield_Working.unity";
        public const string LockedScene = "Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity";
        public const string AssetRoot = "Assets/_Project/Art/Phase01VisualLock";
        public const string ProfilePath = AssetRoot + "/Phase01_DaylightClear.asset";
        private const string ManifestPath = AssetRoot + "/Capture.json";
        private const string PreparationKey = "AirCombat.VISUAL_LOCK01.SourceHash";
        private const int GradeLayer = 30;
        private const string VolumeName = "Phase01 Daylight Clear";
        private static readonly string[] BakedNames = { "Meadow and faceted terrain", "West windbreak",
            "East windbreak", "North ridge woodland", "South meadow woodland" };

        [Serializable] private sealed class Binding
        {
            public string[] hierarchy;
            public string bakedMesh;
            public int vertices, subMeshes;
            public string[] materials;
        }
        [Serializable] private sealed class CaptureData
        {
            public string sourceHash;
            public string[] sunPath, cameraPath;
            public Quaternion sunRotation;
            public Color sun, sky, equator, ground;
            public float intensity, shadow, ambientIntensity;
            public int ambientMode, volumeMask;
            public bool post;
            public Binding[] bindings;
        }

        [MenuItem("Air Combat/Authoring/Phase 01 Visual Lock/1 Prepare")]
        public static void Prepare()
        {
            RequireEditAndClean();
            RequireNoOutput();
            if (EditorSettings.enterPlayModeOptionsEnabled &&
                (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableSceneReload) != 0)
                throw new InvalidOperationException("VISUAL_LOCK01 requires Scene Reload when entering Play Mode. Enable it first.");
            if (SceneManager.GetActiveScene().path != SourceScene)
                EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
            var scene = SceneManager.GetActiveScene();
            Single<Phase01LightingReview>(scene);
            SessionState.SetString(PreparationKey, HashSource());
            Debug.Log("VISUAL_LOCK01: prepared clean source. Enter Play Mode, then call CaptureApproved().");
        }

        [MenuItem("Air Combat/Authoring/Phase 01 Visual Lock/2 Capture Approved (Play Mode)")]
        public static void CaptureApproved()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Enter Play Mode and wait for compilation/import to finish.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != SourceScene || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Expected only the prepared working airfield.");
            RequireNoOutput();
            string hash = HashSource();
            if (SessionState.GetString(PreparationKey, "") != hash)
                throw new InvalidOperationException("Run Prepare in Edit Mode first; source must not change after preparation.");
            var review = Single<Phase01LightingReview>(scene);
            review.SelectFinalGrade(1);
            if (!review.IsApprovedFinalGradeActive)
                throw new InvalidOperationException("Approved VISUAL14/1 chain did not complete. Inspect Console.");
            var sun = review.GetComponent<Light>();
            var camera = MainCamera(scene);
            var cameraData = camera.GetComponent<UniversalAdditionalCameraData>();
            var volume = review.ApprovedPreviewVolume;
            if (!cameraData || !cameraData.renderPostProcessing || cameraData.volumeLayerMask.value != (1 << GradeLayer)
                || !camera.allowHDR || !volume || !volume.isActiveAndEnabled || !volume.isGlobal || volume.gameObject.layer != GradeLayer
                || !Mathf.Approximately(volume.weight, 1f) || !volume.sharedProfile)
                throw new InvalidOperationException("Unexpected preview camera/volume state.");
            ValidateProfile(volume.sharedProfile);
            var filters = Components<MeshFilter>(scene);
            var renderers = Components<MeshRenderer>(scene);
            if (filters.Length != renderers.Length || filters.Any(f => !f.sharedMesh || !f.GetComponent<MeshRenderer>()))
                throw new InvalidOperationException("Unexpected working-scene mesh topology.");
            var transient = filters.Where(f => !EditorUtility.IsPersistent(f.sharedMesh)).ToArray();
            if (transient.Length != BakedNames.Length || BakedNames.Any(n => transient.Count(f => f.name == n) != 1))
                throw new InvalidOperationException("Expected exactly the approved terrain and four woodland meshes.");
            if (renderers.Any(r => r.isPartOfStaticBatch || r.HasPropertyBlock() || !r.GetComponent<MeshFilter>()))
                throw new InvalidOperationException("Cannot capture static-batched or property-block renderers losslessly.");
            if (Components<MeshCollider>(scene).Any(c => c.sharedMesh && !EditorUtility.IsPersistent(c.sharedMesh)))
                throw new InvalidOperationException("Unexpected transient collider; refusing visual-only capture.");
            var data = new CaptureData
            {
                sourceHash = hash, sunPath = Hierarchy(sun.transform), cameraPath = Hierarchy(camera.transform),
                sunRotation = sun.transform.rotation, sun = sun.color, intensity = sun.intensity, shadow = sun.shadowStrength,
                sky = RenderSettings.ambientSkyColor, equator = RenderSettings.ambientEquatorColor,
                ground = RenderSettings.ambientGroundColor, ambientIntensity = RenderSettings.ambientIntensity,
                ambientMode = (int)RenderSettings.ambientMode, volumeMask = cameraData.volumeLayerMask.value,
                post = cameraData.renderPostProcessing
            };
            bool ownsFolder = false;
            try
            {
                EnsureFolder("Assets/_Project/Art");
                EnsureFolder(AssetRoot);
                ownsFolder = true;
                EnsureFolder(AssetRoot + "/Materials");
                EnsureFolder(AssetRoot + "/Meshes");
                var materials = new Dictionary<Material, string>();
                var bindings = new List<Binding>();
                foreach (var filter in filters.OrderBy(f => string.Join("/", Hierarchy(f.transform)), StringComparer.Ordinal))
                {
                    var mesh = filter.sharedMesh;
                    var renderer = filter.GetComponent<MeshRenderer>();
                    var slots = renderer.sharedMaterials;
                    if (slots.Length != mesh.subMeshCount || slots.Any(m => !m || !m.shader))
                        throw new InvalidOperationException("Invalid material slots: " + filter.name);
                    var item = new Binding { hierarchy = Hierarchy(filter.transform), vertices = mesh.vertexCount,
                        subMeshes = mesh.subMeshCount, materials = new string[slots.Length] };
                    if (!EditorUtility.IsPersistent(mesh))
                    {
                        string path = AssetRoot + "/Meshes/" + SafeName(filter.name) + ".asset";
                        var copy = Object.Instantiate(mesh);
                        copy.name = filter.name + " - Phase01";
                        copy.hideFlags = HideFlags.None;
                        AssetDatabase.CreateAsset(copy, path);
                        AssetDatabase.SaveAssetIfDirty(copy);
                        item.bakedMesh = path;
                    }
                    for (int i = 0; i < slots.Length; i++)
                    {
                        var material = slots[i];
                        if (!materials.TryGetValue(material, out string path))
                        {
                            // Copy every displayed material, including unchanged slots: the phase palette
                            // must be independent of future edits to the historical art study.
                            foreach (string property in material.GetTexturePropertyNames())
                            {
                                var texture = material.GetTexture(property);
                                if (texture && !EditorUtility.IsPersistent(texture))
                                    throw new InvalidOperationException("Transient material texture: " + material.name + "/" + property);
                            }
                            path = AssetRoot + "/Materials/" + materials.Count.ToString("D3") + "_" + SafeName(material.name) + ".mat";
                            var copy = Object.Instantiate(material);
                            copy.name = material.name;
                            copy.hideFlags = HideFlags.None;
                            AssetDatabase.CreateAsset(copy, path);
                            AssetDatabase.SaveAssetIfDirty(copy);
                            materials.Add(material, path);
                        }
                        item.materials[i] = path;
                    }
                    bindings.Add(item);
                }
                CopyProfile(volume.sharedProfile);
                data.bindings = bindings.ToArray();
                File.WriteAllText(ManifestPath, JsonUtility.ToJson(data, true) + "\n");
                AssetDatabase.ImportAsset(ManifestPath, ImportAssetOptions.ForceSynchronousImport);
                if (HashSource() != hash) throw new InvalidOperationException("Source scene unexpectedly changed on disk.");
                Debug.Log($"VISUAL_LOCK01: captured {transient.Length} meshes, {materials.Count} shared materials, {bindings.Count} renderers and grade. Take reference screenshot (H hides legend), stop Play Mode, then call ApplyCaptured().");
            }
            catch
            {
                if (ownsFolder) AssetDatabase.DeleteAsset(AssetRoot);
                throw;
            }
        }

        [MenuItem("Air Combat/Authoring/Phase 01 Visual Lock/3 Apply Captured (Edit Mode)")]
        public static void ApplyCaptured()
        {
            RequireEditAndClean();
            if (File.Exists(LockedScene) || AssetDatabase.LoadAssetAtPath<SceneAsset>(LockedScene))
                throw new InvalidOperationException("Locked scene already exists. Refusing to overwrite.");
            if (!File.Exists(ManifestPath)) throw new InvalidOperationException("No completed capture. Run steps 1 and 2.");
            var data = JsonUtility.FromJson<CaptureData>(File.ReadAllText(ManifestPath));
            if (data == null || data.sourceHash != HashSource() || data.bindings == null || data.bindings.Length == 0
                || data.volumeMask != (1 << GradeLayer) || !data.post)
                throw new InvalidOperationException("Capture/source mismatch. Refusing to apply stale capture.");
            var profile = Load<VolumeProfile>(ProfilePath);
            ValidateProfile(profile);
            bool ownsScene = false;
            try
            {
                if (!AssetDatabase.CopyAsset(SourceScene, LockedScene)) throw new IOException("Could not copy working scene.");
                ownsScene = true;
                var scene = EditorSceneManager.OpenScene(LockedScene, OpenSceneMode.Single);
                var review = Single<Phase01LightingReview>(scene);
                // OnDisable has no captured runtime state in this freshly opened Edit Mode scene.
                Object.DestroyImmediate(review);
                if (Components<MeshFilter>(scene).Length != data.bindings.Length)
                    throw new InvalidOperationException("Scene renderer count differs from capture.");
                foreach (var item in data.bindings)
                {
                    var target = Resolve(scene, item.hierarchy);
                    var filter = target.GetComponent<MeshFilter>();
                    var renderer = target.GetComponent<MeshRenderer>();
                    if (!filter || !renderer) throw new InvalidOperationException("Missing target: " + target.name);
                    if (!string.IsNullOrEmpty(item.bakedMesh)) filter.sharedMesh = Load<Mesh>(item.bakedMesh);
                    if (!filter.sharedMesh || filter.sharedMesh.vertexCount != item.vertices || filter.sharedMesh.subMeshCount != item.subMeshes)
                        throw new InvalidOperationException("Mesh differs from capture: " + target.name);
                    renderer.sharedMaterials = item.materials.Select(Load<Material>).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                var sun = Resolve(scene, data.sunPath).GetComponent<Light>();
                var camera = Resolve(scene, data.cameraPath).GetComponent<Camera>();
                if (!sun || !camera || !camera.allowHDR) throw new InvalidOperationException("Sun/camera missing.");
                sun.transform.rotation = data.sunRotation;
                sun.color = data.sun; sun.intensity = data.intensity; sun.shadowStrength = data.shadow;
                RenderSettings.ambientMode = (AmbientMode)data.ambientMode;
                RenderSettings.ambientSkyColor = data.sky; RenderSettings.ambientEquatorColor = data.equator;
                RenderSettings.ambientGroundColor = data.ground; RenderSettings.ambientIntensity = data.ambientIntensity;
                var cameraData = camera.GetComponent<UniversalAdditionalCameraData>();
                if (!cameraData || Components<Volume>(scene).Length != 0)
                    throw new InvalidOperationException("Unexpected saved camera/volume configuration.");
                var holder = new GameObject(VolumeName);
                SceneManager.MoveGameObjectToScene(holder, scene);
                holder.layer = GradeLayer;
                var volume = holder.AddComponent<Volume>();
                volume.isGlobal = true; volume.priority = 10000f; volume.weight = 1f; volume.sharedProfile = profile;
                cameraData.volumeLayerMask = data.volumeMask;
                cameraData.renderPostProcessing = data.post;
                EditorSceneManager.MarkSceneDirty(scene);
                ValidateScene(scene, data);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save locked scene.");
                // Reload from disk to catch accidental transient references or missing assets.
                scene = EditorSceneManager.OpenScene(LockedScene, OpenSceneMode.Single);
                ValidateScene(scene, data);
                if (HashSource() != data.sourceHash) throw new InvalidOperationException("Source scene changed on disk.");
                SessionState.EraseString(PreparationKey);
                Debug.Log("VISUAL_LOCK01: saved and reloaded " + LockedScene + ". No review component or transient render assets. Compare Play Mode against VISUAL14/1 before rollout.");
            }
            catch
            {
                if (ownsScene)
                {
                    // Only discard the scene created by this invocation. Never touch the working source.
                    if (SceneManager.GetActiveScene().path == LockedScene)
                    {
                        var failed = SceneManager.GetActiveScene();
                        var source = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Additive);
                        SceneManager.SetActiveScene(source);
                        EditorSceneManager.CloseScene(failed, true);
                    }
                    AssetDatabase.DeleteAsset(LockedScene);
                }
                throw;
            }
        }

        [MenuItem("Air Combat/Authoring/Phase 01 Visual Lock/4 Verify Locked")]
        public static void VerifyLocked()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != LockedScene) throw new InvalidOperationException("Open locked scene first.");
            var data = JsonUtility.FromJson<CaptureData>(File.ReadAllText(ManifestPath));
            ValidateScene(scene, data);
            Debug.Log("VISUAL_LOCK01: persistent scene references and accepted grade verified. Visual equivalence still requires screenshot comparison.");
        }

        private static void ValidateScene(Scene scene, CaptureData data)
        {
            if (Components<Phase01LightingReview>(scene).Length != 0 || Components<MeshFilter>(scene).Length != data.bindings.Length)
                throw new InvalidOperationException("Review component or renderer count mismatch.");
            foreach (var item in data.bindings)
            {
                var target = Resolve(scene, item.hierarchy);
                var mesh = target.GetComponent<MeshFilter>().sharedMesh;
                var slots = target.GetComponent<MeshRenderer>().sharedMaterials;
                if (!mesh || !EditorUtility.IsPersistent(mesh) || mesh.vertexCount != item.vertices || mesh.subMeshCount != item.subMeshes
                    || (!string.IsNullOrEmpty(item.bakedMesh) && AssetDatabase.GetAssetPath(mesh) != item.bakedMesh)
                    || slots.Length != item.materials.Length || slots.Where((m,i) => !m || AssetDatabase.GetAssetPath(m) != item.materials[i]).Any())
                    throw new InvalidOperationException("Persistent reference mismatch: " + target.name);
            }
            var camera = MainCamera(scene);
            var cd = camera.GetComponent<UniversalAdditionalCameraData>();
            var volume = Single<Volume>(scene);
            var sun = Resolve(scene, data.sunPath).GetComponent<Light>();
            if (!cd || !camera.allowHDR || !cd.renderPostProcessing || cd.volumeLayerMask.value != data.volumeMask
                || !volume.isGlobal || !volume.isActiveAndEnabled || volume.gameObject.layer != GradeLayer
                || !Mathf.Approximately(volume.weight, 1f) || !Mathf.Approximately(volume.priority, 10000f)
                || AssetDatabase.GetAssetPath(volume.sharedProfile) != ProfilePath
                || !sun || Quaternion.Angle(sun.transform.rotation, data.sunRotation) > .01f || sun.color != data.sun
                || !Mathf.Approximately(sun.intensity, data.intensity) || !Mathf.Approximately(sun.shadowStrength, data.shadow)
                || (int)RenderSettings.ambientMode != data.ambientMode || RenderSettings.ambientSkyColor != data.sky
                || RenderSettings.ambientEquatorColor != data.equator || RenderSettings.ambientGroundColor != data.ground
                || !Mathf.Approximately(RenderSettings.ambientIntensity, data.ambientIntensity))
                throw new InvalidOperationException("Locked light/camera/volume differs from capture.");
            ValidateProfile(volume.sharedProfile);
            if (volume.sharedProfile.components.Any(c => !c || !EditorUtility.IsPersistent(c)))
                throw new InvalidOperationException("Profile includes transient overrides.");
        }

        private static void ValidateProfile(VolumeProfile profile)
        {
            if (!profile || !profile.TryGet<ColorAdjustments>(out var grade) || !grade.active
                || !grade.postExposure.overrideState || !Mathf.Approximately(grade.postExposure.value, .61f)
                || !Mathf.Approximately(grade.contrast.value, 0f) || !Mathf.Approximately(grade.saturation.value, 0f)
                || !Mathf.Approximately(grade.hueShift.value, 0f) || grade.colorFilter.value != Color.white
                || !profile.TryGet<Tonemapping>(out var tone) || !tone.active || !tone.mode.overrideState || tone.mode.value != TonemappingMode.ACES
                || !profile.TryGet<LiftGammaGain>(out var lift) || lift.active
                || !profile.TryGet<Bloom>(out var bloom) || !Mathf.Approximately(bloom.intensity.value, 0f))
                throw new InvalidOperationException("Expected exact VISUAL14/1 (ACES +0.61 EV, no extra grading/bloom).");
        }

        private static void CopyProfile(VolumeProfile source)
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Phase01_DaylightClear";
            AssetDatabase.CreateAsset(profile, ProfilePath);
            foreach (var component in source.components)
            {
                var copy = Object.Instantiate(component);
                copy.name = component.name;
                copy.hideFlags = HideFlags.None;
                AssetDatabase.AddObjectToAsset(copy, profile);
                profile.components.Add(copy);
                EditorUtility.SetDirty(copy);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }

        private static void RequireEditAndClean()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Stop Play Mode and wait for editor compilation/import.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save or discard your scene changes explicitly first.");
            if (SceneManager.sceneCount != 1) throw new InvalidOperationException("Close additional scenes first.");
        }
        private static void RequireNoOutput()
        {
            if (Directory.Exists(AssetRoot) || File.Exists(LockedScene) || AssetDatabase.IsValidFolder(AssetRoot))
                throw new InvalidOperationException("Capture/locked output already exists. Do not overwrite; finish ApplyCaptured or explicitly remove unneeded generated output.");
        }
        private static string HashSource()
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(SourceScene))).Replace("-", "");
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(slash + 1))))
                throw new IOException("Could not create " + path);
        }
        private static string SafeName(string name) => string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '_'));
        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("Missing asset: " + path);
            return asset;
        }
        private static T[] Components<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
        private static T Single<T>(Scene scene) where T : Component => Components<T>(scene).Single();
        private static Camera MainCamera(Scene scene) => Components<Camera>(scene).Single(c => c.CompareTag("MainCamera"));
        private static string[] Hierarchy(Transform t)
        {
            var names = new List<string>();
            for (; t; t = t.parent)
            {
                // Name + same-name sibling ordinal survives duplicate prefab instance names.
                var siblings = t.parent
                    ? Enumerable.Range(0, t.parent.childCount).Select(j => t.parent.GetChild(j))
                    : t.gameObject.scene.GetRootGameObjects().Select(r => r.transform);
                int ordinal = siblings.Count(x => x.name == t.name && x.GetSiblingIndex() < t.GetSiblingIndex());
                names.Add(ordinal + ":" + t.name);
            }
            names.Reverse(); return names.ToArray();
        }
        private static Transform Resolve(Scene scene, string[] hierarchy)
        {
            if (hierarchy == null || hierarchy.Length == 0) throw new InvalidOperationException("Empty hierarchy path.");
            Transform current = null;
            foreach (string segment in hierarchy)
            {
                int separator = segment.IndexOf(':');
                int ordinal = int.Parse(segment.Substring(0, separator));
                string name = segment.Substring(separator + 1);
                var siblings = current
                    ? Enumerable.Range(0, current.childCount).Select(j => current.GetChild(j))
                    : scene.GetRootGameObjects().Select(r => r.transform);
                current = siblings.Where(t => t.name == name).OrderBy(t => t.GetSiblingIndex()).ElementAt(ordinal);
            }
            return current;
        }
    }
}
