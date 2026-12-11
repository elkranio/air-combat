using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M01RidgeApex03Authoring
    {
        const string Project = "Assets/_Project/";
        const string ScenePath = Project + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Art = Project + "Art/Environment/M01RidgeApex03";
        const string Export = "Resources/Blender/M01_RIDGE_APEX03/";
        const string Name = "M01 / RIDGE_APEX03";
        const string Menu = "Air Combat/Authoring/Missions/M01 RIDGE_APEX03/";
        const float FlightHeight = 78f;
        const int Solids = 14;
        static readonly string[] Names = { "A_AlpineCrown", "B_BrokenMassif", "C_OrganicAlpine" };
        static readonly string[] Titles = { "A Alpine Crown", "B Broken Massif", "C Organic Alpine" };

        [Serializable] sealed class Face { public int a, b, c, slot, label; }
        [Serializable] sealed class ExportMesh
        {
            public int version;
            public Vector3[] vertices;
            public Face[] faces;
            public Vector2[] cornerUV;
            public int[] rim;
        }

        sealed class Context
        {
            public Scene Scene;
            public GameObject Ridge, Previous, Study;
            public TacticalMapView View;
            public M01ChunkLayoutCorrect02Review Review;
            public MissionGroundSurface Ground;
            public Camera Camera;
            public Transform Player;
            public Rect Bounds;
            public Material[] Atlas;
            public string MapPath, Guid;
        }

        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("RIDGE_APEX03: " + detail);
        }

        static IEnumerable<T> Active<T>(Scene scene) where T : Behaviour =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>())
                .Where(component => component && component.enabled && component.gameObject.activeInHierarchy);

        static Context Open()
        {
            var scene = SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                !EditorApplication.isUpdating, "finish Play Mode and asset imports first");
            Require(SceneManager.sceneCount == 1 && scene.path == ScenePath && scene.isLoaded && !scene.isDirty,
                "open the saved M01MountainAuthoringSandbox by itself");
            var roots = scene.GetRootGameObjects();
            var ridge = roots.Single(root => root.name == "M01 / RIDGE_LAYOUT_CORRECT02");
            var previous = roots.Single(root => root.name == "M01 / RIDGE_APEX02A");
            var mass01 = roots.Single(root => root.name == "M01 / RIDGE_APEX_MASS01");
            var study = roots.SingleOrDefault(root => root.name == Name);
            var priorMesh = previous.GetComponent<MeshFilter>().sharedMesh;
            Require(priorMesh && (AssetDatabase.GetAssetPath(priorMesh) == Project + "Art/Environment/M01RidgeApex02A/Apex02A.asset" || AssetDatabase.GetAssetPath(priorMesh) == Project + "Art/Environment/M01RidgeApex02B/Apex02B.asset") &&
                previous.activeSelf != (study && study.activeSelf) && !mass01.activeSelf &&
                !ridge.transform.Find("Layout_10").gameObject.activeSelf &&
                !ridge.transform.Find("Layout_11").gameObject.activeSelf &&
                Active<RadarTerrainObstacle>(scene).Count() == Solids, "unexpected or incomplete crown selection");
            var view = Active<TacticalMapView>(scene).Single();
            var map = view.GeographyData;
            string guid = AssetDatabase.AssetPathToGUID(ScenePath);
            string mapPath = Project + "Generated/MissionMaps/" + scene.name + "_" + guid.Substring(0, 8) + ".asset";
            Require(map && AssetDatabase.GetAssetPath(map) == mapPath && map.SourceSceneGuid == guid &&
                map.HasBakedTerrainSection && map.ObstacleCount == Solids && map.SectionAltitude == FlightHeight,
                "missing current sandbox map");
            var atlas = "ABC".Select(letter =>
                AssetDatabase.LoadAssetAtPath<Material>(Project + "Art/Environment/M01MountainChunk02E/Faces_" + letter + ".mat")).ToArray();
            Require(atlas.All(material => material), "approved face atlas is missing");
            var player = new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            var ground = Active<MissionGroundSurface>(scene).Single();
            var camera = Active<ArcadeCameraFollow>(scene).Single().GetComponent<Camera>();
            Require(player && ground.Data && ground.Data.IsValid && camera && camera.orthographic,
                "missing player, F ground or flight camera");
            return new Context
            {
                Scene = scene, Ridge = ridge, Previous = previous, Study = study, View = view, Player = player,
                Review = ridge.GetComponent<M01ChunkLayoutCorrect02Review>(), Camera = camera, Ground = ground,
                Bounds = Active<Mission01LaunchSequence>(scene).Single().OperationBounds, Atlas = atlas,
                MapPath = mapPath, Guid = guid
            };
        }

        static string MeshPath(int index) => Art + "/" + Names[index] + ".asset";
        static int SelectionIndex(Context context) => context.Study && context.Study.activeSelf
            ? Array.IndexOf(Names, context.Study.GetComponent<MeshFilter>().sharedMesh.name) : -1;

        static void VerifyGroundEdge(Context context, Vector3 a, Vector3 b)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) / 3f);
            for (int i = 0; i <= steps; i++)
            {
                var point = Vector3.Lerp(a, b, (float)i / Mathf.Max(1, steps));
                Require(context.Ground.Data.TrySample(point, out float height, out _, out _) && height > point.y + 2f,
                    "an exposed apron near " + point);
            }
        }

        static Mesh Build(Context context, int index)
        {
            var data = JsonUtility.FromJson<ExportMesh>(File.ReadAllText(Export + Names[index] + "_mesh.json"));
            Require(data != null && data.version == 1 && data.faces.Length * 3 == data.cornerUV.Length &&
                data.rim.Length >= 3, "invalid Blender export");
            for (int i = 0; i < data.rim.Length; i++)
                VerifyGroundEdge(context, data.vertices[data.rim[i]], data.vertices[data.rim[(i + 1) % data.rim.Length]]);
            var points = new Vector3[data.cornerUV.Length];
            for (int i = 0; i < data.faces.Length; i++)
            {
                var face = data.faces[i];
                Require(face.slot == 0 && face.label >= 0 && face.label <= 2, "wrong atlas assignment");
                points[i * 3] = data.vertices[face.a];
                points[i * 3 + 1] = data.vertices[face.b];
                points[i * 3 + 2] = data.vertices[face.c];
                float minX = face.label % 2 * .5f;
                float minY = face.label == 2 ? 0f : .5f;
                for (int j = 0; j < 3; j++)
                {
                    var uv = data.cornerUV[i * 3 + j];
                    Require(uv.x > minX && uv.x < minX + .5f && uv.y > minY && uv.y < minY + .5f,
                        "atlas UV outside face quadrant");
                }
            }
            var mesh = new Mesh { name = Names[index], vertices = points, uv = data.cornerUV };
            mesh.triangles = Enumerable.Range(0, points.Length).ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static (Vector2[] edges, Vector2[] fill) Section(Context context)
        {
            Require(TerrainSectionUnion.TryBakeForAuthoring(context.Scene, FlightHeight, out var edges, out var fill,
                out int count) && count == Solids && edges.Length > 0 && fill.Length > 0, "could not bake 14 solids at Y78");
            return (edges, fill);
        }

        static void Configure(Context context, int index)
        {
            bool installed = index >= 0;
            if (installed)
                context.Study.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(index));
            context.Previous.SetActive(!installed);
            context.Study.SetActive(installed);
            var active = installed ? context.Study : context.Previous;
            var renderers = context.Ridge.GetComponentsInChildren<MeshRenderer>().Append(active.GetComponent<MeshRenderer>());
            context.Review.Configure(renderers.ToArray(), context.Atlas);
            string label = installed ? Name + " " + Titles[index] :
                "M01 / RIDGE_" + active.GetComponent<MeshFilter>().sharedMesh.name.Substring(0, 7).ToUpperInvariant();
            context.Review.SetLayoutLabel(label + " (14 solids)");
        }

        // Test a positive-width overlap at each retained leg, using the individual top surfaces.
        static bool Covers(MeshFilter filter, float x, float z)
        {
            var vertices = filter.sharedMesh.vertices.Select(filter.transform.TransformPoint).ToArray();
            var triangles = filter.sharedMesh.triangles;
            var p = new Vector2(x, z);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i + 1]];
                var c = vertices[triangles[i + 2]];
                var u = new Vector2(b.x - a.x, b.z - a.z);
                var v = new Vector2(c.x - a.x, c.z - a.z);
                var w = p - new Vector2(a.x, a.z);
                float det = u.x * v.y - u.y * v.x;
                if (det >= -.001f) continue;
                float s = (w.x * v.y - w.y * v.x) / det;
                float t = (u.x * w.y - u.y * w.x) / det;
                if (s >= 0f && t >= 0f && s + t <= 1f && a.y + s * (b.y - a.y) + t * (c.y - a.y) > FlightHeight + 1f)
                    return true;
            }
            return false;
        }

        static void VerifyVariant(Context context, int index)
        {
            var filter = context.Study.GetComponent<MeshFilter>();
            new Wall02MeshSculpt(filter, filter.transform).Validate(Names[index]);
            foreach (var leg in new[] { (name: "Layout_09", x: 475f, z: 836f), (name: "Layout_12", x: 796f, z: 904f) })
            {
                var retained = context.Ridge.transform.Find(leg.name).GetComponent<MeshFilter>();
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        float x = leg.x + dx * 6f, z = leg.z + dz * 6f;
                        Require(Covers(filter, x, z) && Covers(retained, x, z), "Y78 attachment gap at " + leg.name + " " + x + "," + z);
                    }
            }
            var camera = context.Camera;
            float down = -camera.transform.forward.y;
            float relativeHeight = camera.transform.position.y - context.Player.position.y;
            Require(down > .5f, "unexpected camera pitch");
            float depth = (relativeHeight - filter.sharedMesh.bounds.max.y + FlightHeight -
                camera.orthographicSize * camera.transform.up.y) / down;
            Require(depth > camera.nearClipPlane + 5f, "crest risks clipping");
            Debug.Log($"RIDGE_APEX03 {Titles[index]}: two 12×12 attachment grids at Y78; nearest crest depth ≥{depth:F1}; {filter.sharedMesh.vertexCount / 3} facets.");
        }

        static bool SameVectors(SerializedProperty saved, Vector2[] live)
        {
            if (saved.arraySize != live.Length) return false;
            for (int i = 0; i < live.Length; i++)
                if (!saved.GetArrayElementAtIndex(i).vector2Value.Equals(live[i])) return false;
            return true;
        }

        static void SaveAndBake(Context context, (Vector2[] edges, Vector2[] fill) section)
        {
            EditorSceneManager.MarkSceneDirty(context.Scene);
            Require(EditorSceneManager.SaveScene(context.Scene), "sandbox save failed");
            MissionAutoMap.Refresh(context.View, true);
            var map = context.View.GeographyData;
            var serialized = new SerializedObject(map);
            Require(!context.Scene.isDirty && AssetDatabase.GetAssetPath(map) == context.MapPath &&
                map.SourceSceneGuid == context.Guid && map.ObstacleCount == Solids && map.SectionAltitude == FlightHeight &&
                map.HasBakedTerrainSection && SameVectors(serialized.FindProperty("terrainEdges"), section.edges) &&
                SameVectors(serialized.FindProperty("terrainFill"), section.fill), "saved map differs from active terrain");
            Debug.Log($"RIDGE_APEX03: sandbox map and live bake match ({map.SectionTriangleCount} section triangles).");
        }

        static void Change(Context context, Action action)
        {
            var scene = File.ReadAllBytes(ScenePath);
            var map = File.ReadAllBytes(context.MapPath);
            var directory = "Library/TridentElite/RidgeApex03/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(Path.Combine(directory, "Original.unity"), scene);
            File.WriteAllBytes(Path.Combine(directory, "OriginalMap.asset"), map);
            try { action(); }
            catch
            {
                File.WriteAllBytes(ScenePath, scene);
                File.WriteAllBytes(context.MapPath, map);
                AssetDatabase.ImportAsset(context.MapPath, ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                throw;
            }
        }

        [MenuItem(Menu + "Install review meshes")]
        public static void Install()
        {
            var context = Open();
            Require(!context.Study && !AssetDatabase.IsValidFolder(Art), "APEX03 is already installed");
            var before = Section(context);
            var created = new List<Mesh>();
            bool folder = false;
            try
            {
                Change(context, () =>
                {
                    foreach (int i in Enumerable.Range(0, Names.Length)) created.Add(Build(context, i));
                    folder = !string.IsNullOrEmpty(AssetDatabase.CreateFolder(Project + "Art/Environment", "M01RidgeApex03"));
                    Require(folder, "could not create native mesh folder");
                    for (int i = 0; i < created.Count; i++)
                    {
                        AssetDatabase.CreateAsset(created[i], MeshPath(i));
                        AssetDatabase.SaveAssetIfDirty(created[i]);
                    }

                    context.Study = new GameObject(Name);
                    context.Study.SetActive(false);
                    context.Study.AddComponent<MeshFilter>();
                    context.Study.AddComponent<MeshRenderer>().sharedMaterial = context.Atlas[2];
                    context.Study.AddComponent<RadarTerrainObstacle>();
                    (Vector2[] edges, Vector2[] fill) after = default;
                    for (int i = Names.Length - 1; i >= 0; i--)
                    {
                        Configure(context, i);
                        VerifyVariant(context, i);
                        after = Section(context);
                        M01RidgeApex02Authoring.ValidateApex03Routes(context.Scene, context.View, context.Player,
                            context.Bounds, before.fill, after.fill);
                    }
                    SaveAndBake(context, after);
                    Selection.activeGameObject = context.Study;
                });
            }
            catch
            {
                foreach (var mesh in created)
                    if (mesh && !AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh);
                if (folder) AssetDatabase.DeleteAsset(Art);
                throw;
            }
        }

        [MenuItem(Menu + "A Alpine Crown", false, 20)] public static void SelectA() => Select(0);
        [MenuItem(Menu + "B Broken Massif", false, 21)] public static void SelectB() => Select(1);
        [MenuItem(Menu + "C Organic Alpine", false, 22)] public static void SelectC() => Select(2);
        [MenuItem(Menu + "Restore previous APEX02", false, 34)] public static void RestorePrevious() => Select(-1);

        static void Select(int index)
        {
            var context = Open();
            Require(context.Study, "install the review meshes first");
            if (index >= 0) Require(AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(index)), "variant mesh is missing");
            var before = Section(context);
            Change(context, () =>
            {
                Configure(context, index);
                if (index >= 0) VerifyVariant(context, index);
                var after = Section(context);
                M01RidgeApex02Authoring.ValidateApex03Routes(context.Scene, context.View, context.Player,
                    context.Bounds, before.fill, after.fill);
                SaveAndBake(context, after);
                Selection.activeGameObject = index >= 0 ? context.Study : context.Previous;
            });
        }

        public static string[] CaptureReview()
        {
            Require(SelectionIndex(Open()) >= 0, "show an APEX03 variant before capturing");
            return new[]
            {
                ArtCapture.CaptureFit(Name),
                ArtCapture.CaptureTop(Name),
                ArtCapture.CapturePoint(646, 1212, 1, 1600, 900, 175),
                ArtCapture.CapturePoint(520, 1002, 1, 1600, 900, 130),
                ArtCapture.CapturePoint(764, 1010, 1, 1600, 900, 140),
                ArtCapture.CapturePoint(643, 1068, .65f, 1600, 900, 150),
                ArtCapture.CapturePoint(474, 841, 1, 1600, 900, 103),
            };
        }

        [MenuItem(Menu + "Capture selected variant with ART_CAPTURE01", false, 36)]
        public static void CaptureSelected() => CaptureReview();
    }
}
