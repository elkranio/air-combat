using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace AirCombat
{
    // Synchronous Edit Mode art review. No intentional scene edits/save, gameplay, or Assets output.
    public static class ArtCapture
    {
        const string OutputRoot = "Library/TridentElite/ArtCapture";
        const string Menu = "Air Combat/Tools/Art Capture/";
        const int DefaultWidth = 1600, DefaultHeight = 900, MaxFrames = 48;
        const float Overlap = .25f;

        // x/z are the exact center on the specified horizontal world plane. No flight lead.
        // scale = 1 is the serialized gameplay ortho size; 0.5 = closer, 2 = wider.
        public static string CapturePoint(float x, float z, float scale = 1f,
            int width = DefaultWidth, int height = DefaultHeight, float focusY = float.NaN)
        {
            var context = new Context(width, height, focusY);
            ValidateScale(scale);
            Check(Finite(x) && Finite(z), "Invalid point coordinates.");
            return Run(context, "point", new[] { new Shot("point", new Vector3(x, context.FocusY, z),
                context.Rotation, context.Size * scale) });
        }

        // One frame at gameplay scale, centered on the visible part of the target bounds.
        public static string CaptureObject(string name, float scale = 1f,
            int width = DefaultWidth, int height = DefaultHeight)
        {
            var context = new Context(width, height, float.NaN);
            ValidateScale(scale);
            var obj = context.Find(name);
            var bounds = ObjectBounds(obj);
            var rect = Project(VisibleBounds(bounds), context.Rotation);
            var center = OnPlane(rect.center, context.Rotation, context.FocusY);
            return Run(context, obj.name, new[] { new Shot("center", center,
                context.Rotation, context.Size * scale) });
        }

        // Full visible object, still at the gameplay viewing angle, but fitted for inspection.
        public static string CaptureFit(string name, int width = DefaultWidth, int height = DefaultHeight)
        {
            var context = new Context(width, height, float.NaN);
            var obj = context.Find(name);
            return Run(context, obj.name + "_fit", new[] { Fit(VisibleBounds(ObjectBounds(obj)), context,
                context.Rotation, "fit") });
        }

        // Cover the visible AABB in actual screen axes with 25% overlap at gameplay scale.
        // A CSV gives exact world-plane centers for a subsequent CapturePoint call.
        public static string CaptureObjectGrid(string name, float scale = 1f,
            int width = DefaultWidth, int height = DefaultHeight)
        {
            var context = new Context(width, height, float.NaN);
            ValidateScale(scale);
            var obj = context.Find(name);
            var rect = Project(VisibleBounds(ObjectBounds(obj)), context.Rotation);
            var size = context.Size * scale;
            var xs = Axis(rect.xMin - 2f, rect.xMax + 2f, 2f * size * context.Aspect);
            var ys = Axis(rect.yMin - 2f, rect.yMax + 2f, 2f * size);
            Check((long)xs.Length * ys.Length <= MaxFrames,
                "Grid exceeds " + MaxFrames + " frames. Increase scale or use CaptureFit/CapturePoint.");
            var shots = new List<Shot>();
            for (int row = 0; row < ys.Length; row++)
                for (int col = 0; col < xs.Length; col++)
                {
                    var center = OnPlane(new Vector2(xs[col], ys[ys.Length - 1 - row]),
                        context.Rotation, context.FocusY);
                    shots.Add(new Shot($"r{row + 1:D2}_c{col + 1:D2}", center, context.Rotation, size));
                }
            return Run(context, obj.name + "_grid", shots);
        }

        public static string CaptureTop(string name, int width = DefaultWidth, int height = DefaultHeight)
        {
            var context = new Context(width, height, float.NaN);
            var obj = context.Find(name);
            return Run(context, obj.name + "_top", new[] { Fit(ObjectBounds(obj), context,
                Quaternion.Euler(90f, 0f, 0f), "top") });
        }

        // Whole visible scene (may include decorative map surround). Use the explicit rectangle
        // overload when reviewing operation bounds, rather than a huge decorative background.
        public static string CaptureOverview()
        {
            var context = new Context(1600, 1600, float.NaN);
            return Run(context, "overview", new[] { Fit(context.SceneBounds, context,
                Quaternion.Euler(90f, 0f, 0f), "overview") });
        }

        public static string CaptureOverview(float minX, float minZ, float maxX, float maxZ,
            int width = 1600, int height = 1600)
        {
            var context = new Context(width, height, float.NaN);
            Check(Finite(minX) && Finite(minZ) && Finite(maxX) && Finite(maxZ) &&
                maxX > minX && maxZ > minZ, "Invalid overview rectangle.");
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(minX, context.SceneBounds.min.y, minZ),
                new Vector3(maxX, context.SceneBounds.max.y, maxZ));
            return Run(context, "overview", new[] { Fit(bounds, context,
                Quaternion.Euler(90f, 0f, 0f), "overview") });
        }

        // Always a directory (also for a single image); read index.csv for its PNG(s).
        public static string Latest()
        {
            var path = Path.GetFullPath(Path.Combine(OutputRoot, "latest.txt"));
            Check(File.Exists(path), "No successful capture yet.");
            var folder = File.ReadAllText(path).Trim();
            Check(Directory.Exists(folder), "Latest capture directory no longer exists.");
            Debug.Log("ART_CAPTURE01: " + folder);
            return folder;
        }

        [MenuItem(Menu + "Capture selection")]
        static void CaptureSelection() => CaptureObject(SelectedPath());
        [MenuItem(Menu + "Capture selection grid")]
        static void CaptureSelectionGrid() => CaptureObjectGrid(SelectedPath());
        [MenuItem(Menu + "Capture selection top")]
        static void CaptureSelectionTop() => CaptureTop(SelectedPath());
        [MenuItem(Menu + "Capture scene overview")]
        static void CaptureSceneOverview() => CaptureOverview();
        [MenuItem(Menu + "Open latest folder")]
        static void OpenLatest() => EditorUtility.RevealInFinder(Latest());

        static string SelectedPath()
        {
            Check(Selection.gameObjects.Length == 1 && Selection.activeGameObject != null &&
                Selection.activeGameObject.scene == SceneManager.GetActiveScene(), "Select one active-scene object.");
            return HierarchyPath(Selection.activeGameObject.transform);
        }

        static string HierarchyPath(Transform t)
        {
            var names = new List<string>();
            for (; t != null; t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names);
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("ART_CAPTURE01: " + message);
        }
        static void ValidateScale(float scale) => Check(Finite(scale) && scale >= .1f && scale <= 20f,
            "Scale must be between 0.1 and 20 (1 = gameplay). Use CaptureFit for larger areas.");
        static string F(float v) => v.ToString("0.######", CultureInfo.InvariantCulture);
        static string V(Vector3 v) => F(v.x) + "," + F(v.y) + "," + F(v.z);
        static string SafeName(string name) => new string(name.Select(c =>
            char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_').Take(70).ToArray());

        static IEnumerable<Renderer> VisibleRenderers(GameObject root) => root.GetComponentsInChildren<Renderer>(false)
            .Where(r => r && r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer) &&
                !(r is TrailRenderer) && !(r is LineRenderer));

        static Bounds Combine(IEnumerable<Bounds> values)
        {
            using (var items = values.GetEnumerator())
            {
                Check(items.MoveNext(), "No enabled renderers found.");
                var b = items.Current;
                while (items.MoveNext()) b.Encapsulate(items.Current);
                Check(Finite(b.min.x) && Finite(b.min.y) && Finite(b.min.z) && Finite(b.max.x) &&
                    Finite(b.max.y) && Finite(b.max.z), "Invalid renderer bounds.");
                return b;
            }
        }
        static Bounds ObjectBounds(GameObject obj) => Combine(VisibleRenderers(obj).Select(r => r.bounds));

        // Buried mountain skirts are not the visual review target. Keep the whole XZ extent;
        // omit below-world-zero height only when a mesh also extends above it.
        static Bounds VisibleBounds(Bounds bounds)
        {
            if (bounds.min.y < 0f && bounds.max.y > 0f)
                bounds.SetMinMax(new Vector3(bounds.min.x, 0f, bounds.min.z), bounds.max);
            return bounds;
        }
        static IEnumerable<Vector3> Corners(Bounds b)
        {
            foreach (float x in new[] { b.min.x, b.max.x })
                foreach (float y in new[] { b.min.y, b.max.y })
                    foreach (float z in new[] { b.min.z, b.max.z }) yield return new Vector3(x, y, z);
        }
        static Rect Project(Bounds b, Quaternion rotation)
        {
            var right = rotation * Vector3.right;
            var up = rotation * Vector3.up;
            float x0 = float.PositiveInfinity, y0 = x0, x1 = float.NegativeInfinity, y1 = x1;
            foreach (var corner in Corners(b))
            {
                float x = Vector3.Dot(corner, right), y = Vector3.Dot(corner, up);
                x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y);
                x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
        static Vector3 OnPlane(Vector2 screen, Quaternion rotation, float y)
        {
            var p = rotation * new Vector3(screen.x, screen.y, 0f);
            var forward = rotation * Vector3.forward;
            Check(Mathf.Abs(forward.y) > .1f, "Camera must look downward.");
            return p + forward * ((y - p.y) / forward.y);
        }
        static float[] Axis(float lo, float hi, float span)
        {
            Check(Finite(span) && span > 0f, "Invalid grid span.");
            if (hi - lo <= span) return new[] { (lo + hi) * .5f };
            var intervals = (hi - lo - span) / (span * (1f - Overlap));
            Check(Finite(intervals) && intervals < MaxFrames, "Grid axis exceeds frame limit; increase scale.");
            int count = Mathf.CeilToInt(intervals) + 1;
            return Enumerable.Range(0, count).Select(i =>
                Mathf.Lerp(lo + span * .5f, hi - span * .5f, i / (float)(count - 1))).ToArray();
        }
        static Shot Fit(Bounds bounds, Context context, Quaternion rotation, string label)
        {
            var rect = Project(bounds, rotation);
            var size = Mathf.Max(1f, Mathf.Max(rect.height, rect.width / context.Aspect) * .55f);
            return new Shot(label, OnPlane(rect.center, rotation, context.FocusY), rotation, size, bounds);
        }

        sealed class Context
        {
            public readonly Scene Scene;
            public readonly Camera Source;
            public readonly Quaternion Rotation;
            public readonly float Size, FocusY, CameraHeight;
            public readonly int Width, Height;
            public float Aspect => (float)Width / Height;
            public readonly Bounds SceneBounds;
            public readonly bool WasDirty;
            readonly GameObject[] roots;

            public Context(int width, int height, float focusY)
            {
                Check(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                    !EditorApplication.isUpdating, "Use idle Edit Mode after compilation/import.");
                Scene = SceneManager.GetActiveScene();
                Check(Scene.IsValid() && Scene.isLoaded && !string.IsNullOrEmpty(Scene.path) &&
                    SceneManager.sceneCount == 1 && PrefabStageUtility.GetCurrentPrefabStage() == null,
                    "Open one saved scene (not Prefab Mode).");
                Check(width >= 128 && height >= 128 && width <= 4096 && height <= 4096,
                    "Resolution must be 128..4096 pixels per axis.");
                Width = width; Height = height; WasDirty = Scene.isDirty;
                roots = Scene.GetRootGameObjects();
                var follows = roots.SelectMany(r => r.GetComponentsInChildren<ArcadeCameraFollow>(false))
                    .Where(f => f && f.enabled && f.gameObject.activeInHierarchy).ToArray();
                Check(follows.Length == 1, "Expected one active ArcadeCameraFollow. Found " + follows.Length + ".");
                var follow = follows[0];
                Source = follow.GetComponent<Camera>();
                Check(Source != null, "Missing gameplay camera.");
                var fields = new SerializedObject(follow);
                float pitch = ReadFloat(fields, "pitch"), yaw = ReadFloat(fields, "yaw");
                Size = ReadFloat(fields, "orthographicSize");
                Check(Finite(pitch) && pitch >= 40f && pitch <= 80f && Finite(yaw) && Finite(Size) && Size > 0f,
                    "Unexpected gameplay camera settings.");
                Rotation = Quaternion.Euler(pitch, yaw, 0f);
                var aircraft = fields.FindProperty("aircraft")?.objectReferenceValue as Transform;
                var components = roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(false))
                    .Where(b => b && b.gameObject.activeInHierarchy).ToArray();
                if (!aircraft)
                {
                    var sessions = components.Where(b => b.GetType().Name == "FlightSession").ToArray();
                    Check(sessions.Length == 1, "Cannot resolve the saved gameplay player/rig offset.");
                    var player = new SerializedObject(sessions[0]).FindProperty("player")?.objectReferenceValue as Component;
                    Check(player != null, "FlightSession player reference missing.");
                    aircraft = player.transform;
                }
                Check(aircraft.gameObject.scene == Scene, "Gameplay player is outside the active scene.");
                // Matches ArcadeCameraFollow.Initialize(), even before a scripted takeoff.
                CameraHeight = Mathf.Max(20f, Source.transform.position.y - aircraft.position.y);
                var launch = components.FirstOrDefault(b => b.GetType().Name == "Mission01LaunchSequence");
                var cruise = launch ? new SerializedObject(launch).FindProperty("cruiseAltitude") : null;
                FocusY = float.IsNaN(focusY) ? (cruise != null && cruise.propertyType == SerializedPropertyType.Float
                    ? cruise.floatValue : 78f) : focusY;
                Check(Finite(FocusY) && Finite(CameraHeight), "Invalid focus/height.");
                SceneBounds = Combine(roots.SelectMany(VisibleRenderers).Select(r => r.bounds));
                Check(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,
                    "Expected the production URP pipeline.");
            }
            static float ReadFloat(SerializedObject obj, string name)
            {
                var p = obj.FindProperty(name);
                Check(p != null && p.propertyType == SerializedPropertyType.Float, "Missing camera field " + name);
                return p.floatValue;
            }
            public GameObject Find(string name)
            {
                Check(!string.IsNullOrWhiteSpace(name), "Specify an active object name or exact hierarchy path.");
                var objects = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(false))
                    .Where(t => t.gameObject.activeInHierarchy).ToArray();
                // Names can themselves contain slashes (e.g. M01 / RIDGE_LAYOUT_CORRECT02).
                // Prefer exact names; use a full root-to-object path to disambiguate duplicates.
                var matches = objects.Where(t => t.name == name).ToArray();
                if (matches.Length != 1)
                {
                    var paths = objects.Where(t => HierarchyPath(t) == name).ToArray();
                    if (paths.Length > 0) matches = paths;
                }
                Check(matches.Length == 1, "Object '" + name + "' matched " + matches.Length +
                    " active objects. Use an exact hierarchy path.");
                return matches[0].gameObject;
            }
        }

        sealed class Shot
        {
            public readonly string Name;
            public readonly Vector3 Center;
            public readonly Quaternion Rotation;
            public readonly float Size;
            public readonly Bounds? InspectionBounds;
            public Shot(string name, Vector3 center, Quaternion rotation, float size, Bounds? inspectionBounds = null)
            { Name = name; Center = center; Rotation = rotation; Size = size; InspectionBounds = inspectionBounds; }
        }

        static string Run(Context context, string label, IEnumerable<Shot> plan)
        {
            var shots = plan.ToArray();
            Check(shots.Length > 0 && shots.Length <= MaxFrames, "Unexpected number of frames.");
            var timer = Stopwatch.StartNew();
            var root = Path.GetFullPath(OutputRoot);
            var folder = Path.Combine(root, DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture)
                + "_" + SafeName(label) + "_" + Guid.NewGuid().ToString("N").Substring(0, 6));
            Directory.CreateDirectory(folder);
            GameObject cameraObject = null;
            RenderTexture target = null;
            Texture2D readback = null;
            var previousTarget = RenderTexture.active;
            var index = new StringBuilder("file,center_x,center_y,center_z,camera_x,camera_y,camera_z,pitch,yaw,ortho_size,near,far,ms\n");
            bool finished = false;
            try
            {
                // Same proven single-camera SRP request used by LandscapeAtlasAuthoring.
                cameraObject = new GameObject("ART_CAPTURE01 temporary camera") { hideFlags = HideFlags.HideAndDontSave };
                var camera = cameraObject.AddComponent<Camera>();
                camera.CopyFrom(context.Source);
                camera.enabled = false;
                camera.targetTexture = null;
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                camera.orthographic = true;
                camera.aspect = context.Aspect;
                camera.allowDynamicResolution = false;
                var data = camera.GetUniversalAdditionalCameraData();
                // GetUniversalAdditionalCameraData can add a component if absent. Never call it on the source.
                if (context.Source.TryGetComponent<UniversalAdditionalCameraData>(out var sourceData))
                    EditorUtility.CopySerialized(sourceData, data);
                data.renderType = CameraRenderType.Base;
                data.cameraStack?.Clear();
                data.volumeTrigger = camera.transform;
                data.allowXRRendering = false;
                // No camera stack, HUD overlay, follow script, listener or player teleport.
                // Single-sample target matches the previously validated atlas readback path.
                target = new RenderTexture(context.Width, context.Height, 24, RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.sRGB) { hideFlags = HideFlags.HideAndDontSave, antiAliasing = 1 };
                Check(target.Create(), "Could not allocate render target.");
                readback = new Texture2D(context.Width, context.Height, TextureFormat.RGB24, false, false)
                    { hideFlags = HideFlags.HideAndDontSave };
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                Check(RenderPipeline.SupportsRenderRequest(camera, request), "URP single-camera request unsupported.");
                foreach (var shot in shots)
                {
                    var frame = Stopwatch.StartNew();
                    Check(SceneManager.GetActiveScene() == context.Scene && !EditorApplication.isPlayingOrWillChangePlaymode,
                        "Scene or editor mode changed.");
                    var forward = shot.Rotation * Vector3.forward;
                    var distance = context.CameraHeight / -forward.y;
                    camera.nearClipPlane = context.Source.nearClipPlane;
                    camera.farClipPlane = context.Source.farClipPlane;
                    if (shot.InspectionBounds.HasValue)
                    {
                        // Along the orthographic view axis this does not change screen framing.
                        // Do not move an angled fit camera kilometers away just to enclose unrelated scenery.
                        var depth = Corners(shot.InspectionBounds.Value)
                            .Select(p => Vector3.Dot(p - shot.Center, forward)).ToArray();
                        distance = Mathf.Max(distance, 20f - depth.Min());
                        if (forward.y < -.999f)
                            distance = Mathf.Max(distance, (context.SceneBounds.max.y - shot.Center.y + 20f) / -forward.y);
                        camera.nearClipPlane = .3f;
                        camera.farClipPlane = Mathf.Max(context.Source.farClipPlane, distance + depth.Max() + 20f);
                    }
                    camera.transform.SetPositionAndRotation(shot.Center - forward * distance, shot.Rotation);
                    camera.orthographicSize = shot.Size;
                    camera.ResetWorldToCameraMatrix();
                    camera.ResetProjectionMatrix();
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    readback.ReadPixels(new Rect(0f, 0f, context.Width, context.Height), 0, 0, false);
                    readback.Apply(false, false);
                    var bytes = readback.EncodeToPNG();
                    Check(bytes != null && bytes.Length > 0, "PNG encoding failed.");
                    string file = shot.Name + ".png";
                    File.WriteAllBytes(Path.Combine(folder, file), bytes);
                    frame.Stop();
                    index.Append(file).Append(',').Append(V(shot.Center)).Append(',').Append(V(camera.transform.position))
                        .Append(',').Append(F(shot.Rotation.eulerAngles.x)).Append(',').Append(F(shot.Rotation.eulerAngles.y))
                        .Append(',').Append(F(shot.Size)).Append(',').Append(F(camera.nearClipPlane)).Append(',')
                        .Append(F(camera.farClipPlane)).Append(',').Append(frame.ElapsedMilliseconds).Append('\n');
                }
                File.WriteAllText(Path.Combine(folder, "index.csv"), index.ToString());
                File.WriteAllText(Path.Combine(folder, "info.txt"),
                    "ART_CAPTURE01 Edit Mode static review\nScene: " + context.Scene.path + "\nResolution: " + context.Width + "x" + context.Height +
                    "\nSaved camera size: " + F(context.Size) + "\nFocus Y: " + F(context.FocusY) +
                    "\nFrames: " + shots.Length + "\nScene was dirty: " + context.WasDirty +
                    "\nNo HUD/Play Mode, single-sample PNG. Runtime-only effects/instancing may differ.\n");
                File.WriteAllText(Path.Combine(root, "latest.txt"), folder + "\n");
                finished = true;
            }
            finally
            {
                RenderTexture.active = previousTarget;
                if (readback) Object.DestroyImmediate(readback);
                if (target) { target.Release(); Object.DestroyImmediate(target); }
                if (cameraObject) Object.DestroyImmediate(cameraObject);
                // Never clear a dirty flag: it could represent someone else's edits.
                if (context.Scene.IsValid() && context.Scene.isDirty != context.WasDirty)
                    Debug.LogWarning("ART_CAPTURE01: scene dirty state changed during capture; inspect it. Nothing was saved or reverted.");
                if (!finished) Debug.LogWarning("ART_CAPTURE01: capture did not complete; partial files may remain at " + folder);
            }
            timer.Stop();
            Debug.Log($"ART_CAPTURE01: {shots.Length} PNG(s), {timer.ElapsedMilliseconds} ms total, {folder}");
            return folder;
        }
    }
}
