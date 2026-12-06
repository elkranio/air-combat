using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VerdantAirfield
{
    internal sealed class AirfieldGeometry
    {
        private readonly Material[] palette;
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly SortedDictionary<int, List<int>> surfaces = new();

        internal AirfieldGeometry(Material[] palette) => this.palette = palette;

        internal void Face(int material, params Vector3[] points)
        {
            Vector3 normal = Vector3.Cross(points[1] - points[0], points[2] - points[0]).normalized;
            if (!surfaces.TryGetValue(material, out List<int> indices))
                surfaces.Add(material, indices = new List<int>());

            int start = vertices.Count;
            foreach (Vector3 point in points)
            {
                vertices.Add(point);
                normals.Add(normal);
            }
            for (int i = 1; i < points.Length - 1; i++)
            {
                indices.Add(start);
                indices.Add(start + i);
                indices.Add(start + i + 1);
            }
        }

        private void Outward(int material, Vector3 interior, params Vector3[] points)
        {
            Vector3 normal = Vector3.Cross(points[1] - points[0], points[2] - points[0]);
            if (Vector3.Dot(normal, points[0] - interior) < 0f)
                Array.Reverse(points);
            Face(material, points);
        }

        internal void Ground(int material, float x, float z, float width, float depth, float y)
        {
            Strip(material, new Vector2(x - width / 2, z), new Vector2(x + width / 2, z), depth, y);
        }

        internal void Strip(int material, Vector2 start, Vector2 end, float width, float y)
        {
            Vector2 direction = (end - start).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * (width / 2);
            Face(material, Flat(start - side, y), Flat(start + side, y),
                Flat(end + side, y), Flat(end - side, y));
        }

        internal void Path(int material, float width, float y, params Vector2[] points)
        {
            Vector2 Side(Vector2 a, Vector2 b)
            {
                Vector2 direction = (b - a).normalized;
                return new Vector2(-direction.y, direction.x);
            }

            var offsets = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 before = Side(points[Mathf.Max(0, i - 1)], points[Mathf.Max(1, i)]);
                Vector2 after = Side(points[Mathf.Min(i, points.Length - 2)], points[Mathf.Min(i + 1, points.Length - 1)]);
                Vector2 bisector = (before + after).normalized;
                offsets[i] = bisector * (width / (2 * Vector2.Dot(bisector, after)));
            }
            for (int i = 0; i < points.Length - 1; i++)
                Face(material, Flat(points[i] - offsets[i], y), Flat(points[i] + offsets[i], y),
                    Flat(points[i + 1] + offsets[i + 1], y), Flat(points[i + 1] - offsets[i + 1], y));
        }

        internal void FlightNumber(int material, string number, Vector2 center, float rotation, float size, float y)
        {
            Vector2 up = new Vector2(Mathf.Sin(rotation), Mathf.Cos(rotation));
            Vector2 right = new Vector2(up.y, -up.x);
            for (int digit = 0; digit < number.Length; digit++)
            {
                string[] glyph = number[digit] switch
                {
                    '0' => new[] { "111", "101", "101", "101", "111" },
                    '2' => new[] { "111", "001", "111", "100", "111" },
                    '7' => new[] { "111", "001", "010", "010", "010" },
                    _ => new[] { "111", "101", "111", "001", "111" },
                };
                for (int row = 0; row < glyph.Length; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        if (glyph[row][col] == '0') continue;
                        Vector2 cell = center + right * ((digit * 4 + col - (number.Length * 4 - 2) / 2f) * size)
                            + up * ((2 - row) * size);
                        Strip(material, cell - right * (size / 2), cell + right * (size / 2), size, y);
                    }
                }
            }
        }

        internal void Box(int material, Vector3 center, Vector3 size, int top = -1)
        {
            Vector3 min = center - size / 2;
            Vector3 max = center + size / 2;
            Loft(material, new[]
            {
                new[] { new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z),
                    new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z) },
                new[] { new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z),
                    new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z) },
            }, top);
        }

        internal void Loft(int material, Vector3[][] rings, int cap = -1, Func<int, int, int> panel = null,
            bool close = true)
        {
            int sides = rings[0].Length;
            Vector3 first = Average(rings[0]);
            Vector3 last = Average(rings[^1]);
            if (close)
                Outward(material, last, (Vector3[])rings[0].Clone());
            for (int ring = 0; ring < rings.Length - 1; ring++)
            {
                Vector3 interior = (Average(rings[ring]) + Average(rings[ring + 1])) / 2;
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    Outward(panel?.Invoke(ring, i) ?? material, interior,
                        rings[ring][i], rings[ring][next], rings[ring + 1][next], rings[ring + 1][i]);
                }
            }
            if (close)
                Outward(cap < 0 ? material : cap, first, (Vector3[])rings[^1].Clone());
        }

        internal void Column(int material, Vector3 origin, float height, float lower, float upper, int sides = 8,
            int finish = -1)
        {
            Loft(material, new[] { Circle(origin, lower, sides), Circle(origin + Vector3.up * height, upper, sides) },
                finish);
        }

        internal void Beam(int material, Vector3 a, Vector3 b, float width)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 tangent = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 across = Vector3.Cross(axis, tangent);
            tangent *= width / 2;
            across *= width / 2;
            Vector3[] Ring(Vector3 p) => new[] { p - tangent - across, p + tangent - across,
                p + tangent + across, p - tangent + across };
            Loft(material, new[] { Ring(a), Ring(b) });
        }

        internal static Vector3[] Circle(Vector3 center, float radius, int sides, float rotation = 0f)
        {
            var points = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = rotation + Mathf.PI * 2 * i / sides;
                points[i] = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            }
            return points;
        }

        private static Vector3 Average(Vector3[] points)
        {
            Vector3 sum = Vector3.zero;
            foreach (Vector3 point in points) sum += point;
            return sum / points.Length;
        }

        private static Vector3 Flat(Vector2 point, float y) => new(point.x, y, point.y);

        internal Mesh CreateMesh(string name, out Material[] materials)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            // URP Lit still declares UV0 when the surface has no texture.
            mesh.SetUVs(0, new Vector2[vertices.Count]);
            mesh.subMeshCount = surfaces.Count;
            materials = new Material[surfaces.Count];
            int index = 0;
            foreach (var surface in surfaces)
            {
                mesh.SetTriangles(surface.Value, index, false);
                materials[index++] = palette[surface.Key];
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
