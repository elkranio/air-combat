using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Art review only: replace the four existing woodland meshes, not the scene or its assets.
    internal sealed class Phase01WoodlandPreview
    {
        internal static readonly string[] Names =
            { "0 - Original woodland", "1 - Woodland", "2 - Mixed Forest", "3 - Natural Richness",
              "1 - Groves", "2 - Woodland density", "3 - Dense Forest",
              "1 - Soft Edges", "2 - Airfield Frame", "3 - Wild Mosaic" };
        private static readonly string[] RegionNames =
            { "North ridge woodland", "South meadow woodland", "West windbreak", "East windbreak" };
        private static readonly string[] MaterialNames =
            { "PineDeep", "Pine", "PineTip", "Broadleaf", "BroadleafTip", "Bark" };
        private sealed class Region
        {
            internal MeshFilter Filter;
            internal Mesh Original;
            internal Bounds Bounds;
            internal readonly Mesh[] Variants = new Mesh[Names.Length];
            internal List<AuthoredTree> Trees;
            internal List<Site> Sites;
        }
        private readonly Region[] regions = new Region[4];
        private readonly List<Bounds> exclusion = new List<Bounds>();
        private readonly Vector3[] groundVertices;
        private readonly int[] groundTriangles;
        private readonly int[] vergeTriangles;

        internal Phase01WoodlandPreview(Scene scene)
        {
            var filters = new Dictionary<string, MeshFilter>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    if (!filters.ContainsKey(filter.name)) filters.Add(filter.name, filter);
            var ground = filters["Meadow and faceted terrain"];
            var mesh = ground.sharedMesh;
            if (!mesh || !mesh.isReadable || mesh.subMeshCount != 6)
                throw new InvalidOperationException("Expected readable six-slot terrain.");
            groundVertices = mesh.vertices;
            var all = new List<int>();
            for (int i = 0; i < mesh.subMeshCount; i++) all.AddRange(mesh.GetTriangles(i));
            groundTriangles = all.ToArray();
            vergeTriangles = mesh.GetTriangles(3);

            for (int i = 0; i < regions.Length; i++)
            {
                var filter = filters[RegionNames[i]];
                var source = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                // The authored meshes share the terrain's coordinate frame (rotated root included).
                if (!source || !renderer || filter.transform.parent != ground.transform.parent ||
                    Vector3.Distance(filter.transform.localPosition, ground.transform.localPosition) > .001f ||
                    Quaternion.Angle(filter.transform.localRotation, ground.transform.localRotation) > .01f ||
                    Vector3.Distance(filter.transform.localScale, ground.transform.localScale) > .001f)
                    throw new InvalidOperationException("Woodland coordinate frame changed: " + filter.name);
                var mats = renderer.sharedMaterials;
                if (mats.Length != MaterialNames.Length) throw new InvalidOperationException("Woodland slots changed.");
                for (int k = 0; k < mats.Length; k++)
                    if (!mats[k] || mats[k].name != MaterialNames[k] + " (VISUAL02)")
                        throw new InvalidOperationException("Unexpected woodland material: " + filter.name);
                regions[i] = new Region { Filter = filter, Original = source, Bounds = source.bounds };
            }
            // Transform each known hardscape's local AABB into terrain coordinates, not world AABB.
            // Conservative envelopes are intentional: no trees on the runway or within the fence.
            foreach (string name in new[] { "Movement area surface", "Perimeter fencing and access gate",
                         "Service staging and windsock hardstand", "Bold movement markings and parking bays" })
            {
                var filter = filters[name];
                var b = filter.sharedMesh.bounds;
                var matrix = ground.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var box = new Bounds(matrix.MultiplyPoint3x4(b.center), Vector3.zero);
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    box.Encapsulate(matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(x,y,z))));
                box.Expand(new Vector3(7f, 0f, 7f));
                exclusion.Add(box);
            }
        }

        internal void Apply(int index)
        {
            if (index < 0 || index >= Names.Length) throw new ArgumentOutOfRangeException(nameof(index));
            if (index == 0) { Restore(); return; }
            // Complete all generation before swapping any live mesh.
            for (int i = 0; i < regions.Length; i++)
                if (!regions[i].Variants[index]) regions[i].Variants[index] = index <= 3
                    ? Build(i, index) : index <= 6 ? BuildDensity(i, index - 3) : BuildComposition(i, index - 6);
            foreach (var r in regions) r.Filter.sharedMesh = r.Variants[index];
        }

        // Use the actually emitted Soft Edges trees, not a second procedural layout.
        internal List<Vector3> GetSoftEdgeAnchors()
        {
            var anchors = new List<Vector3>();
            foreach (var r in regions)
            {
                var mesh = r.Variants[7];
                if (!mesh || r.Filter.sharedMesh != mesh)
                    throw new InvalidOperationException("Soft Edges must be active before sampling forest floor.");
                foreach (var tree in ExtractTrees(mesh)) anchors.Add(tree.Anchor);
            }
            if (anchors.Count == 0) throw new InvalidOperationException("No woodland anchors.");
            return anchors;
        }

        internal void Restore()
        {
            foreach (var r in regions) if (r != null && r.Filter) r.Filter.sharedMesh = r.Original;
        }

        internal void Dispose()
        {
            Restore();
            foreach (var r in regions)
                if (r != null) foreach (var mesh in r.Variants) if (mesh) Object.Destroy(mesh);
        }

        // The saved meshes contain contiguous authored trees. Each begins with 30
        // bark vertices, followed by its crown. Validate that assumption before reuse.
        private sealed class AuthoredTree
        {
            internal int Start, End;
            internal Vector3 Anchor;
            internal readonly List<int>[] Faces = { new List<int>(), new List<int>(), new List<int>(),
                new List<int>(), new List<int>(), new List<int>() };
        }

        private struct Site
        {
            internal Vector3 Position;
            internal float Score;
            internal int Order;
        }

        private static List<AuthoredTree> ExtractTrees(Mesh source)
        {
            if (!source.isReadable || source.subMeshCount != 6)
                throw new InvalidOperationException("Expected readable authored six-slot woodland.");
            var vertices = source.vertices;
            var bark = new SortedSet<int>(source.GetTriangles(5));
            var starts = new List<int>();
            int previous = -2, run = 0;
            foreach (int i in bark)
            {
                if (i != previous + 1)
                {
                    if (run != 0 && run != 30) throw new InvalidOperationException("Unexpected bark run.");
                    starts.Add(i);
                    run = 0;
                }
                run++;
                previous = i;
            }
            if (run != 30 || starts.Count == 0 || starts[0] != 0)
                throw new InvalidOperationException("Unexpected authored tree layout.");
            var trees = new List<AuthoredTree>(starts.Count);
            var owner = new int[vertices.Length];
            for (int i = 0; i < starts.Count; i++)
            {
                int start = starts[i], end = i + 1 < starts.Count ? starts[i + 1] : vertices.Length;
                if (end - start != 90 && end - start != 138)
                    throw new InvalidOperationException("Unexpected authored tree vertex count.");
                var trunk = new Bounds(vertices[start], Vector3.zero);
                for (int v = start; v < start + 30; v++) trunk.Encapsulate(vertices[v]);
                trees.Add(new AuthoredTree { Start = start, End = end,
                    Anchor = new Vector3(trunk.center.x, trunk.min.y, trunk.center.z) });
                for (int v = start; v < end; v++) owner[v] = i;
            }
            for (int slot = 0; slot < 6; slot++)
            {
                var indices = source.GetTriangles(slot);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i+1], c = indices[i+2];
                    int tree = owner[a];
                    if (owner[b] != tree || owner[c] != tree)
                        throw new InvalidOperationException("Triangle crosses authored tree boundary.");
                    var faces = trees[tree].Faces[slot];
                    faces.Add(a); faces.Add(b); faces.Add(c);
                }
            }
            return trees;
        }

        private List<Site> BuildSites(int region)
        {
            var b = regions[region].Bounds;
            var random = new System.Random(17007 + region * 137);
            var sites = new List<Site>();
            const float step = 2.15f;
            for (float x = b.min.x + step * .5f; x < b.max.x; x += step)
            for (float z = b.min.z + step * .5f; z < b.max.z; z += step)
            {
                float px = x + Range(random, -.92f, .92f), pz = z + Range(random, -.92f, .92f);
                float jitter = Range(random, 0f, .23f);
                if (!TrySite(region, px, pz, out var p)) continue;
                float cluster = Mathf.PerlinNoise(px * .035f + 32.8f, pz * .035f + 63.1f);
                float broad = Mathf.PerlinNoise(px * .012f + 17.4f, pz * .012f + 81.7f);
                sites.Add(new Site { Position = p, Score = .72f * cluster + .28f * broad + jitter,
                    Order = sites.Count });
            }
            sites.Sort((a, bSite) => { int c = bSite.Score.CompareTo(a.Score);
                return c != 0 ? c : a.Order.CompareTo(bSite.Order); });
            return sites;
        }

        private Mesh BuildDensity(int region, int variant)
        {
            var r = regions[region];
            r.Trees ??= ExtractTrees(r.Original);
            r.Sites ??= BuildSites(region);
            int target = variant == 1 ? r.Trees.Count : variant == 2
                ? Mathf.RoundToInt(r.Trees.Count * 1.5f) : r.Trees.Count * 2;
            float spacing = variant == 1 ? 3.5f : variant == 2 ? 2.85f : 2.3f;
            var positions = new List<Vector3>(target);
            foreach (var site in r.Sites)
            {
                bool separated = true;
                foreach (var p in positions)
                {
                    float dx = p.x - site.Position.x, dz = p.z - site.Position.z;
                    if (dx * dx + dz * dz < spacing * spacing) { separated = false; break; }
                }
                if (!separated) continue;
                positions.Add(site.Position);
                if (positions.Count >= target) break;
            }
            if (positions.Count == 0) throw new InvalidOperationException("No valid density sites: " + RegionNames[region]);
            if (positions.Count < target)
                Debug.LogWarning($"VISUAL07 {RegionNames[region]}: clearance/spacing limited count to {positions.Count}/{target}.");

            return EmitAuthored(region, positions, target, "VISUAL07", variant);
        }

        // VISUAL08: retain the original models and the VISUAL07/2 count budget, but
        // compose woodland as cores, fringes and rare solitary trees instead of a
        // single ranked scatter. Frame redistributes the same budget toward the ridge.
        private Mesh BuildComposition(int region, int variant)
        {
            var r = regions[region];
            r.Trees ??= ExtractTrees(r.Original);
            r.Sites ??= BuildSites(region);
            int target = Mathf.RoundToInt(r.Trees.Count * 1.5f);
            if (variant == 2)
            {
                // Region order: north, south, west, east. Total target 590,
                // matching the control (230 + 207 + 76 + 76 = 589, within one tree).
                float multiplier = region == 0 ? 1.8f : region == 1 ? 1.2f : 1.45f;
                target = Mathf.RoundToInt(r.Trees.Count * multiplier);
            }
            var ranked = new List<Site>(r.Sites.Count);
            foreach (var originalSite in r.Sites)
            {
                Site site = originalSite;
                Vector3 p = site.Position;
                if (variant == 2)
                {
                    // Broad masses behind the buildings; keep the foreground looser.
                    float broad = Mathf.PerlinNoise(p.x * .019f + 84.2f, p.z * .019f + 19.8f);
                    float far = region == 0 ? Mathf.InverseLerp(r.Bounds.min.z, r.Bounds.max.z, p.z)
                        : region == 1 ? Mathf.InverseLerp(r.Bounds.max.z, r.Bounds.min.z, p.z)
                        : Mathf.InverseLerp(r.Bounds.min.z, r.Bounds.max.z, p.z);
                    site.Score = originalSite.Score * .48f + broad * .42f + far * .10f;
                }
                else if (variant == 3)
                {
                    // Warped, lower-frequency patches for larger irregular silhouettes,
                    // with some finer variation for small groves and gaps.
                    float warp = (Mathf.PerlinNoise(p.x * .014f + 39.1f, p.z * .014f + 62.7f) - .5f) * 24f;
                    float mass = Mathf.PerlinNoise((p.x + warp) * .023f + 13.3f,
                        (p.z - warp) * .023f + 87.6f);
                    site.Score = mass * .72f + originalSite.Score * .28f;
                }
                ranked.Add(site);
            }
            ranked.Sort(CompareSites);
            var positions = new List<Vector3>(target);
            var used = new HashSet<int>();
            float coreShare = variant == 1 ? .72f : variant == 2 ? .77f : .65f;
            int coreTarget = Mathf.RoundToInt(target * coreShare);
            float coreSpacing = variant == 1 ? 2.65f : variant == 2 && region == 0 ? 2.4f : 2.65f;
            foreach (var site in ranked)
            {
                if (positions.Count >= coreTarget) break;
                if (!Separated(positions, site.Position, coreSpacing)) continue;
                positions.Add(site.Position);
                used.Add(site.Order);
            }
            if (positions.Count == 0) throw new InvalidOperationException("No valid composition cores: " + RegionNames[region]);
            var cores = new List<Vector3>(positions);
            var fringe = new List<Site>();
            foreach (var site in ranked)
            {
                if (used.Contains(site.Order)) continue;
                float distance = NearestDistance(cores, site.Position);
                if (distance < 3.5f || distance > 13f) continue;
                Site edge = site;
                // Prefer a ring just outside the core, modulated by the original field.
                edge.Score = site.Score * .55f + Mathf.Clamp01(1f - Mathf.Abs(distance - 6.5f) / 7f) * .45f;
                fringe.Add(edge);
            }
            fringe.Sort(CompareSites);
            int solitaryTarget = Mathf.RoundToInt(target * (variant == 3 ? .10f : .06f));
            int fringeTarget = target - solitaryTarget;
            foreach (var site in fringe)
            {
                if (positions.Count >= fringeTarget) break;
                if (!Separated(positions, site.Position, 3.6f)) continue;
                positions.Add(site.Position);
                used.Add(site.Order);
            }
            int solitaryCount = 0;
            foreach (var site in ranked)
            {
                if (positions.Count >= target || solitaryCount >= solitaryTarget) break;
                if (used.Contains(site.Order) || !Separated(positions, site.Position, 7.5f)) continue;
                positions.Add(site.Position);
                used.Add(site.Order);
                solitaryCount++;
            }
            // Fill only if the terrain/exclusion geometry did not support the desired
            // fringe or solitary allocation. Never shrink trees or relax site safety.
            foreach (var site in ranked)
            {
                if (positions.Count >= target) break;
                if (used.Contains(site.Order) || !Separated(positions, site.Position, 2.85f)) continue;
                positions.Add(site.Position);
                used.Add(site.Order);
            }
            if (positions.Count < target)
                Debug.LogWarning($"VISUAL08 {RegionNames[region]}: clearance/spacing limited count to {positions.Count}/{target}.");
            Debug.Log($"VISUAL08 {RegionNames[region]}: {cores.Count} core trees, {solitaryCount} solitary trees; total {positions.Count}/{target}.");
            return EmitAuthored(region, positions, target, "VISUAL08", variant);
        }

        private static int CompareSites(Site a, Site b)
        {
            int c = b.Score.CompareTo(a.Score);
            return c != 0 ? c : a.Order.CompareTo(b.Order);
        }

        private static bool Separated(List<Vector3> positions, Vector3 candidate, float spacing)
        {
            float sq = spacing * spacing;
            foreach (var p in positions)
            {
                float dx = p.x - candidate.x, dz = p.z - candidate.z;
                if (dx * dx + dz * dz < sq) return false;
            }
            return true;
        }

        private static float NearestDistance(List<Vector3> positions, Vector3 candidate)
        {
            float best = float.PositiveInfinity;
            foreach (var p in positions)
            {
                float dx = p.x - candidate.x, dz = p.z - candidate.z;
                best = Mathf.Min(best, dx * dx + dz * dz);
            }
            return Mathf.Sqrt(best);
        }

        private Mesh EmitAuthored(int region, List<Vector3> positions, int target, string review, int variant)
        {
            var r = regions[region];
            // Same deterministic template shuffle and translation-only geometry as VISUAL07.
            var order = new List<AuthoredTree>(r.Trees);
            var random = new System.Random(17071 + region * 31);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var t = order[i]; order[i] = order[j]; order[j] = t;
            }
            var sourceVertices = r.Original.vertices;
            var sourceNormals = r.Original.normals;
            var sourceUV = r.Original.uv;
            if (sourceNormals.Length != sourceVertices.Length || sourceUV.Length != sourceVertices.Length)
                throw new InvalidOperationException("Authored woodland vertex channels changed.");
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>[6];
            for (int i = 0; i < faces.Length; i++) faces[i] = new List<int>();
            for (int i = 0; i < positions.Count; i++)
            {
                var tree = order[i % order.Count];
                // Translation only: preserve the entire authored silhouette, dimensions,
                // face normals, UVs and material assignments, including trunk geometry.
                Vector3 delta = positions[i] - Vector3.up * .10f - tree.Anchor;
                int first = vertices.Count;
                for (int v = tree.Start; v < tree.End; v++)
                {
                    vertices.Add(sourceVertices[v] + delta);
                    normals.Add(sourceNormals[v]);
                    uv.Add(sourceUV[v]);
                }
                for (int slot = 0; slot < faces.Length; slot++)
                    foreach (int v in tree.Faces[slot]) faces[slot].Add(first + v - tree.Start);
            }
            var mesh = new Mesh { name = RegionNames[region] + " (" + review + " " + variant + ")",
                hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            try
            {
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = faces.Length;
                for (int slot = 0; slot < faces.Length; slot++) mesh.SetTriangles(faces[slot], slot, false);
                mesh.RecalculateBounds();
                Debug.Log($"{review} {RegionNames[region]}: {positions.Count}/{target} trees, {r.Trees.Count} authored templates, {mesh.vertexCount} vertices.");
                return mesh;
            }
            catch { Object.Destroy(mesh); throw; }
        }

        private Mesh Build(int region, int variant)
        {
            var builder = new WoodlandMesh();
            var b = regions[region].Bounds;
            // Same deterministic tree sites for all three variants. Two noise scales create
            // irregular woodland edges and openings instead of a uniform scatter.
            var sites = new System.Random(74019 + region * 173);
            var shapes = new System.Random(2719 + region * 23);
            var shrubs = new System.Random(8143 + region * 41);
            const float step = 4.8f;
            int trees = 0, bushes = 0;
            for (float x = b.min.x + step * .5f; x < b.max.x; x += step)
            for (float z = b.min.z + step * .5f; z < b.max.z; z += step)
            {
                float px = x + Range(sites, -1.35f, 1.35f), pz = z + Range(sites, -1.35f, 1.35f);
                float roll = Range(sites, 0f, 1f);
                float cluster = Mathf.PerlinNoise(px * .035f + 32.8f, pz * .035f + 63.1f);
                float broad = Mathf.PerlinNoise(px * .012f + 17.4f, pz * .012f + 81.7f);
                float density = Mathf.SmoothStep(0f, .93f, Mathf.InverseLerp(.36f, .67f, cluster * .72f + broad * .28f));
                if (roll > density || !TrySite(region, px, pz, out var p)) continue;
                float species = Range(shapes, 0f, 1f), size = Range(shapes, 0f, 1f), turn = Range(shapes, 0f, 6.283185f);
                bool pine = variant == 1 ? species < .78f : species < .54f;
                float h = variant == 1 ? Mathf.Lerp(2.8f, 4.2f, size) : Mathf.Lerp(2.2f, 5.2f, size * size);
                if (pine) Pine(builder, p, h, turn);
                else Broadleaf(builder, p, h, turn);
                trees++;
                if (variant != 3 || Range(shrubs, 0f, 1f) > .72f) continue;
                // Small grouped understory at the edge of the same tree sites, no new tree layout.
                float a = Range(shrubs, 0f, 6.283185f);
                for (int j = 0; j < 2; j++)
                {
                    float offset = Range(shrubs, 1.7f, 2.5f);
                    float angle = a + j * 1.15f;
                    if (!TrySite(region, px + Mathf.Cos(angle) * offset, pz + Mathf.Sin(angle) * offset, out var q)) continue;
                    float hBush = Range(shrubs, .55f, 1.05f);
                    Crown(builder, q, hBush, hBush * .72f, angle, 3, 4);
                    bushes++;
                }
            }
            if (trees == 0) throw new InvalidOperationException("No valid woodland sites in " + RegionNames[region]);
            var mesh = builder.Finish(RegionNames[region] + " (VISUAL06 " + variant + ")");
            Debug.Log($"VISUAL06 {RegionNames[region]}: {trees} trees, {bushes} shrubs, {mesh.vertexCount} vertices.");
            return mesh;
        }

        private bool TrySite(int region, float x, float z, out Vector3 p)
        {
            p = default;
            var own = regions[region].Bounds;
            if (!Inside(own, x, z)) return false;
            // Avoid double planting where the original woodland region envelopes overlap.
            for (int i = 0; i < region; i++) if (Inside(regions[i].Bounds, x, z)) return false;
            foreach (var b in exclusion) if (Inside(b, x, z)) return false;
            if (Sample(vergeTriangles, x, z, out _, out _)) return false;
            if (!Sample(groundTriangles, x, z, out float y, out float slope) || slope > .32f) return false;
            p = new Vector3(x, y - .025f, z);
            return true;
        }

        private static bool Inside(Bounds b, float x, float z) =>
            x >= b.min.x && x <= b.max.x && z >= b.min.z && z <= b.max.z;

        private bool Sample(int[] triangles, float x, float z, out float y, out float slope)
        {
            y = float.NegativeInfinity; slope = 0f;
            bool found = false;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = groundVertices[triangles[i]], b = groundVertices[triangles[i+1]], c = groundVertices[triangles[i+2]];
                if (x < Mathf.Min(a.x, Mathf.Min(b.x, c.x)) || x > Mathf.Max(a.x, Mathf.Max(b.x, c.x)) ||
                    z < Mathf.Min(a.z, Mathf.Min(b.z, c.z)) || z > Mathf.Max(a.z, Mathf.Max(b.z, c.z))) continue;
                float d = (b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
                if (Mathf.Abs(d) < .00001f) continue;
                float u = ((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/d;
                float v = ((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/d;
                float w = 1f-u-v;
                if (u < -.0001f || v < -.0001f || w < -.0001f) continue;
                float height = u*a.y+v*b.y+w*c.y;
                if (found && height <= y) continue;
                y = height;
                slope = 1f - Mathf.Abs(Vector3.Cross(b-a,c-a).normalized.y);
                found = true;
            }
            return found;
        }

        private static float Range(System.Random r, float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());

        private static void Pine(WoodlandMesh m, Vector3 p, float h, float angle)
        {
            m.Band(p, 0f, h*.29f, h*.046f, h*.034f, 5, angle, 5);
            m.Band(p, h*.16f, h*.69f, h*.25f, 0f, 7, angle, 0, 1);
            m.Band(p, h*.38f, h*.84f, h*.205f, 0f, 7, angle+.22f, 1, 0);
            m.Band(p, h*.59f, h, h*.145f, 0f, 7, angle+.44f, 1, 2);
        }

        private static void Broadleaf(WoodlandMesh m, Vector3 p, float h, float angle)
        {
            m.Band(p, 0f, h*.59f, h*.055f, h*.032f, 5, angle, 5);
            Crown(m, p + Vector3.up*(h*.31f), h*.69f, h*.34f, angle, 3, 4);
        }

        private static void Crown(WoodlandMesh m, Vector3 p, float h, float radius, float angle, int dark, int light)
        {
            m.Band(p, 0f, h*.32f, radius*.46f, radius, 7, angle, dark);
            m.Band(p, h*.32f, h*.7f, radius, radius*.76f, 7, angle, dark, light);
            m.Band(p, h*.7f, h, radius*.76f, 0f, 7, angle, light, dark);
        }

        private sealed class WoodlandMesh
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] triangles = { new List<int>(), new List<int>(), new List<int>(),
                new List<int>(), new List<int>(), new List<int>() };
            private void Tri(Vector3 a, Vector3 b, Vector3 c, int slot)
            {
                if (Vector3.Cross(b-a,c-a).sqrMagnitude < 1e-10f) return;
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles[slot].Add(i); triangles[slot].Add(i+1); triangles[slot].Add(i+2);
            }
            internal void Band(Vector3 p, float y0, float y1, float r0, float r1, int sides, float angle, int slot, int accent = -1)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a = angle + i * Mathf.PI * 2f / sides, b = angle + (i+1) * Mathf.PI * 2f / sides;
                    Vector3 da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                    Vector3 lo = p + Vector3.up*y0 + da*r0, loNext = p + Vector3.up*y0 + db*r0;
                    Vector3 hi = p + Vector3.up*y1 + da*r1, hiNext = p + Vector3.up*y1 + db*r1;
                    int color = accent >= 0 && i % 3 == 0 ? accent : slot;
                    Tri(lo, hi, loNext, color); Tri(loNext, hi, hiNext, color);
                    // Close the cone bottoms and trunk top; hidden internal faces are inexpensive.
                    Tri(p + Vector3.up*y0, lo, loNext, slot);
                    if (r1 > 0f) Tri(p + Vector3.up*y1, hiNext, hi, slot);
                }
            }
            internal Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
                try
                {
                    mesh.SetVertices(vertices);
                    mesh.subMeshCount = triangles.Length;
                    for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, false);
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    return mesh;
                }
                catch { Object.Destroy(mesh); throw; }
            }
        }
    }
}
