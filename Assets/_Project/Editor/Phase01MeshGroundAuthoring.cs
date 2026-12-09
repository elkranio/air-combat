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
    // M01-TERRAIN01. Editor-only, deterministic visual mesh bake. No runtime
    // generation, terrain replacement, collider cooking or mission map changes.
    public static class Phase01MeshGroundAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity";
        private const string AssetPath = "Assets/_Project/Art/Environment/Mission01_FirstSortie/Phase01GroundChunks.asset";
        private const string RootName = "Mission01 / Phase01 mesh ground";
        private const string PalettePath = "Assets/_Project/Art/Phase01VisualLock/Materials/";
        private static readonly string[] PaletteNames =
        {
            "006_Meadow__VISUAL03_.mat",
            "007_MeadowLight__VISUAL03_.mat",
            "008_MeadowDeep__VISUAL03_.mat"
        };
        private static readonly string[] DecorNames =
        {
            "Mission01 / ENV01 shallow relief",
            "Mission01 / ENV02 desert vegetation",
            "Mission01 / ENV03 desert stones"
        };

        [MenuItem("Air Combat/Polish/M01 Terrain 01 - Bake mesh ground")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("M01-TERRAIN01 requires a compiled editor in Edit Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save or resolve dirty scenes before M01-TERRAIN01; nothing changed.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || SceneManager.sceneCount != 1)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (scene.GetRootGameObjects().Any(x => x.name == RootName) ||
                AssetDatabase.LoadMainAssetAtPath(AssetPath) != null || System.IO.File.Exists(AssetPath))
                throw new InvalidOperationException("M01-TERRAIN01 is already installed or output assets exist. Do not overwrite GUIDs.");

            var core = UniqueRoot(scene, "Mission01 / Faceted surface");
            var surround = UniqueRoot(scene, "Mission01 / Boundary surround (visual only)");
            var coreRenderer = RequireFlatVisual(core);
            var surroundRenderer = RequireFlatVisual(surround);
            if (!coreRenderer.enabled || !surroundRenderer.enabled || !core.activeInHierarchy || !surround.activeInHierarchy)
                throw new InvalidOperationException("Expected the two active original surface renderers.");
            var bounds = surroundRenderer.bounds;
            var coreBounds = coreRenderer.bounds;
            if (Mathf.Abs(bounds.center.y - coreBounds.center.y) > .001f ||
                bounds.min.x > coreBounds.min.x || bounds.max.x < coreBounds.max.x ||
                bounds.min.z > coreBounds.min.z || bounds.max.z < coreBounds.max.z)
                throw new InvalidOperationException("Surface bounds differ from the flat M01 baseline; inspect before baking.");
            // Avoid hiding physical or scripted gameplay objects under legacy decor.
            var decor = DecorNames.Select(name => UniqueRoot(scene, name)).ToArray();
            foreach (var go in decor)
                if (go.GetComponentsInChildren<Collider>(true).Length != 0 ||
                    go.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)
                    throw new InvalidOperationException("Unexpected collider or script under " + go.name + "; nothing changed.");
            var palette = PaletteNames.Select(name => AssetDatabase.LoadAssetAtPath<Material>(PalettePath + name)).ToArray();
            if (palette.Any(x => x == null)) throw new InvalidOperationException("Approved meadow materials missing.");

            var previousActive = decor.Select(go => go.activeSelf).ToArray();
            GameObject root = null;
            var created = new List<Mesh>();
            bool assetCreated = false;
            try
            {
                root = new GameObject(RootName);
                var settings = new MeshGroundBake.Settings(new Vector2(bounds.min.x, bounds.min.z),
                    new Vector2(bounds.max.x, bounds.max.z), bounds.center.y, 16f, 25, 1731);
                int triangleCount = 0, vertexCount = 0;
                foreach (var chunk in MeshGroundBake.Build(settings))
                {
                    var mesh = chunk.Mesh;
                    created.Add(mesh);
                    if (!assetCreated)
                    {
                        AssetDatabase.CreateAsset(mesh, AssetPath);
                        assetCreated = true;
                    }
                    else AssetDatabase.AddObjectToAsset(mesh, AssetPath);
                    var go = new GameObject(mesh.name);
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = chunk.Origin;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = palette;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = true;
                    triangleCount += chunk.TriangleCount;
                    vertexCount += mesh.vertexCount;
                }
                AssetDatabase.SaveAssets();
                // Keep old mesh objects, Terrain, collision/height data and serialized
                // references intact. Only retire their visual rendering.
                coreRenderer.enabled = false;
                surroundRenderer.enabled = false;
                foreach (var go in decor) go.SetActive(false);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Failed to save M01.");
                Debug.Log($"M01-TERRAIN01: {created.Count} chunks, {triangleCount:N0} triangles, " +
                    $"{vertexCount:N0} vertices total; {palette.Length} shared meadow materials; " +
                    "no new colliders or runtime scripts. Original geometry retained. Review in flight.", root);
            }
            catch
            {
                coreRenderer.enabled = true;
                surroundRenderer.enabled = true;
                for (int i = 0; i < decor.Length; i++) decor[i].SetActive(previousActive[i]);
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                if (assetCreated) AssetDatabase.DeleteAsset(AssetPath);
                foreach (var mesh in created)
                    if (mesh != null && !EditorUtility.IsPersistent(mesh)) UnityEngine.Object.DestroyImmediate(mesh);
                EditorSceneManager.MarkSceneDirty(scene);
                throw;
            }
        }

        private static GameObject UniqueRoot(Scene scene, string name)
        {
            var roots = scene.GetRootGameObjects().Where(x => x.name == name).ToArray();
            if (roots.Length != 1) throw new InvalidOperationException("Expected exactly one scene root: " + name);
            return roots[0];
        }

        private static MeshRenderer RequireFlatVisual(GameObject root)
        {
            var renderer = root.GetComponent<MeshRenderer>();
            var filter = root.GetComponent<MeshFilter>();
            if (renderer == null || filter == null || filter.sharedMesh == null ||
                renderer.bounds.size.y > .001f || root.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("Expected flat, visual-only ground: " + root.name);
            return renderer;
        }
    }

    // Reusable across missions: settings and world-coordinate color field are
    // independent of M01 scene names. Flat geometry is intentional in this pass.
    internal static class MeshGroundBake
    {
        internal readonly struct Settings
        {
            public readonly Vector2 Min, Max;
            public readonly float Height, CellSize;
            public readonly int CellsPerChunk, Seed;
            public Settings(Vector2 min, Vector2 max, float height, float cellSize, int cellsPerChunk, int seed)
            {
                Min = min; Max = max; Height = height; CellSize = cellSize;
                CellsPerChunk = cellsPerChunk; Seed = seed;
            }
        }

        internal readonly struct Chunk
        {
            public readonly Mesh Mesh;
            public readonly Vector3 Origin;
            public readonly int TriangleCount;
            public Chunk(Mesh mesh, Vector3 origin, int triangles)
            { Mesh = mesh; Origin = origin; TriangleCount = triangles; }
        }

        internal static IEnumerable<Chunk> Build(Settings s)
        {
            if (s.Max.x <= s.Min.x || s.Max.y <= s.Min.y || s.CellSize <= 0f || s.CellsPerChunk < 1 || s.CellsPerChunk > 120)
                throw new ArgumentException("Invalid ground bake settings.");
            int nx = Mathf.CeilToInt((s.Max.x - s.Min.x) / s.CellSize);
            int nz = Mathf.CeilToInt((s.Max.y - s.Min.y) / s.CellSize);
            float dx = (s.Max.x - s.Min.x) / nx, dz = (s.Max.y - s.Min.y) / nz;
            int cx = Mathf.CeilToInt(nx / (float)s.CellsPerChunk), cz = Mathf.CeilToInt(nz / (float)s.CellsPerChunk);
            for (int zc = 0; zc < cz; zc++)
            for (int xc = 0; xc < cx; xc++)
            {
                int x0 = xc * s.CellsPerChunk, z0 = zc * s.CellsPerChunk;
                int w = Mathf.Min(s.CellsPerChunk, nx - x0), h = Mathf.Min(s.CellsPerChunk, nz - z0);
                int stride = w + 1;
                var origin = new Vector3(s.Min.x + x0 * dx, s.Height, s.Min.y + z0 * dz);
                var vertices = new Vector3[stride * (h + 1)];
                var normals = new Vector3[vertices.Length];
                var uv = new Vector2[vertices.Length];
                for (int z = 0; z <= h; z++)
                for (int x = 0; x <= w; x++)
                {
                    int gx = x0 + x, gz = z0 + z, index = z * stride + x;
                    float wx = gx == nx ? s.Max.x : s.Min.x + gx * dx;
                    float wz = gz == nz ? s.Max.y : s.Min.y + gz * dz;
                    // The same global grid vertex is generated on both chunk borders.
                    // Outer boundary remains straight; jitter is bounded to prevent folds.
                    if (gx > 0 && gx < nx) wx += (Hash01(gx, gz, s.Seed) - .5f) * dx * .54f;
                    if (gz > 0 && gz < nz) wz += (Hash01(gx, gz, s.Seed + 97) - .5f) * dz * .54f;
                    vertices[index] = new Vector3(wx - origin.x, 0f, wz - origin.z);
                    normals[index] = Vector3.up;
                    uv[index] = new Vector2(wx, wz) * .0625f;
                }
                var indices = new[] { new List<int>(w * h * 6), new List<int>(), new List<int>() };
                for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int a = z * stride + x, b = a + 1, c = a + stride, d = c + 1;
                    if (Hash01(x0 + x, z0 + z, s.Seed + 193) < .5f)
                    {
                        AddFace(a, c, d); AddFace(a, d, b);
                    }
                    else
                    {
                        AddFace(a, c, b); AddFace(b, c, d);
                    }
                }
                var mesh = new Mesh { name = $"Meadow_{xc:D2}_{zc:D2}", indexFormat = IndexFormat.UInt16 };
                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.uv = uv;
                mesh.subMeshCount = indices.Length;
                for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i, false);
                mesh.RecalculateBounds();
                yield return new Chunk(mesh, origin, w * h * 2);

                void AddFace(int a, int b, int c)
                {
                    Vector3 p = (vertices[a] + vertices[b] + vertices[c]) / 3f + origin;
                    // Correlated patches, not an independent random color per triangle.
                    // Sample absolute coordinates so there is no chunk-sized pattern.
                    float x = p.x + s.Seed * 1.37f, z = p.z + s.Seed * .91f;
                    float broad = Mathf.PerlinNoise(x / 113f, z / 113f);
                    float detail = Mathf.PerlinNoise((x + 579f) / 37f, (z + 293f) / 37f);
                    float field = .68f * broad + .32f * detail;
                    int color = field > .565f ? 1 : field < .435f ? 2 : 0;
                    indices[color].Add(a); indices[color].Add(b); indices[color].Add(c);
                }
            }
        }

        private static float Hash01(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)z * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0x00ffffffu) / 16777216f;
            }
        }
    }
}
