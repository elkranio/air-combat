using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class M01CloudArtAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/M01CloudStudySandbox.unity";
        private const string Art = "Assets/_Project/Art/Environment/M01CloudStudy03/";
        private const string Menu = "Air Combat/Authoring/M01 Clouds/CLOUD03/";

        private static Scene StudyScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null ||
                SceneManager.sceneCount != 1 || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("Open the saved M01CloudStudySandbox in idle Edit Mode.");
            return scene;
        }

        private static T[] Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        [MenuItem(Menu + "Install in saved sandbox")]
        public static void Install()
        {
            var scene = StudyScene();
            if (scene.isDirty) throw new InvalidOperationException("Save the cloud study before installing CLOUD03.");
            var existing = Find<M01CloudArtReview>(scene).SingleOrDefault();
            if (existing)
            {
                Selection.activeGameObject = existing.gameObject;
                return;
            }

            var older = Find<M01CloudVolumeReview>(scene).Single();
            var original = Find<M01CloudStudyReview>(scene).Single();
            var meshes = M01CloudArtReview.MeshNames.Select(name =>
                AssetDatabase.LoadAllAssetsAtPath(Art + name + ".fbx").OfType<Mesh>().Single()).ToArray();
            foreach (var mesh in meshes)
            {
                if (!mesh.HasVertexAttribute(VertexAttribute.Color) ||
                    !mesh.HasVertexAttribute(VertexAttribute.Normal) ||
                    mesh.bounds.size.x < 60 || mesh.bounds.size.y < 15 || mesh.bounds.size.z < 25)
                    throw new InvalidOperationException("Check the imported CLOUD03 colors, normals and scale: " + mesh.name);
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "CloudFacets.mat");
            if (!material)
            {
                var shader = Shader.Find("TridentElite/CLOUD03 Facets");
                if (!shader || !shader.isSupported) throw new InvalidOperationException("CLOUD03 shader unavailable.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, Art + "CloudFacets.mat");
            }

            // Same terrain-derived seam as the existing study. The two peak positions
            // place the cloud toward the camera on the southeast and southwest faces.
            Vector3 isolated = new(-54, 112, -1015);
            Vector3 seam = original.SeamCenter + new Vector3(14, 10, -22);
            Vector3 sunlit = original.PeakCenter + new Vector3(39, -22, -36);
            Vector3 shaded = original.PeakCenter + new Vector3(-64, -20, -54);

            var root = new GameObject("M01 / CLOUD03 Blender cloud comparison");
            bool olderActive = older.gameObject.activeSelf;
            bool originalActive = original.gameObject.activeSelf;
            try
            {
                var groups = new GameObject[meshes.Length];
                var peaks = new Transform[meshes.Length];
                for (int i = 0; i < meshes.Length; i++)
                {
                    var group = groups[i] = new GameObject(M01CloudArtReview.VariantName(i + 1));
                    group.transform.SetParent(root.transform, false);
                    AddCloud(group.transform, "Isolated", isolated, meshes[i], material);
                    AddCloud(group.transform, "Layout_05–06 seam", seam, meshes[i], material);
                    peaks[i] = AddCloud(group.transform, "Peak flank", sunlit, meshes[i], material);
                }

                root.AddComponent<M01CloudArtReview>().Configure(groups, peaks, isolated, seam, sunlit, shaded);
                original.gameObject.SetActive(false);
                older.gameObject.SetActive(false);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("CLOUD03 save failed.");
                Selection.activeGameObject = root;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                original.gameObject.SetActive(originalActive);
                older.gameObject.SetActive(olderActive);
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                throw;
            }
        }

        private static Transform AddCloud(Transform group, string name, Vector3 center, Mesh mesh, Material material)
        {
            var cloud = new GameObject(name);
            cloud.transform.SetParent(group, false);
            cloud.transform.position = center;
            cloud.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = cloud.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return cloud.transform;
        }

        public static void Select(int mode, int height = 0, bool shaded = false)
        {
            var scene = StudyScene();
            var review = Find<M01CloudArtReview>(scene).Single();
            Undo.RegisterFullObjectHierarchyUndo(review.gameObject, "Select CLOUD03 variant");
            review.Select(mode, height, shaded);
            EditorSceneManager.MarkSceneDirty(scene);
            SceneView.RepaintAll();
        }

        // Frame centers use the baseline elevation so peak comparisons keep identical framing.
        [MenuItem(Menu + "Capture selected with ART_CAPTURE01")]
        public static void CaptureSelected() => Debug.Log(string.Join("\n", CaptureSweep(Find<M01CloudArtReview>(StudyScene()).Single().Selected)));

        public static string[] CaptureSweep(int variant = -1)
        {
            var scene = StudyScene();
            var review = Find<M01CloudArtReview>(scene).Single();
            var follow = Find<ArcadeCameraFollow>(scene).Single(f => f.enabled && f.gameObject.activeInHierarchy);
            var properties = new SerializedObject(follow);
            var forward = Quaternion.Euler(properties.FindProperty("pitch").floatValue,
                properties.FindProperty("yaw").floatValue, 0) * Vector3.forward;
            if (forward.y >= -.1f) throw new InvalidOperationException("CLOUD03 requires the saved arcade camera.");
            if (variant < -1 || variant > M01CloudArtReview.MeshNames.Length)
                throw new ArgumentOutOfRangeException(nameof(variant));

            const float altitude = 78;
            var paths = new List<string>();
            int mode = review.Selected, level = review.Elevation;
            bool shade = review.Shaded;
            void Capture(int choice, string view, Vector3 location)
            {
                var point = location + forward * ((altitude - location.y) / forward.y);
                paths.Add($"{choice},{view},{ArtCapture.CapturePoint(point.x, point.z, focusY: altitude)}");
            }

            try
            {
                int first = variant < 0 ? 0 : variant;
                int last = variant < 0 ? M01CloudArtReview.MeshNames.Length : variant;
                for (int choice = first; choice <= last; choice++)
                {
                    review.Select(choice, 0, false);
                    Capture(choice, "isolated", review.IsolatedCenter);
                    Capture(choice, "seam", review.SeamCenter);
                    foreach (bool shaded in new[] { false, true })
                    {
                        for (int height = choice == 0 ? 0 : -1; height <= (choice == 0 ? 0 : 1); height++)
                        {
                            review.Select(choice, height, shaded);
                            Capture(choice, $"{(shaded ? "shade" : "sun")}_{height}", review.PeakFrameCenter);
                        }
                    }
                }
            }
            finally
            {
                review.Select(mode, level, shade);
                SceneView.RepaintAll();
            }
            return paths.ToArray();
        }
    }

    [CustomEditor(typeof(M01CloudArtReview))]
    internal sealed class M01CloudArtReviewInspector : Editor
    {
        private static readonly string[] Variants = Enumerable.Range(0, M01CloudArtReview.MeshNames.Length + 1)
            .Select(M01CloudArtReview.VariantName).ToArray();
        private static readonly string[] Heights = { "Low (-9 m)", "Mid", "High (+9 m)" };
        private static readonly string[] Flanks = { "Sunlit southeast", "Shaded southwest" };

        public override void OnInspectorGUI()
        {
            var review = (M01CloudArtReview)target;
            EditorGUI.BeginChangeCheck();
            int variant = EditorGUILayout.Popup("Variant", review.Selected, Variants);
            int elevation = EditorGUILayout.Popup("Peak height", review.Elevation + 1, Heights) - 1;
            bool shaded = EditorGUILayout.Popup("Peak flank", review.Shaded ? 1 : 0, Flanks) == 1;
            if (EditorGUI.EndChangeCheck())
            {
                if (EditorApplication.isPlaying) review.Select(variant, elevation, shaded);
                else M01CloudArtAuthoring.Select(variant, elevation, shaded);
            }

            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                if (GUILayout.Button("Capture with ART_CAPTURE01")) M01CloudArtAuthoring.CaptureSelected();
            }
        }
    }
}
