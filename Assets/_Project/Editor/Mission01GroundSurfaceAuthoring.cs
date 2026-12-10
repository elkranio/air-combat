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
    public static class Mission01GroundSurfaceAuthoring
    {
        private const string Mission = "Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity";
        private const string Ground = "Geography Study 02 / Ground";
        private const string Asset = "Assets/_Project/Art/Environment/Mission01_FirstSortie/M01_F_GroundSurface.asset";

        [MenuItem("Air Combat/Authoring/Missions/M01 - Bake authoritative F surface (M01PROD02)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("M01PROD02: use saved Edit Mode after compilation/import.");
            Scene initial = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("M01PROD02: resolve unsaved edits; open one saved scene.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Mission))
                throw new InvalidOperationException("M01PROD02: existing M01 scene missing.");
            Scene scene = initial.path == Mission ? initial : EditorSceneManager.OpenScene(Mission, OpenSceneMode.Single);
            GameObject root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == Ground);
            if (!root || !root.activeInHierarchy)
                throw new InvalidOperationException("M01PROD02: install M01PROD01 first.");
            var owners = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MissionGroundSurface>(true)).ToArray();
            if (owners.Length != 0)
            {
                if (owners.Length == 1 && owners[0].gameObject == root && owners[0].enabled && owners[0].Data &&
                    owners[0].Data.IsValid && AssetDatabase.GetAssetPath(owners[0].Data) == Asset)
                { Debug.Log("M01PROD02 already installed; no asset/scene changes. Re-bake explicitly after future ground geometry edits."); return; }
                throw new InvalidOperationException("M01PROD02: unexpected existing surface binding.");
            }
            if (AssetDatabase.LoadMainAssetAtPath(Asset) || File.Exists(Asset) || !AssetDatabase.IsValidFolder(Path.GetDirectoryName(Asset).Replace('\\', '/')))
                throw new InvalidOperationException("M01PROD02: asset path occupied or missing production art folder; inspect before retrying.");
            var terrain = scene.GetRootGameObjects().Single(g => g.name == "Mission01 / Editable terrain").GetComponent<Terrain>();
            if (!terrain || terrain.drawHeightmap || terrain.drawTreesAndFoliage ||
                (terrain.TryGetComponent<TerrainCollider>(out var tc) && tc.enabled))
                throw new InvalidOperationException("M01PROD02: legacy Terrain must remain hidden, collider disabled.");
            if (root.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("M01PROD02: unexpected collider on visual F; no double floor.");

            BakedGroundSurface data = null;
            bool createdAsset = false, saved = false;
            try
            {
                var filters = root.GetComponentsInChildren<MeshFilter>(true);
                data = Bake(filters, out int rockCount);
                Validate(data);
                AssetDatabase.CreateAsset(data, Asset);
                createdAsset = true;
                AssetDatabase.SaveAssetIfDirty(data);
                root.AddComponent<MissionGroundSurface>().Configure(data);
                if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene))
                    throw new IOException("M01PROD02: unable to save M01.");
                saved = true;
                Debug.Log($"M01PROD02: {filters.Length} ground meshes; {data.TriangleCount:N0} triangles ({rockCount:N0} exposed rock); " +
                    $"{data.CellCount:N0} cells / {data.ReferenceCount:N0} references; height {data.Bounds.min.y:F2}..{data.Bounds.max.y:F2}. " +
                    "Baked, bound, editor probes passed. No source mesh, cliff, map, nature or prefab edits.", root);
                Selection.activeGameObject = root;
            }
            catch
            {
                if (!saved)
                {
                    // The initial scene was clean; roll back only this installer.
                    EditorSceneManager.OpenScene(Mission, OpenSceneMode.Single);
                    if (createdAsset) AssetDatabase.DeleteAsset(Asset);
                    else if (data && !EditorUtility.IsPersistent(data)) Object.DestroyImmediate(data);
                }
                throw;
            }
        }

        private static bool IsRock(Material material)
        {
            // Exactly the approved F material slots 28/29, not stones, trees,
            // thin soil or an arbitrary height threshold.
            string name = Path.GetFileName(AssetDatabase.GetAssetPath(material));
            return name.StartsWith("028_Stone", StringComparison.Ordinal) || name.StartsWith("029_StoneLight", StringComparison.Ordinal);
        }
        private static BakedGroundSurface Bake(MeshFilter[] filters, out int rockCount)
        {
            if (filters.Length == 0) throw new InvalidOperationException("F has no ground meshes.");
            var v = new List<Vector3>(); var t = new List<int>(); var k = new List<byte>();
            Vector3 min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Vector3 max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            rockCount = 0;
            foreach (var filter in filters)
            {
                Mesh mesh = filter.sharedMesh; var renderer = filter.GetComponent<MeshRenderer>();
                if (!filter.gameObject.activeInHierarchy || !mesh || !mesh.isReadable || !renderer || !renderer.enabled ||
                    !EditorUtility.IsPersistent(mesh)) throw new InvalidOperationException("Invalid F mesh: " + filter.name);
                var materials = renderer.sharedMaterials;
                if (materials.Length != mesh.subMeshCount || materials.Any(m => !m))
                    throw new InvalidOperationException("F material/submesh mismatch: " + filter.name);
                int start = v.Count;
                var local = mesh.vertices; Matrix4x4 matrix = filter.transform.localToWorldMatrix;
                foreach (var p in local)
                {
                    Vector3 world = matrix.MultiplyPoint3x4(p);
                    if (!Finite(world.x) || !Finite(world.y) || !Finite(world.z)) throw new InvalidOperationException("Nonfinite F vertex.");
                    v.Add(world); min = Vector3.Min(min, world); max = Vector3.Max(max, world);
                }
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    if (mesh.GetTopology(sub) != MeshTopology.Triangles) throw new InvalidOperationException("Non-triangle F mesh.");
                    int[] indices = mesh.GetTriangles(sub);
                    if (indices.Length % 3 != 0) throw new InvalidOperationException("Invalid triangle index count.");
                    byte kind = IsRock(materials[sub]) ? (byte)1 : (byte)0;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        int ia = start + indices[i], ib = start + indices[i + 1], ic = start + indices[i + 2];
                        Vector3 a = v[ia], b = v[ib], c = v[ic];
                        float area = Vector3.Cross(b - a, c - a).y;
                        if (Mathf.Abs(area) < .000001f) throw new InvalidOperationException("Degenerate or vertical F floor triangle: " + filter.name);
                        t.Add(ia); t.Add(ib); t.Add(ic); k.Add(kind); if (kind != 0) rockCount++;
                    }
                }
            }
            // F is a heightfield covering this authored rectangle; closed cliffs are separate.
            if (Mathf.Abs(min.x + 2000f) > .05f || Mathf.Abs(min.z + 2000f) > .05f ||
                Mathf.Abs(max.x - 3200f) > .05f || Mathf.Abs(max.z - 3200f) > .05f || max.y > 36.1f || k.Count == 0)
                throw new InvalidOperationException($"Unexpected F bounds {min}..{max}; inspect ground/flight clearance before saving.");
            Bounds bounds = new Bounds(); bounds.SetMinMax(min, max);
            int x0 = BakedGroundSurface.Cell(min.x), z0 = BakedGroundSurface.Cell(min.z);
            int columns = BakedGroundSurface.Cell(max.x) - x0 + 1, rows = BakedGroundSurface.Cell(max.z) - z0 + 1;
            var counts = new int[columns * rows];
            // Compressed sparse row index: two passes, then flat immutable arrays.
            for (int tri = 0; tri < k.Count; tri++)
            {
                Span(v, t, tri, x0, z0, out int left, out int right, out int bottom, out int top);
                for (int z = bottom; z <= top; z++) for (int x = left; x <= right; x++) counts[z * columns + x]++;
            }
            var offsets = new int[counts.Length + 1];
            for (int i = 0; i < counts.Length; i++) offsets[i + 1] = checked(offsets[i] + counts[i]);
            var entries = new int[offsets[counts.Length]];
            Array.Clear(counts, 0, counts.Length);
            for (int tri = 0; tri < k.Count; tri++)
            {
                Span(v, t, tri, x0, z0, out int left, out int right, out int bottom, out int top);
                for (int z = bottom; z <= top; z++) for (int x = left; x <= right; x++)
                { int cell = z * columns + x; entries[offsets[cell] + counts[cell]++] = tri; }
            }
            var data = ScriptableObject.CreateInstance<BakedGroundSurface>();
            data.name = "M01 F authoritative ground";
            data.SetBakedData(v.ToArray(), t.ToArray(), k.ToArray(), offsets, entries, x0, z0, columns, rows, bounds);
            try
            {
                // Compare exact source triangle planes at deterministic centroids, including all material kinds.
                int stride = Mathf.Max(1, k.Count / 8192);
                for (int i = 0; i < k.Count; i += stride)
                {
                    int j = i * 3; Vector3 a = v[t[j]], b = v[t[j + 1]], c = v[t[j + 2]];
                    Vector3 p = (a + b + c) / 3f;
                    if (!data.TrySample(p, out float y, out Vector3 n, out bool rock) || Mathf.Abs(y - p.y) > .025f ||
                        Vector3.Dot(n, Vector3.Cross(b - a, c - a).normalized) < .97f || rock != (k[i] != 0))
                        throw new InvalidOperationException("F indexed source-plane mismatch at " + p);
                }
                return data;
            }
            catch { Object.DestroyImmediate(data); throw; }
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static void Span(List<Vector3> v, List<int> t, int tri, int x0, int z0,
            out int left, out int right, out int bottom, out int top)
        {
            int j = tri * 3; Vector3 a = v[t[j]], b = v[t[j + 1]], c = v[t[j + 2]];
            left = BakedGroundSurface.Cell(Mathf.Min(a.x, Mathf.Min(b.x, c.x))) - x0;
            right = BakedGroundSurface.Cell(Mathf.Max(a.x, Mathf.Max(b.x, c.x))) - x0;
            bottom = BakedGroundSurface.Cell(Mathf.Min(a.z, Mathf.Min(b.z, c.z))) - z0;
            top = BakedGroundSurface.Cell(Mathf.Max(a.z, Mathf.Max(b.z, c.z))) - z0;
        }
        private static void Validate(BakedGroundSurface data)
        {
            if (!data.IsValid) throw new InvalidOperationException("Invalid baked index.");
            var b = data.Bounds;
            int tested = 0;
            for (float z = b.min.z + 16f; z < b.max.z; z += 32f)
            for (float x = b.min.x + 16f; x < b.max.x; x += 32f)
            {
                Vector3 p = new Vector3(x, 0f, z);
                if (!data.TrySample(p, out float y, out Vector3 n, out _) || !Finite(y) || n.y <= 0f)
                    throw new InvalidOperationException("F height index has a coverage gap at " + p);
                if ((tested++ & 63) != 0) continue;
                Vector3 from = new Vector3(x, b.max.y + 10f, z), to = new Vector3(x, b.min.y - 10f, z);
                if (!data.TryContact(from, to, out var hit, out float at) || Mathf.Abs(hit.y - y) > .025f || at < 0f || at > 1f)
                    throw new InvalidOperationException("F swept contact disagrees with height at " + p);
            }
            if (data.TrySample(b.max + Vector3.right * 10f, out _, out _, out _) ||
                data.TryContact(new Vector3(0, b.max.y + 5f, 0), new Vector3(100, b.max.y + 5f, 100), out _, out _))
                throw new InvalidOperationException("F outside/above-surface query failed.");
            Debug.Log($"M01PROD02: validated {tested:N0} coverage samples and periodic real vertical sweeps.");
        }

        // Read-only probe in the installed M01, in Edit or Play Mode.
        public static void Probe(float x, float z)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != Mission) throw new InvalidOperationException("Open M01 first.");
            var surface = scene.GetRootGameObjects().Single(g => g.name == Ground).GetComponent<MissionGroundSurface>();
            if (!surface || !surface.Data || !surface.Data.TrySample(new Vector3(x, 0f, z), out float y, out var n, out bool rock))
            { Debug.LogWarning($"M01PROD02: no F ground at X{x:F2} Z{z:F2}."); return; }
            Debug.Log($"M01PROD02: X{x:F2} Z{z:F2} Y{y:F3}, slope {Vector3.Angle(n, Vector3.up):F2}°, normal {n:F3}, {(rock ? "rock" : "ground")}.");
        }
    }
}
