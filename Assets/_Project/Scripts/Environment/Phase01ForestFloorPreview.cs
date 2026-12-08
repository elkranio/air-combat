using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // VISUAL09: per-face forest-floor tone, derived from actual placed tree anchors.
    // No geometry added, no vertex changes, no source material/mesh mutation.
    internal sealed class Phase01ForestFloorPreview
    {
        internal static readonly string[] Names =
            { "0 - Soft Edges control (VISUAL08/1)", "1 - Understory", "2 - Woodland Floor", "3 - Forest Bed" };
        private static readonly string[] Slots = { "Meadow", "MeadowLight", "MeadowDeep", "Verge", "Moss", "Hill" };
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColor = Shader.PropertyToID("_Color");
        private const int Levels = 3;
        private const int Verge = 3;
        private const float Radius = 10f;
        private readonly MeshFilter filter;
        private readonly MeshRenderer renderer;
        private readonly Mesh original;
        private readonly Material[] originalMaterials;
        private readonly Material[] previewMaterials;
        private Mesh preview;
        private bool disposed;

        internal Phase01ForestFloorPreview(Scene scene, List<Vector3> anchors)
        {
            MeshFilter found = null;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var candidate in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (candidate.name != "Meadow and faceted terrain") continue;
                if (found) throw new InvalidOperationException("Ambiguous terrain mesh.");
                found = candidate;
            }
            if (!found || anchors == null || anchors.Count == 0)
                throw new InvalidOperationException("Forest-floor source is missing.");
            filter = found;
            renderer = filter.GetComponent<MeshRenderer>();
            original = filter.sharedMesh;
            if (!renderer || !original || !original.isReadable || original.subMeshCount != Slots.Length)
                throw new InvalidOperationException("Expected readable six-slot terrain.");
            originalMaterials = renderer.sharedMaterials;
            if (originalMaterials.Length != Slots.Length) throw new InvalidOperationException("Terrain slots changed.");
            for (int i = 0; i < Slots.Length; i++)
                if (!originalMaterials[i] || originalMaterials[i].name != Slots[i] + " (VISUAL03)" ||
                    !originalMaterials[i].HasProperty(BaseColor) || original.GetTopology(i) != MeshTopology.Triangles)
                    throw new InvalidOperationException("Unexpected terrain material/topology at slot " + i);

            // Original slots are kept intact; additional slots represent local mask strength.
            // Skip the authored runway verge entirely. Only nonempty buckets get a slot.
            var groups = new List<int>[Slots.Length, Levels + 1];
            var vertices = original.vertices;
            int affected = 0, count = 0;
            for (int slot = 0; slot < Slots.Length; slot++)
            {
                for (int level = 0; level <= Levels; level++) groups[slot, level] = new List<int>();
                var indices = original.GetTriangles(slot);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i+1], c = indices[i+2];
                    int level = 0;
                    if (slot != Verge)
                    {
                        Vector3 center = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                        // Sample the face interior, not just its centroid, to avoid abrupt
                        // steps on large triangles. Keep each authored face a flat color.
                        float mask = .4f * Density(center, anchors)
                            + .2f * Density(Vector3.Lerp(center, vertices[a], .65f), anchors)
                            + .2f * Density(Vector3.Lerp(center, vertices[b], .65f), anchors)
                            + .2f * Density(Vector3.Lerp(center, vertices[c], .65f), anchors);
                        level = Mathf.Clamp(Mathf.RoundToInt(mask * Levels), 0, Levels);
                    }
                    if (level > 0) affected++;
                    count++;
                    groups[slot, level].Add(a); groups[slot, level].Add(b); groups[slot, level].Add(c);
                }
            }
            var materialList = new List<Material>(originalMaterials);
            try
            {
                preview = Object.Instantiate(original);
                preview.name = original.name + " (VISUAL09 forest floor)";
                preview.hideFlags = HideFlags.HideAndDontSave;
                for (int slot = 0; slot < Slots.Length; slot++)
                    preview.SetTriangles(groups[slot, 0], slot, false);
                for (int slot = 0; slot < Slots.Length; slot++)
                for (int level = 1; level <= Levels; level++)
                {
                    var faces = groups[slot, level];
                    if (faces.Count == 0) continue;
                    var material = new Material(originalMaterials[slot])
                    { name = Slots[slot] + " (VISUAL09 " + level + ")", hideFlags = HideFlags.HideAndDontSave };
                    materialList.Add(material);
                    layers.Add(new Layer { Source = slot, Level = level, Material = material });
                    int target = materialList.Count - 1;
                    preview.subMeshCount = target + 1;
                    preview.SetTriangles(faces, target, false);
                }
                preview.bounds = original.bounds;
                previewMaterials = materialList.ToArray();
                Debug.Log($"VISUAL09: {anchors.Count} placed trees, {affected}/{count} terrain faces, {previewMaterials.Length} material slots.");
            }
            catch
            {
                if (preview) Object.Destroy(preview);
                for (int i = Slots.Length; i < materialList.Count; i++)
                    if (materialList[i]) Object.Destroy(materialList[i]);
                throw;
            }
        }

        private sealed class Layer
        {
            internal int Source, Level;
            internal Material Material;
        }
        private readonly List<Layer> layers = new List<Layer>();

        private static float Density(Vector3 p, List<Vector3> anchors)
        {
            // A solitary tree does not create its own dark disc. Several nearby
            // trees contribute to a coherent shaded core with a falling-off fringe.
            float density = 0f;
            float radiusSq = Radius * Radius;
            foreach (var a in anchors)
            {
                float dx = p.x - a.x, dz = p.z - a.z;
                float q = (dx * dx + dz * dz) / radiusSq;
                if (q >= 1f) continue;
                float w = 1f - q;
                density += w * w;
            }
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.75f, 5.2f, density));
        }

        internal void Apply(int index, float strengthScale = 1f)
        {
            if (disposed || index < 0 || index > 3) throw new ArgumentOutOfRangeException(nameof(index));
            if (index == 0) { Restore(); return; }
            // Strength changes only. Preserve the same spatial mask and original
            // color differences between all grass polygons. Slightly cooler cores,
            // never a global tint or shadow painted onto runway/hardscape.
            float strength = index == 1 ? .12f : index == 2 ? .22f : .32f;
            float cool = index == 1 ? .0f : index == 2 ? .025f : .045f;
            strength *= Mathf.Clamp01(strengthScale);
            cool *= Mathf.Clamp01(strengthScale);
            foreach (var layer in layers)
            {
                Color source = originalMaterials[layer.Source].GetColor(BaseColor);
                float weight = layer.Level / (float)Levels;
                float shade = strength * weight;
                Color color = new Color(source.r * (1f - shade - cool * weight),
                    source.g * (1f - shade), source.b * (1f - shade + cool * weight), source.a);
                layer.Material.SetColor(BaseColor, color);
                if (layer.Material.HasProperty(LegacyColor)) layer.Material.SetColor(LegacyColor, color);
            }
            filter.sharedMesh = preview;
            renderer.sharedMaterials = previewMaterials;
        }

        internal void Restore()
        {
            if (disposed) return;
            if (filter) filter.sharedMesh = original;
            if (renderer) renderer.sharedMaterials = originalMaterials;
        }

        internal void Dispose()
        {
            if (disposed) return;
            Restore();
            disposed = true;
            if (preview) Object.Destroy(preview);
            foreach (var layer in layers) if (layer.Material) Object.Destroy(layer.Material);
            layers.Clear();
        }
    }
}
