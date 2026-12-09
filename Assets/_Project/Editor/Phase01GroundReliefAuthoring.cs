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
    // M01-TERRAIN02: visual relief only, baked into existing mesh subassets.
    public static class Phase01GroundReliefAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity";
        private const string AssetPath = "Assets/_Project/Art/Environment/Mission01_FirstSortie/Phase01GroundChunks.asset";
        private const string RootName = "Mission01 / Phase01 mesh ground";
        private const float Blend = 42f;

        [MenuItem("Air Combat/Polish/M01 Terrain 03 - Refine relief")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("M01-TERRAIN02 requires Edit Mode and successful compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Resolve dirty scenes before baking relief.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || SceneManager.sceneCount != 1)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().Single(x => x.name == RootName);
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != 169 || root.GetComponentsInChildren<Collider>(true).Length != 0 ||
                filters.Select(f => f.sharedMesh).Distinct().Count() != filters.Length)
                throw new InvalidOperationException("Unexpected TERRAIN01 chunk layout.");
            foreach (var f in filters)
                if (f.sharedMesh == null || AssetDatabase.GetAssetPath(f.sharedMesh) != AssetPath ||
                    f.sharedMesh.subMeshCount != 3 || !f.sharedMesh.isReadable ||
                    Quaternion.Angle(f.transform.rotation, Quaternion.identity) > .01f ||
                    (f.transform.lossyScale - Vector3.one).sqrMagnitude > .00001f ||
                    Mathf.Abs(f.transform.position.y - filters[0].transform.position.y) > .001f)
                    throw new InvalidOperationException("Unexpected mesh asset or transform: " + f.name);

            float ground = filters[0].transform.position.y;
            // Protect the known runway approach and all existing visible near-ground
            // geometry of compact objects. Large renderer/collider bounds are not reliable footprint masks.
            var pads = new List<Rect> { new Rect(-941.7468f, -1112.5f, 700f, 700f) };
            foreach (var r in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Renderer>(false)))
            {
                if (!r.enabled || r.transform.IsChildOf(root.transform)) continue;
                var b = r.bounds;
                if (b.min.y > ground + 12f || b.max.y < ground - 12f ||
                    b.size.x > 400f || b.size.z > 400f) continue;
                pads.Add(Rect.MinMaxRect(b.min.x - 12f, b.min.z - 12f, b.max.x + 12f, b.max.z + 12f));
            }
            // Compact active colliders also protect invisible gameplay footprints.
            foreach (var c in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Collider>(false)))
            {
                if (!c.enabled) continue;
                var b = c.bounds;
                if (b.min.y > ground + 12f || b.max.y < ground - 12f ||
                    b.size.x > 400f || b.size.z > 400f) continue;
                pads.Add(Rect.MinMaxRect(b.min.x - 12f, b.min.z - 12f, b.max.x + 12f, b.max.z + 12f));
            }
            var staged = new List<Mesh>();
            var backups = new List<Mesh>();
            int changed = 0;
            try
            {
                foreach (var f in filters)
                {
                    var original = f.sharedMesh;
                    var p = f.transform.position;
                    var b = original.bounds;
                    var area = Rect.MinMaxRect(p.x + b.min.x - Blend, p.z + b.min.z - Blend,
                        p.x + b.max.x + Blend, p.z + b.max.z + Blend);
                    var localPads = pads.Where(pad => pad.Overlaps(area)).ToArray();
                    staged.Add(Build(original, p, localPads));
                    backups.Add(UnityEngine.Object.Instantiate(original));
                    backups[backups.Count - 1].name = original.name;
                }
                for (int i = 0; i < filters.Length; i++)
                {
                    changed = i + 1;
                    EditorUtility.CopySerialized(staged[i], filters[i].sharedMesh);
                    EditorUtility.SetDirty(filters[i].sharedMesh);
                }
                AssetDatabase.SaveAssets();
                int flat = 0, total = 0;
                float min = float.PositiveInfinity, max = float.NegativeInfinity, steepest = 0f;
                foreach (var m in staged)
                {
                    foreach (var v in m.vertices)
                    {
                        min = Mathf.Min(min, v.y); max = Mathf.Max(max, v.y);
                        if (Mathf.Abs(v.y) < .05f) flat++;
                        total++;
                    }
                    foreach (var n in m.normals)
                        steepest = Mathf.Max(steepest, Vector3.Angle(n, Vector3.up));
                }
                Debug.Log($"M01-TERRAIN03: height {min:F2}..{max:F2}, flat vertices {100f * flat / total:F1}%, max slope {steepest:F1} deg. Largest pads: " +
                    string.Join("; ", pads.OrderByDescending(p => p.width * p.height).Take(5).Select(p => p.ToString())), root);
                Debug.Log($"M01-TERRAIN03: {filters.Length} existing chunks, {pads.Count} protected footprints, " +
                    $"{staged.Sum(m => m.vertexCount):N0} vertices; visual relief only. Review in flight.", root);
            }
            catch
            {
                for (int i = 0; i < changed; i++)
                {
                    EditorUtility.CopySerialized(backups[i], filters[i].sharedMesh);
                    EditorUtility.SetDirty(filters[i].sharedMesh);
                }
                if (changed > 0) AssetDatabase.SaveAssets();
                throw;
            }
            finally
            {
                foreach (var m in staged) UnityEngine.Object.DestroyImmediate(m);
                foreach (var m in backups) UnityEngine.Object.DestroyImmediate(m);
            }
        }

        private static float Height(float x, float z, Rect[] pads)
        {
            // Broad rolling landforms, a weaker secondary scale, no vertex noise.
            float broad = Mathf.PerlinNoise((x + 1741f) / 150f, (z + 2937f) / 150f);
            float detail = Mathf.PerlinNoise((x - 831f) / 65f, (z + 617f) / 65f);
            float h = Mathf.Clamp((broad - .47f) * 90f + (detail - .5f) * 20f, -15f, 32f);
            float weight = 1f;
            foreach (var pad in pads)
            {
                float dx = Mathf.Max(0f, Mathf.Max(pad.xMin - x, x - pad.xMax));
                float dz = Mathf.Max(0f, Mathf.Max(pad.yMin - z, z - pad.yMax));
                float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / Blend);
                weight = Mathf.Min(weight, t * t * (3f - 2f * t));
                if (weight == 0f) break;
            }
            return h * weight;
        }

        private static Mesh Build(Mesh source, Vector3 origin, Rect[] pads)
        {
            var input = source.vertices;
            for (int i = 0; i < input.Length; i++)
            {
                var p = input[i];
                p.y = Height(p.x + origin.x, p.z + origin.z, pads);
                input[i] = p;
            }
            int count = 0;
            for (int s = 0; s < 3; s++) count += (int)source.GetIndexCount(s);
            if (count > 65535) throw new InvalidOperationException("Chunk exceeds 16-bit flat-normal vertex budget.");
            var vertices = new List<Vector3>(count);
            var normals = new List<Vector3>(count);
            var uv = new List<Vector2>(count);
            var indices = new[] { new List<int>(count), new List<int>(), new List<int>() };
            for (int s = 0; s < 3; s++)
            {
                var tris = source.GetTriangles(s);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    var a = input[tris[i]]; var b = input[tris[i + 1]]; var c = input[tris[i + 2]];
                    var n = Vector3.Cross(b - a, c - a).normalized;
                    var center = (a + b + c) / 3f + origin;
                    float h = center.y - origin.y;
                    float field = Mathf.PerlinNoise((center.x + 513f) / 190f, (center.z - 731f) / 190f);
                    // Mostly the base meadow. Accents prefer higher or lower land,
                    // leaving the lighting to articulate the individual triangles.
                    float tint = .5f + h * .006f + (field - .5f) * .65f;
                    int color = tint > .61f ? 1 : tint < .40f ? 2 : 0;
                    Add(a); Add(b); Add(c);
                    void Add(Vector3 p)
                    {
                        indices[color].Add(vertices.Count);
                        vertices.Add(p); normals.Add(n);
                        uv.Add(new Vector2(p.x + origin.x, p.z + origin.z) * .0625f);
                    }
                }
            }
            var mesh = new Mesh { name = source.name, indexFormat = IndexFormat.UInt16 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv);
            mesh.subMeshCount = 3;
            for (int s = 0; s < 3; s++) mesh.SetTriangles(indices[s], s, false);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
