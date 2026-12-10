using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = System.Random;

namespace AirCombat
{
    public static class Rock04MountainWallAuthoring
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandboxes/ROCK04 Mountain Wall Review.unity";
        private const string Output = "Assets/_Project/Art/Environment/Rock04MountainWalls/";
        private const string SharedArt = "Assets/_Project/ArtLab/Generated/";
        private static readonly Vector3[] Locations =
        {
            new(-465, 0, -235), new(0, 0, -235), new(465, 0, -235),
            new(-465, 0, 294), new(0, 0, 294), new(510, 0, 310)
        };

        [MenuItem("Air Combat/Authoring/Rocks/ROCK04 - Open or install mountain wall review")]
        public static void Install()
        {
            RequireEditMode();
            var open = SceneManager.GetSceneByPath(ScenePath);
            if (SceneManager.sceneCount == 1 && open.isLoaded) return;
            RequireSavedScenes();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                return;
            }

            var rigPrefab = Require<GameObject>("Assets/_Project/Prefabs/Camera/ArcadeCameraRig.prefab");
            var lynxPrefab = Require<GameObject>("Assets/_Project/Prefabs/Aircraft/PF02_Lynx.prefab");
            var crown = Require<Mesh>(SharedArt + "TreeCrown.asset");
            var bark = Require<Material>(SharedArt + "Bark.mat");
            var leaves = new[]
            {
                Require<Material>(SharedArt + "Foliage_0.mat"), Require<Material>(SharedArt + "Foliage_1.mat"),
                Require<Material>(SharedArt + "Foliage_2.mat")
            };
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("The production URP Lit shader is unavailable.");

            // Validate every shell before writing or opening anything.
            var shapes = Rock04MountainShapes.All;
            var shellMeshes = Array.ConvertAll(shapes, Rock04MountainShapes.Build);
            var triangleCounts = Array.ConvertAll(shellMeshes, mesh => (mesh.triangles.Length / 3).ToString());
            var prior = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                EnsureFolder(Output.TrimEnd('/'));
                Material[] rock = StoneMaterials(shader);
                Material[] meadow =
                {
                    SaveMaterial("Meadow", shader, 0x62743f), SaveMaterial("Meadow - open grass", shader, 0x687a43),
                    SaveMaterial("Meadow - woodland floor", shader, 0x5b6d3e), SaveMaterial("Meadow - sparse grass", shader, 0x6d774a)
                };

                var wallPrefabs = new GameObject[shapes.Length];
                for (int i = 0; i < shapes.Length; i++)
                {
                    string modelPath = Output + shapes[i].Name;
                    Mesh mesh = SaveAsset(shellMeshes[i], modelPath + ".asset");
                    var source = Surface(shapes[i].Name, mesh, rock);
                    wallPrefabs[i] = PrefabUtility.SaveAsPrefabAsset(source, modelPath + ".prefab");
                    UnityEngine.Object.DestroyImmediate(source);
                }

                BuildLight();
                Mesh ground = SaveAsset(BuildMeadow(), Output + "Review meadow.asset");
                var soil = Surface("Rolling meadow", ground, meadow);
                soil.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                var sites = new Rock04MountainWallReview.Site[Locations.Length];
                for (int i = 0; i < shapes.Length; i++)
                {
                    var shape = shapes[i];
                    Transform root = Station(shape.Name, Locations[i]);
                    Place(wallPrefabs[i], root, Vector3.zero, 0f);
                    PopulateMeadow(root, crown, bark, leaves);
                    var lynx = Place(lynxPrefab, root, new Vector3(17, 78, -139), 3f);
                    lynx.name = "Lynx at cruise height";
                    sites[i] = new Rock04MountainWallReview.Site
                    {
                        title = shape.Name,
                        root = root,
                        lynx = lynx.transform,
                        subject = shape.Target,
                        span = shape.ReviewDistance
                    };
                }

                Transform canyon = Station("06 Canyon", Locations[5]);
                Place(wallPrefabs[1], canyon, new Vector3(-83, 0, 123), -3f);
                Place(wallPrefabs[4], canyon, new Vector3(157, 0, 133), 5f);
                Place(wallPrefabs[0], canyon, new Vector3(-160, 0, -120), 188f);
                Place(wallPrefabs[3], canyon, new Vector3(91, 0, -129), 171f);
                PopulateCanyon(canyon, crown, bark, leaves);
                var canyonLynx = Place(lynxPrefab, canyon, new Vector3(-107, 78, -8), 83f);
                canyonLynx.name = "Lynx at cruise height";
                sites[5] = new Rock04MountainWallReview.Site
                {
                    title = "06 Canyon",
                    root = canyon,
                    lynx = canyonLynx.transform,
                    subject = new Vector3(0, 43, 0),
                    span = 525f
                };

                var survey = new GameObject("Survey camera").AddComponent<Camera>();
                survey.fieldOfView = 49f;
                survey.nearClipPlane = 1f;
                survey.farClipPlane = 4200f;
                var rig = ((GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, scene)).GetComponent<CombatCameraRig>();
                rig.name = "Arcade camera";
                rig.gameObject.SetActive(false);

                var review = new GameObject("Mountain wall review").AddComponent<Rock04MountainWallReview>();
                review.Configure(survey, rig, sites, new Vector3(15, 23, 18));
                BakeFooting(scene, rock);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException("Could not save " + ScenePath);
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    var other = SceneManager.GetSceneAt(i);
                    if (other != scene && !other.isDirty) EditorSceneManager.CloseScene(other, true);
                }
                Debug.Log("ROCK04 saved. Shell triangles: " +
                    string.Join(", ", triangleCounts));
            }
            catch
            {
                EditorSceneManager.CloseScene(scene, true);
                if (prior.IsValid() && prior.isLoaded) SceneManager.SetActiveScene(prior);
                throw;
            }
        }

        // Re-bake models in place to keep review and prefab GUIDs stable.
        [MenuItem("Air Combat/Authoring/Rocks/ROCK04 - Bake wall meshes")]
        public static void BakeMeshes()
        {
            RequireEditMode();
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("Install the ROCK04 review first.");
            var shapes = Rock04MountainShapes.All;
            var meshes = Array.ConvertAll(shapes, Rock04MountainShapes.Build);
            for (int i = 0; i < shapes.Length; i++) SaveAsset(meshes[i], Output + shapes[i].Name + ".asset");
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Air Combat/Authoring/Rocks/ROCK04 - Bake meadow footing")]
        public static void BakeFooting()
        {
            RequireEditMode();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) throw new InvalidOperationException("Open the ROCK04 review before baking footing.");
            if (scene.isDirty) throw new InvalidOperationException("Save ROCK04's scene changes before baking footing.");
            BakeFooting(scene, new[]
            {
                Require<Material>(Output + "Stone.mat"),
                Require<Material>(Output + "Stone - sunward planes.mat"),
                Require<Material>(Output + "Stone - darker beds.mat"),
                Require<Material>(Output + "Stone - weathered apron.mat")
            });
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save ROCK04's footing.");
        }

        private static Material[] StoneMaterials(Shader shader) => new[]
        {
            SaveMaterial("Stone", shader, 0x656764), SaveMaterial("Stone - sunward planes", shader, 0x777a76),
            SaveMaterial("Stone - darker beds", shader, 0x565b5a), SaveMaterial("Stone - weathered apron", shader, 0x6a6b55)
        };

        private static void BakeFooting(Scene scene, Material[] rock)
        {
            foreach (var station in scene.GetRootGameObjects())
            {
                var vertices = new List<Vector3>();
                var faces = new[] { new List<int>(), new List<int>() };
                var random = new Random(5694);
                foreach (var shape in Rock04MountainShapes.All)
                {
                    var wall = station.transform.Find(shape.Name);
                    if (!wall) continue;
                    AddFooting(station.transform, wall, shape, vertices, faces, random);
                }
                if (vertices.Count == 0) continue;

                var mesh = new Mesh { name = station.name + " talus", subMeshCount = 2 };
                mesh.SetVertices(vertices);
                for (int i = 0; i < faces.Length; i++) mesh.SetTriangles(faces[i], i);
                mesh.RecalculateNormals();
                mesh = SaveAsset(mesh, Output + mesh.name + ".asset");
                var existing = station.transform.Find("Loose scree");
                if (existing)
                {
                    existing.GetComponent<MeshFilter>().sharedMesh = mesh;
                    continue;
                }
                var item = Surface("Loose scree", mesh, new[] { rock[3], rock[2] });
                SceneManager.MoveGameObjectToScene(item, scene);
                item.transform.SetParent(station.transform, false);
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void AddFooting(Transform station, Transform wall, Rock04MountainShapes.Shape shape,
            List<Vector3> vertices, List<int>[] faces, Random random)
        {
            foreach (var section in shape.Sections)
            for (int side = -1; side <= 1; side += 2)
            {
                float fan = side < 0 ? section.FrontFan : section.BackFan;
                if (fan < 13f) continue;
                float toe = side < 0 ? section.FrontToe : section.BackToe;
                for (int i = 0; i < 6; i++)
                {
                    float x = section.X + Range(random, -12f, 12f);
                    float runout = Mathf.Max(Range(random, -9f, 6f), 1f + i * 4.1f - fan * .44f);
                    var world = wall.TransformPoint(new Vector3(x, 0, toe + side * (.73f * fan + runout)));
                    world.y = GroundHeight(world.x, world.z) - .65f;
                    float size = Range(random, 1.4f, 5.2f) * (1f - i * .092f);
                    var center = station.InverseTransformPoint(world);
                    float angle = Range(random, 0f, 360f);
                    var rotation = Quaternion.Euler(0, angle, 0);
                    Vector3 a = Chip(-.85f, -.10f, -.55f), b = Chip(-.62f, -.12f, .56f);
                    Vector3 c = Chip(.76f, -.15f, .37f), d = Chip(1.05f, -.27f, -.21f);
                    Vector3 ridge = Chip(Range(random, -.48f, .22f), Range(random, .39f, .73f), -.13f);
                    Vector3 spur = Chip(.49f, .24f, .04f);
                    Face(a, b, ridge); Face(b, c, ridge); Face(c, d, spur);
                    Face(c, spur, ridge); Face(d, a, ridge); Face(d, ridge, spur);

                    Vector3 Chip(float dx, float dy, float dz) => center + rotation * new Vector3(dx, dy, dz) * size;
                    void Face(Vector3 p, Vector3 q, Vector3 r)
                    {
                        var material = faces[random.Next(5) == 0 ? 1 : 0];
                        material.Add(vertices.Count);
                        material.Add(vertices.Count + 1);
                        material.Add(vertices.Count + 2);
                        vertices.Add(p);
                        vertices.Add(q);
                        vertices.Add(r);
                    }
                }
            }
        }

        private static void RequireEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("ROCK04 authoring requires compiled Edit Mode.");
        }

        private static void RequireSavedScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path))
                    throw new InvalidOperationException("Save or close the current scene before opening the ROCK04 review.");
            }
        }

        private static T Require<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing dependency: " + path);

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        private static T SaveAsset<T>(T value, string path) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(value, existing);
                UnityEngine.Object.DestroyImmediate(value);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(value, path);
            return value;
        }

        private static Transform Station(string title, Vector3 position)
        {
            var root = new GameObject(title).transform;
            root.position = position;
            return root;
        }

        private static GameObject Place(GameObject prefab, Transform root, Vector3 position, float angle)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            item.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, angle, 0));
            return item;
        }

        private static GameObject Surface(string title, Mesh mesh, Material[] materials)
        {
            var item = new GameObject(title);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return item;
        }

        private static Color Swatch(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Material SaveMaterial(string name, Shader shader, int rgb)
        {
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", Swatch(rgb));
            material.SetFloat("_Smoothness", .07f);
            return SaveAsset(material, Output + name + ".mat");
        }

        private static void BuildLight()
        {
            var light = new GameObject("Common afternoon daylight").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(43f, -32f, 0f);
            light.color = Swatch(0xfff0e2);
            light.intensity = 1.37f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .82f;
            light.shadowBias = .06f;
            light.shadowNormalBias = .34f;
            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "Review sky" };
            sky.SetFloat("_SunDisk", 0);
            sky.SetFloat("_AtmosphereThickness", .95f);
            sky.SetFloat("_Exposure", 1.06f);
            sky.SetColor("_SkyTint", Swatch(0xa6b6cc));
            sky.SetColor("_GroundColor", Swatch(0x87939d));
            RenderSettings.skybox = SaveAsset(sky, Output + "Review sky.mat");
            RenderSettings.sun = light;
            AddSkyBounce();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Swatch(0x9daebf);
            RenderSettings.ambientEquatorColor = Swatch(0x687889);
            RenderSettings.ambientGroundColor = Swatch(0x475043);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Swatch(0xb4c9d5);
            RenderSettings.fogStartDistance = 1490f;
            RenderSettings.fogEndDistance = 3350f;
        }

        private static void AddSkyBounce()
        {
            var fill = new GameObject("Rock04 sky bounce").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(33f, 151f, 0f);
            fill.color = Swatch(0xc8d7e8);
            fill.intensity = .32f;
            fill.shadows = LightShadows.None;
        }

        private static float GroundHeight(float x, float z)
        {
            float height = 1.25f * Mathf.Sin(x * .027f + z * .011f) + 1.4f * Mathf.Cos(z * .024f - x * .014f);
            for (int i = 0; i < 5; i++)
            {
                float dx = x - Locations[i].x, dz = z - Locations[i].z;
                height += Mound(dx + 59, dz + 42, 91, 56, 13);
                height += Mound(dx - 55, dz - 40, 109, 65, 16);
                height += Mound(dx - 104, dz + 58, 65, 49, 5);
            }
            return height;
        }

        private static float Mound(float x, float z, float width, float depth, float height)
        {
            float q = x * x / (width * width) + z * z / (depth * depth);
            float taper = Mathf.Max(0f, 1f - q);
            return taper * taper * height;
        }

        private static Mesh BuildMeadow()
        {
            const int columns = 89, rows = 77;
            var random = new Random(4104);
            var vertices = new Vector3[columns * rows];
            var triangles = new List<int>[4];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = new List<int>();
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                float x = 30f * (col - columns / 2) + Range(random, -9, 9);
                float z = 30f * (row - rows / 2) + Range(random, -9, 9);
                vertices[row * columns + col] = new Vector3(x, GroundHeight(x, z), z);
            }
            for (int row = 0; row < rows - 1; row++)
            for (int col = 0; col < columns - 1; col++)
            {
                int a = row * columns + col, c = a + columns;
                if (random.Next(2) == 0) { Face(a, c, a + 1); Face(c, c + 1, a + 1); }
                else { Face(a, c, c + 1); Face(a, c + 1, a + 1); }
            }

            var mesh = new Mesh { name = "Review meadow", subMeshCount = 4, vertices = vertices };
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            return mesh;

            void Face(int a, int b, int c)
            {
                var center = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                float field = Mathf.PerlinNoise(center.x * .008f + 32, center.z * .009f + 23);
                int slot = field > .63f ? 1 : field < .34f ? 2 : center.y > 4f && field > .54f ? 3 : 0;
                triangles[slot].Add(a);
                triangles[slot].Add(b);
                triangles[slot].Add(c);
            }
        }

        private static void PopulateMeadow(Transform parent, Mesh crown, Material bark, Material[] leaves)
        {
            var random = new Random(1804);
            Grove(parent, new Vector2(-89, -88), new Vector2(59, 23), 12, crown, bark, leaves, random);
            Grove(parent, new Vector2(88, -77), new Vector2(53, 26), 11, crown, bark, leaves, random);
            Grove(parent, new Vector2(-88, 85), new Vector2(50, 27), 10, crown, bark, leaves, random);
            Grove(parent, new Vector2(113, 69), new Vector2(34, 33), 8, crown, bark, leaves, random);
        }

        private static void PopulateCanyon(Transform parent, Mesh crown, Material bark, Material[] leaves)
        {
            var random = new Random(5804);
            Grove(parent, new Vector2(-98, 53), new Vector2(76, 19), 13, crown, bark, leaves, random);
            Grove(parent, new Vector2(98, 67), new Vector2(107, 23), 17, crown, bark, leaves, random);
            Grove(parent, new Vector2(30, -58), new Vector2(125, 19), 16, crown, bark, leaves, random);
            Grove(parent, new Vector2(-142, -56), new Vector2(57, 14), 9, crown, bark, leaves, random);
            Grove(parent, new Vector2(-199, 183), new Vector2(60, 42), 14, crown, bark, leaves, random);
            Grove(parent, new Vector2(151, -186), new Vector2(90, 51), 16, crown, bark, leaves, random);
        }

        private static void Grove(Transform parent, Vector2 center, Vector2 spread, int count,
            Mesh crown, Material bark, Material[] leaves, Random random)
        {
            var group = new GameObject("Meadow grove").transform;
            group.SetParent(parent, false);
            var planted = new List<Vector2>();
            for (int i = 0; i < count * 5 && planted.Count < count; i++)
            {
                var disk = new Vector2(Range(random, -1, 1), Range(random, -1, 1));
                if (disk.sqrMagnitude > 1f) continue;
                Vector2 pos = center + Vector2.Scale(disk, spread);
                if (planted.Exists(p => (p - pos).sqrMagnitude < 50f)) continue;
                planted.Add(pos);
                Vector3 world = parent.position + new Vector3(pos.x, 0, pos.y);
                world.y = GroundHeight(world.x, world.z) - .55f;
                float height = Range(random, 7f, 12.5f);
                var root = new GameObject("Tree").transform;
                root.SetParent(group, false);
                root.SetPositionAndRotation(world, Quaternion.Euler(0f, Range(random, 0, 360), 0f));

                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "Trunk";
                trunk.transform.SetParent(root, false);
                trunk.transform.localPosition = Vector3.up * (height * .22f);
                trunk.transform.localScale = new Vector3(height * .085f, height * .22f, height * .085f);
                trunk.GetComponent<MeshRenderer>().sharedMaterial = bark;
                UnityEngine.Object.DestroyImmediate(trunk.GetComponent<Collider>());

                var canopy = Surface("Crown", crown, new[] { leaves[random.Next(leaves.Length)] }).transform;
                canopy.SetParent(root, false);
                Bounds bounds = crown.bounds;
                Vector3 scale = new Vector3(.64f / bounds.size.x, .74f / bounds.size.y, .64f / bounds.size.z) * height;
                canopy.localScale = scale;
                canopy.localPosition = Vector3.up * (height * .63f) - Vector3.Scale(bounds.center, scale);
            }
        }

        private static float Range(Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
