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
    public static partial class Phase01FrontierAuthoring
    {
        private const string Project = "Assets/_Project/";
        private const string Polish = Project + "Scenes/Polish/";
        private const string Locked = Polish + "Phase01_Airfield_Locked.unity";
        public const string FrontierScene = Polish + "Phase01_M01_FrontierAirbase_Review.unity";
        private const string Frontier = "FrontierAirbase";
        private const string FrontierPrefab = Project + "Prefabs/Environment/" + Frontier + "/" + Frontier + ".prefab";
        private const string Verdant = "Assets/Experiments/VerdantAirfieldArcade/Prefabs/";
        private const string FieldSites = Project + "Art/Environment/Mission01_FirstSortie/ENV04_FieldSites/";
        private const string TerrainRoot = "01  Terrain and woodland";
        private const float Deck = .20f;

        [MenuItem("Air Combat/Authoring/Phase 01/Build Frontier Airbase review")]
        public static void BuildFrontier()
        {
            BuildReview(FrontierScene, Frontier, builder => builder.Airbase());
        }

        private static void BuildReview(string path, string folder, Func<Author, GameObject> build)
        {
            var previousPath = RequireEditScene().path;
            if (previousPath == path)
                EditorSceneManager.OpenScene(Locked, OpenSceneMode.Single);

            var newScene = !AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if (newScene && !AssetDatabase.CopyAsset(Locked, path))
                throw new InvalidOperationException("Could not copy the approved review environment.");

            var scene = SceneManager.GetActiveScene();
            try
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var terrain = scene.GetRootGameObjects().Single(r => r.name == TerrainRoot);
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name.StartsWith("02  ", StringComparison.Ordinal) ||
                        root.name.StartsWith("03  ", StringComparison.Ordinal) ||
                        root.name.StartsWith("04  ", StringComparison.Ordinal) || root.name == folder)
                        Object.DestroyImmediate(root);

                var builder = new Author(folder, terrain.transform);
                var prefab = build(builder);
                var site = Place(prefab, null, Vector3.zero);
                site.transform.rotation = terrain.transform.rotation;
                PrefabUtility.RecordPrefabInstancePropertyModifications(site.transform);
                if (folder == Frontier) builder.FrontierLandscape();
                var camera = scene.GetRootGameObjects().Select(r => r.GetComponent<Camera>()).Single(c => c);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new InvalidOperationException("Could not save " + path);
                Selection.activeGameObject = site;
                Debug.Log($"Saved {scene.name} with {camera.orthographicSize:F0}-unit orthographic framing.", site);
            }
            catch
            {
                EditorSceneManager.OpenScene(previousPath == path ? Locked : previousPath, OpenSceneMode.Single);
                if (newScene) AssetDatabase.DeleteAsset(path);
                throw;
            }
        }

        private static Scene RequireEditScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Finish compilation and stop Play Mode before authoring.");
            var scene = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || scene.isDirty || string.IsNullOrEmpty(scene.path))
                throw new InvalidOperationException("Authoring requires one saved, unmodified scene.");
            return scene;
        }

        private static GameObject Group(string name, Transform parent, Vector3 localPosition = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        private static T Asset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("Missing asset " + path);
            return asset;
        }

        private static GameObject Place(GameObject prefab, Transform parent, Vector3 position, float yaw = 0f, float scale = 1f)
        {
            var go = parent ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)
                : (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale *= scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            return go;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path))))
                throw new InvalidOperationException("Could not create " + path);
        }

        private sealed partial class Author
        {
            private readonly string art;
            private readonly string prefabs;
            private readonly Transform terrain;
            private readonly Vector3[] groundVertices;
            private readonly int[] groundTriangles;
            private readonly Dictionary<int, Material> palette;

            private Material Pine => paint(1);
            private Material Cream => paint(43);
            private Material Shade => paint(44);
            private Material Roof => paint(45);
            private Material LightRoof => paint(46);
            private Material Dark => paint(47);
            private Material Glass => paint(48);
            private Material DeepGlass => paint(49);
            private Material Steel => paint(36);
            private Material Rubber => paint(31);
            private Material Concrete => paint(41);
            private Material LightConcrete => paint(42);
            private Material Asphalt => paint(37);
            private Material Resurface => paint(38);
            private Material Road => paint(39);
            private Material Shoulder => paint(40);
            private Material White => paint(32);
            private Material Amber => paint(33);
            private Material Red => paint(34);
            private Material Blue => paint(35);
            private Material Orange => paint(52);
            private Material Equipment => paint(53);

            private Material paint(int index) => palette[index];

            public Author(string folder, Transform terrain)
            {
                art = Project + "Art/Environment/" + folder;
                prefabs = Project + "Prefabs/Environment/" + folder;
                EnsureFolder(art);
                EnsureFolder(prefabs);
                this.terrain = terrain;
                if (terrain)
                {
                    var ground = terrain.Find("Meadow and faceted terrain").GetComponent<MeshFilter>().sharedMesh;
                    groundVertices = ground.vertices;
                    groundTriangles = ground.triangles;
                }
                palette = AssetDatabase.FindAssets("t:Material", new[] { Project + "Art/Phase01VisualLock/Materials" })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .ToDictionary(path => int.Parse(Path.GetFileName(path).Substring(0, 3)), Asset<Material>);
            }

            private float Ground(float x, float z)
            {
                var p = new Vector2(x, z);
                for (int i = 0; i < groundTriangles.Length; i += 3)
                {
                    var a = groundVertices[groundTriangles[i]];
                    var b = groundVertices[groundTriangles[i+1]] - a;
                    var c = groundVertices[groundTriangles[i+2]] - a;
                    var det = b.x * c.z - b.z * c.x;
                    if (Mathf.Abs(det) < .0001f) continue;
                    var u = ((p.x-a.x)*c.z - (p.y-a.z)*c.x) / det;
                    var v = (b.x*(p.y-a.z) - b.z*(p.x-a.x)) / det;
                    if (u >= -.00001f && v >= -.00001f && u+v <= 1.00001f) return a.y + u*b.y + v*c.y;
                }
                throw new ArgumentOutOfRangeException(nameof(x), $"Point ({x}, {z}) is outside the review terrain.");
            }

            private GameObject SavePrefab(string name, Action<Transform> build)
            {
                var root = Group(name, null);
                try
                {
                    build(root.transform);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabs + "/" + name + ".prefab");
                    if (!prefab) throw new InvalidOperationException("Could not save prefab " + name);
                    return prefab;
                }
                finally { Object.DestroyImmediate(root); }
            }

            private Mesh PersistMesh(string key, Mesh mesh)
            {
                var path = art + "/" + key + ".asset";
                mesh.name = key;
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!existing)
                {
                    AssetDatabase.CreateAsset(mesh, path);
                    return mesh;
                }
                existing.Clear();
                existing.indexFormat = mesh.indexFormat;
                existing.vertices = mesh.vertices;
                existing.normals = mesh.normals;
                existing.tangents = mesh.tangents;
                existing.uv = mesh.uv;
                existing.colors32 = mesh.colors32;
                existing.subMeshCount = mesh.subMeshCount;
                for (var slot = 0; slot < mesh.subMeshCount; slot++)
                    existing.SetTriangles(mesh.GetTriangles(slot), slot, false);
                existing.bounds = mesh.bounds;
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }

            private MeshRenderer Model(string key, string name, Transform parent, Phase01SceneryMesh geometry,
                Vector3 position = default)
            {
                var (mesh, materials) = geometry.Build(key);
                return Render(name, parent, PersistMesh(key, mesh), materials, position);
            }

            private static MeshRenderer Render(string name, Transform parent, Mesh mesh, Material[] materials,
                Vector3 position = default)
            {
                var item = Group(name, parent, position);
                item.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = item.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                return renderer;
            }

            private GameObject Existing(string path, Transform parent, float x, float y, float z, float yaw = 0, float scale = 1)
                => Place(Asset<GameObject>(path + ".prefab"), parent, new Vector3(x,y,z), yaw, scale);

            private static GameObject On(GameObject prefab, Transform parent, float x, float z, float yaw = 0, float y = Deck)
                => Place(prefab, parent, new Vector3(x,y,z), yaw);
        }
    }
}
